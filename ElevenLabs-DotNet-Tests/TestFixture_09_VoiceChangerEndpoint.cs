// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Models;
using ElevenLabs.VoiceChanger;
using ElevenLabs.Voices;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace ElevenLabs.Tests
{
    internal class TestFixture_09_VoiceChangerEndpoint
    {
        [Test]
        public async Task Test_01_SpeechToSpeech_StandardRequest()
        {
            var expectedAudio = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.BinaryResponse(expectedAudio, historyItemId: "hist-vc-001")));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var voice = new Voice("voice-target-123", "Rachel");
            var inputBytes = new byte[] { 10, 20, 30, 40 };
            await using var inputStream = new MemoryStream(inputBytes);
            var settings = new VoiceSettings(0.6f, 0.8f, 0.2f, true, 1.1f);
            using var request = new VoiceChangerRequest(
                voice: voice,
                audioStream: inputStream,
                fileName: "input.pcm",
                model: Model.MultiLingualSpeechToSpeechV2,
                voiceSettings: settings,
                outputFormat: OutputFormat.PCM_24000,
                seed: 42,
                removeBackgroundNoise: true,
                fileFormat: AudioFileFormat.PcmS16le16,
                enableLogging: false);

            var clip = await client.VoiceChangerEndpoint.SpeechToSpeechAsync(request);

            Assert.IsNotNull(clip);
            Assert.AreEqual("hist-vc-001", clip.Id);
            Assert.AreEqual(voice.Id, clip.Voice.Id);
            Assert.AreEqual(24000, clip.SampleRate);
            CollectionAssert.AreEqual(expectedAudio, clip.ClipData.ToArray());

            var captured = handler.LastRequest;
            Assert.AreEqual(HttpMethod.Post, captured.Method);
            Assert.AreEqual("/v1/voice-changer/voice-target-123", captured.RequestUri.AbsolutePath);
            Assert.AreEqual("?output_format=pcm_24000&enable_logging=false", captured.RequestUri.Query);
            Assert.AreEqual("test-api-key", captured.Headers["xi-api-key"][0]);
            Assert.AreEqual("ElevenLabs-DotNet", captured.Headers["User-Agent"][0]);

            var audioPart = captured.GetPart("audio");
            Assert.IsNotNull(audioPart);
            Assert.AreEqual("input.pcm", audioPart.FileName);
            CollectionAssert.AreEqual(inputBytes, audioPart.Bytes);
            Assert.AreEqual("eleven_multilingual_sts_v2", captured.GetPart("model_id").StringValue);
            Assert.AreEqual("42", captured.GetPart("seed").StringValue);
            Assert.AreEqual("true", captured.GetPart("remove_background_noise").StringValue);
            Assert.AreEqual("pcm_s16le_16", captured.GetPart("file_format").StringValue);

            var parsedSettings = JsonDocument.Parse(captured.GetPart("voice_settings").StringValue);
            Assert.AreEqual(0.6, parsedSettings.RootElement.GetProperty("stability").GetDouble(), 0.001);
            Assert.AreEqual(0.8, parsedSettings.RootElement.GetProperty("similarity_boost").GetDouble(), 0.001);
        }

        [Test]
        public async Task Test_02_SpeechToSpeech_StreamingChunks()
        {
            var chunk1 = new byte[] { 1, 2, 3 };
            var chunk2 = new byte[] { 4, 5, 6, 7 };
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.ChunkedBinaryResponse(new[] { chunk1, chunk2 }, historyItemId: "hist-vc-stream")));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var receivedChunks = new List<byte[]>();
            await using var inputStream = new MemoryStream(new byte[] { 9, 8, 7 });
            using var request = new VoiceChangerRequest(new Voice("voice-stream-1", "Adam"), inputStream);

            var clip = await client.VoiceChangerEndpoint.SpeechToSpeechAsync(
                request,
                partialClipCallback: partial =>
                {
                    receivedChunks.Add(partial.ClipData.ToArray());
                    return Task.CompletedTask;
                });

            Assert.AreEqual("/v1/voice-changer/voice-stream-1/stream", handler.LastRequest.RequestUri.AbsolutePath);
            Assert.AreEqual("eleven_english_sts_v2", handler.LastRequest.GetPart("model_id").StringValue);
            Assert.AreEqual(2, receivedChunks.Count);
            CollectionAssert.AreEqual(chunk1, receivedChunks[0]);
            CollectionAssert.AreEqual(chunk2, receivedChunks[1]);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5, 6, 7 }, clip.ClipData.ToArray());
        }

        [Test]
        public void Test_03_SpeechToSpeech_ErrorHandling()
        {
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.JsonResponse("{\"detail\":\"invalid audio\"}", HttpStatusCode.UnprocessableEntity)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            using var inputStream = new MemoryStream(new byte[] { 1 });
            using var request = new VoiceChangerRequest(new Voice("voice-1", "Adam"), inputStream);

            var ex = Assert.ThrowsAsync<HttpRequestException>(() => client.VoiceChangerEndpoint.StreamSpeechToSpeechAsync(request));
            Assert.AreEqual(HttpStatusCode.UnprocessableEntity, ex.StatusCode);
            Assert.ThrowsAsync<ArgumentNullException>(() => client.VoiceChangerEndpoint.SpeechToSpeechAsync(null));
        }
    }
}
