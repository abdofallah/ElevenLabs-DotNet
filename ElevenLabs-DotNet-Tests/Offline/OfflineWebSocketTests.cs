// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.SpeechToText;
using ElevenLabs.TextToSpeech;
using ElevenLabs.Voices;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Tests.Offline
{
    internal sealed class OfflineWebSocketTests : OfflineTestBase
    {
        private const string VoiceId = "pNInz6obpgDQGcFmaJgB";

        #region SpeechToTextSession

        [Test]
        public async Task SpeechToText_CreateSession_ConnectsSendsAudioReceivesTranscriptsAndDisposes()
        {
            var sockets = ConfigureWebSocketMock(socket =>
            {
                socket.OnConnectAction = ws =>
                {
                    ws.SimulateOpen();
                    ws.SimulateTextMessage("""{"message_type":"session_started","session_id":"stt_sess_1"}""");
                };
            });

            var config = new SpeechToTextSessionConfiguration
            {
                ModelId = "scribe_v1",
                IncludeTimestamps = true,
                IncludeLanguageDetection = true,
                AudioFormat = AudioFormat.Pcm_16000,
                LanguageCode = "en",
                CommitStrategy = CommitStrategy.Vad,
                EnableLogging = false
            };

            using var session = await Client.SpeechToTextEndpoint.CreateSpeechToTextSessionAsync(config);

            Assert.IsNotNull(session);
            Assert.AreEqual(1, sockets.Count);
            var ws = sockets[0];

            Assert.AreEqual("wss", ws.Address.Scheme);
            Assert.AreEqual("api.elevenlabs.io", ws.Address.Host);
            Assert.AreEqual("/v1/speech-to-text/realtime", ws.Address.AbsolutePath);
            StringAssert.Contains("model_id=scribe_v1", ws.Address.Query);
            StringAssert.Contains("include_timestamps=true", ws.Address.Query);
            StringAssert.Contains("language_code=en", ws.Address.Query);
            Assert.AreEqual(TestApiKey, ws.RequestHeaders["xi-api-key"]);
            Assert.AreEqual("ElevenLabs-DotNet", ws.RequestHeaders["User-Agent"]);

            var chunk = new InputAudioChunk(Convert.ToBase64String([1, 2, 3, 4]), commit: true, sampleRate: 16000);
            await session.SendAudioChunkAsync(chunk);

            Assert.AreEqual(1, ws.SentTextMessages.Count);
            StringAssert.Contains("\"message_type\":\"input_audio_chunk\"", ws.SentTextMessages[0]);
            StringAssert.Contains("\"commit\":true", ws.SentTextMessages[0]);

            ws.SimulateTextMessage("""{"message_type":"partial_transcript","text":"Hel"}""");
            ws.SimulateTextMessage("""{"message_type":"committed_transcript","text":"Hello"}""");
            ws.SimulateTextMessage("""{"message_type":"committed_transcript_with_timestamps","text":"Hello world","language_code":"en","words":[{"text":"Hello","start":0.0,"end":0.4,"type":"word"}]}""");

            var receivedEvents = new List<IServerEvent>();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await session.ReceiveUpdatesAsync<IServerEvent>(ev =>
            {
                receivedEvents.Add(ev);
                if (receivedEvents.Count >= 4)
                {
                    cts.Cancel();
                }
            }, cts.Token);

            Assert.IsTrue(receivedEvents.OfType<SessionStarted>().Any(e => e.SessionId == "stt_sess_1"));
            Assert.IsTrue(receivedEvents.OfType<PartialTranscript>().Any(e => e.Text == "Hel"));
            Assert.IsTrue(receivedEvents.OfType<CommittedTranscript>().Any(e => e.Text == "Hello"));
            Assert.IsTrue(receivedEvents.OfType<CommittedTranscriptWithTimestamps>().Any(e => e.Text == "Hello world" && e.Words.Length == 1));

            session.Dispose();
            Assert.IsTrue(ws.IsDisposed);
        }

        [Test]
        public void SpeechToText_CreateSession_PropagatesServerErrorDuringHandshake()
        {
            ConfigureWebSocketMock(socket =>
            {
                socket.OnConnectAction = ws =>
                {
                    ws.SimulateOpen();
                    ws.SimulateTextMessage("""{"message_type":"auth_error","error":"Invalid API key"}""");
                };
            });

            var ex = Assert.ThrowsAsync<Exception>(async () =>
                await Client.SpeechToTextEndpoint.CreateSpeechToTextSessionAsync(new SpeechToTextSessionConfiguration()));

            StringAssert.Contains("Invalid API key", ex.Message);
        }

        #endregion SpeechToTextSession

        #region TextToSpeechSession

        [Test]
        public async Task TextToSpeech_CreateSession_UsesExactSlashSeparatedUriAndHandlesLifecycle()
        {
            var sockets = ConfigureWebSocketMock(socket =>
            {
                socket.OnConnectAction = ws =>
                {
                    ws.SimulateOpen();
                    ws.SimulateTextMessage("null");
                };
                socket.OnTextSentAction = (ws, _) =>
                {
                    ws.SimulateTextMessage("null");
                };
            });

            var config = new TextToSpeechSessionConfiguration
            {
                Voice = new Voice(VoiceId, "Adam"),
                Model = "eleven_turbo_v2_5",
                LanguageCode = "en",
                OutputFormat = OutputFormat.PCM_24000,
                EnableLogging = false,
                SyncAlignment = true
            };

            using var session = await Client.TextToSpeechEndpoint.CreateTextToSpeechSessionAsync(config);

            Assert.IsNotNull(session);
            Assert.AreEqual(1, sockets.Count);
            var ws = sockets[0];

            // Explicitly guard against missing-slash regression (/v1/text-to-speech{voiceId}/stream-input)
            Assert.AreEqual("wss", ws.Address.Scheme);
            Assert.AreEqual("api.elevenlabs.io", ws.Address.Host);
            Assert.AreEqual($"/v1/text-to-speech/{VoiceId}/stream-input", ws.Address.AbsolutePath);
            StringAssert.Contains("model_id=eleven_turbo_v2_5", ws.Address.Query);
            StringAssert.Contains("language_code=en", ws.Address.Query);
            Assert.AreEqual(TestApiKey, ws.RequestHeaders["xi-api-key"]);
            Assert.AreEqual("ElevenLabs-DotNet", ws.RequestHeaders["User-Agent"]);

            await session.SendAsync(new TestTtsClientEvent("Hello websocket"));
            Assert.AreEqual(1, ws.SentTextMessages.Count);
            StringAssert.Contains("Hello websocket", ws.SentTextMessages[0]);

            session.Dispose();
            Assert.IsTrue(ws.IsDisposed);
        }

        [Test]
        public void TextToSpeech_CreateSession_PropagatesTransportErrorDuringConnect()
        {
            ConfigureWebSocketMock(socket =>
            {
                socket.OnConnectAction = ws =>
                {
                    ws.SimulateError(new InvalidOperationException("Simulated handshake failure"));
                };
            });

            var config = new TextToSpeechSessionConfiguration
            {
                Voice = new Voice(VoiceId, "Adam")
            };

            var ex = Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await Client.TextToSpeechEndpoint.CreateTextToSpeechSessionAsync(config));

            StringAssert.Contains("Simulated handshake failure", ex.Message);
        }

        private sealed class TestTtsClientEvent(string text) : IClientEvent
        {
            public string ToJsonString() => $"{{\"text\":\"{text}\"}}";
        }

        #endregion TextToSpeechSession
    }
}
