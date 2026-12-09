// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Models;
using ElevenLabs.TextToDialogue;
using ElevenLabs.TextToSpeech;
using ElevenLabs.Voices;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ElevenLabs.Tests
{
    internal class TestFixture_11_TextToDialogueEndpoint
    {
        [Test]
        public async Task Test_01_TextToDialogue_StandardRequest()
        {
            var expectedAudio = new byte[] { 5, 6, 7, 8 };
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.BinaryResponse(expectedAudio, historyItemId: "dlg-001")));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var dictJson = """{"id":"dict-1","latest_version_id":"ver-1","latest_version_rules_num":2,"name":"Tech","created_by":"u1","creation_time_unix":1700000000}""";
            var dict = JsonSerializer.Deserialize<PronunciationDictionary>(dictJson, ElevenLabsClient.JsonSerializationOptions);

            var request = new TextToDialogueRequest(
                inputs: new[]
                {
                    new DialogueInput("Hello there!", new Voice("voice-a", "Alice")),
                    new DialogueInput("General Kenobi!", "voice-b")
                },
                model: new Model("eleven_v3"),
                languageCode: "en",
                settings: new DialogueSettings(stability: 0.5, similarity: 0.8, cloneStrength: 0.4),
                pronunciationDictionaryLocators: new List<PronunciationDictionaryLocator> { dict },
                seed: 123,
                applyTextNormalization: TextNormalization.On,
                previousRequestIds: new[] { "prev-1" },
                nextRequestIds: new[] { "next-1" },
                previousText: "Earlier...",
                futureText: "Later...",
                outputFormat: OutputFormat.PCM_16000,
                enableLogging: false);

            var clip = await client.TextToDialogueEndpoint.TextToDialogueAsync(request);

            Assert.AreEqual("dlg-001", clip.Id);
            Assert.AreEqual(16000, clip.SampleRate);
            CollectionAssert.AreEqual(expectedAudio, clip.ClipData.ToArray());

            var captured = handler.LastRequest;
            Assert.AreEqual(HttpMethod.Post, captured.Method);
            Assert.AreEqual("/v1/text-to-dialogue", captured.RequestUri.AbsolutePath);
            Assert.AreEqual("?output_format=pcm_16000&enable_logging=false", captured.RequestUri.Query);

            using var body = JsonDocument.Parse(captured.BodyString);
            var root = body.RootElement;
            Assert.AreEqual(2, root.GetProperty("inputs").GetArrayLength());
            Assert.AreEqual("voice-a", root.GetProperty("inputs")[0].GetProperty("voice_id").GetString());
            Assert.AreEqual("Hello there!", root.GetProperty("inputs")[0].GetProperty("text").GetString());
            Assert.AreEqual("eleven_v3", root.GetProperty("model_id").GetString());
            Assert.AreEqual("en", root.GetProperty("language_code").GetString());
            Assert.AreEqual(0.5, root.GetProperty("settings").GetProperty("stability").GetDouble(), 0.001);
            Assert.AreEqual("dict-1", root.GetProperty("pronunciation_dictionary_locators")[0].GetProperty("pronunciation_dictionary_id").GetString());
            Assert.AreEqual("ver-1", root.GetProperty("pronunciation_dictionary_locators")[0].GetProperty("version_id").GetString());
            Assert.AreEqual(123, root.GetProperty("seed").GetInt32());
            Assert.AreEqual("on", root.GetProperty("apply_text_normalization").GetString());
            Assert.AreEqual("Earlier...", root.GetProperty("previous_text").GetString());
            Assert.AreEqual("Later...", root.GetProperty("future_text").GetString());
        }

        [Test]
        public async Task Test_02_TextToDialogue_Stream()
        {
            var chunk1 = new byte[] { 1, 2 };
            var chunk2 = new byte[] { 3, 4, 5 };
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.ChunkedBinaryResponse(new[] { chunk1, chunk2 }, historyItemId: "dlg-stream")));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var received = new List<byte[]>();
            var request = new TextToDialogueRequest(new[] { new DialogueInput("Hi", "voice-a") });

            var clip = await client.TextToDialogueEndpoint.StreamTextToDialogueAsync(
                request,
                partial =>
                {
                    received.Add(partial.ClipData.ToArray());
                    return Task.CompletedTask;
                });

            Assert.AreEqual("/v1/text-to-dialogue/stream", handler.LastRequest.RequestUri.AbsolutePath);
            Assert.AreEqual(2, received.Count);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5 }, clip.ClipData.ToArray());
        }

        [Test]
        public async Task Test_03_TextToDialogue_WithTimestamps()
        {
            var audioBytes = new byte[] { 42, 43, 44 };
            var b64 = Convert.ToBase64String(audioBytes);
            var json = $$"""
            {"audio_base64":"{{b64}}","alignment":{"characters":["H","i"],"character_start_times_seconds":[0.0,0.1],"character_end_times_seconds":[0.1,0.2]},"normalized_alignment":{"characters":["H","i"],"character_start_times_seconds":[0.0,0.1],"character_end_times_seconds":[0.1,0.2]},"voice_segments":[{"voice_id":"voice-a","start_time_seconds":0.0,"end_time_seconds":0.2,"character_start_index":0,"character_end_index":2,"dialogue_input_index":0}]}
            """;

            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.JsonResponse(json, historyItemId: "dlg-ts")));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var request = new TextToDialogueRequest(new[] { new DialogueInput("Hi", "voice-a") }, withTimestamps: true);
            var clip = await client.TextToDialogueEndpoint.TextToDialogueWithTimestampsAsync(request);

            Assert.AreEqual("/v1/text-to-dialogue/with-timestamps", handler.LastRequest.RequestUri.AbsolutePath);
            CollectionAssert.AreEqual(audioBytes, clip.ClipData.ToArray());
            Assert.AreEqual(2, clip.TimestampedTranscriptCharacters.Length);
            Assert.AreEqual("H", clip.TimestampedTranscriptCharacters[0].Character);
            Assert.AreEqual(2, clip.NormalizedTimestampedTranscriptCharacters.Length);
            Assert.AreEqual(1, clip.VoiceSegments.Count);
            Assert.AreEqual("voice-a", clip.VoiceSegments[0].VoiceId);
            Assert.AreEqual(0, clip.VoiceSegments[0].DialogueInputIndex);
            Assert.AreEqual(0.2, clip.VoiceSegments[0].EndTimeSeconds, 0.001);
        }

        [Test]
        public async Task Test_04_TextToDialogue_StreamWithTimestamps()
        {
            var chunk1Bytes = new byte[] { 1, 2 };
            var chunk2Bytes = new byte[] { 3, 4 };
            var line1 = $$"""{"audio_base64":"{{Convert.ToBase64String(chunk1Bytes)}}","alignment":{"characters":["H"],"character_start_times_seconds":[0.0],"character_end_times_seconds":[0.1]},"voice_segments":[{"voice_id":"voice-a","start_time_seconds":0.0,"end_time_seconds":0.1,"character_start_index":0,"character_end_index":1,"dialogue_input_index":0}]}""";
            var line2 = $$"""{"audio_base64":"{{Convert.ToBase64String(chunk2Bytes)}}","alignment":{"characters":["i"],"character_start_times_seconds":[0.1],"character_end_times_seconds":[0.2]},"voice_segments":[{"voice_id":"voice-b","start_time_seconds":0.1,"end_time_seconds":0.2,"character_start_index":1,"character_end_index":2,"dialogue_input_index":1}]}""";
            var ndjson = $"data: {line1}\n\ndata: {line2}\ndata: [DONE]\n";

            var handler = new MockHttpMessageHandler((_, _) =>
            {
                var resp = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(ndjson, Encoding.UTF8, "application/json")
                };
                resp.Headers.Add("history-item-id", "dlg-stream-ts");
                return Task.FromResult(resp);
            });
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var receivedClips = new List<DialogueClip>();
            var request = new TextToDialogueRequest(
                new[] { new DialogueInput("H", "voice-a"), new DialogueInput("i", "voice-b") },
                withTimestamps: true);

            var clip = await client.TextToDialogueEndpoint.StreamTextToDialogueWithTimestampsAsync(
                request,
                partial =>
                {
                    receivedClips.Add(partial);
                    return Task.CompletedTask;
                });

            Assert.AreEqual("/v1/text-to-dialogue/stream/with-timestamps", handler.LastRequest.RequestUri.AbsolutePath);
            Assert.AreEqual(2, receivedClips.Count);
            Assert.AreEqual(1, receivedClips[0].VoiceSegments.Count);
            Assert.AreEqual("voice-a", receivedClips[0].VoiceSegments[0].VoiceId);
            Assert.AreEqual("voice-b", receivedClips[1].VoiceSegments[0].VoiceId);

            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, clip.ClipData.ToArray());
            Assert.AreEqual(2, clip.TimestampedTranscriptCharacters.Length);
            Assert.AreEqual(2, clip.VoiceSegments.Count);
        }

        [Test]
        public async Task Test_05_TextToSpeech_RefactoredStreamAndPronunciationLocator()
        {
            var audioBytes = new byte[] { 7, 8, 9 };
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.BinaryResponse(audioBytes, historyItemId: "tts-001")));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var dictJson = """{"id":"dict-tts","latest_version_id":"ver-tts","latest_version_rules_num":1,"name":"TTS Dict","created_by":"u1","creation_time_unix":1700000000}""";
            var dict = JsonSerializer.Deserialize<PronunciationDictionary>(dictJson, ElevenLabsClient.JsonSerializationOptions);

            var ttsRequest = new TextToSpeechRequest(
                voice: new Voice("voice-tts", "Rachel"),
                text: "Hello world",
                voiceSettings: new VoiceSettings(0.5f, 0.75f),
                pronunciationDictionaryLocators: new List<PronunciationDictionaryLocator> { dict });

            var clip = await client.TextToSpeechEndpoint.TextToSpeechAsync(ttsRequest);

            Assert.AreEqual("tts-001", clip.Id);
            CollectionAssert.AreEqual(audioBytes, clip.ClipData.ToArray());
            using var body = JsonDocument.Parse(handler.LastRequest.BodyString);
            var locators = body.RootElement.GetProperty("pronunciation_dictionary_locators");
            Assert.AreEqual("dict-tts", locators[0].GetProperty("pronunciation_dictionary_id").GetString());
            Assert.AreEqual("ver-tts", locators[0].GetProperty("version_id").GetString());
        }

        [Test]
        public void Test_06_ErrorHandling()
        {
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.JsonResponse("{\"detail\":\"bad request\"}", HttpStatusCode.BadRequest)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var request = new TextToDialogueRequest(new[] { new DialogueInput("Hi", "voice-a") });
            var ex = Assert.ThrowsAsync<HttpRequestException>(() => client.TextToDialogueEndpoint.TextToDialogueAsync(request));
            Assert.AreEqual(HttpStatusCode.BadRequest, ex.StatusCode);
            Assert.Throws<ArgumentException>(() => new TextToDialogueRequest(Array.Empty<DialogueInput>()));
        }
    }
}
