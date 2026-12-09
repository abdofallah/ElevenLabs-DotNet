// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.TextToVoice;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Tests
{
    internal class TestFixture_05_TextToVoice
    {
        private const string ValidDesignDescription = "A warm, articulate British narrator with a calm, reassuring tone.";
        private const string ValidPreviewText = "Every act of kindness, no matter how small, carries value and can make a difference, as no gesture of goodwill is ever wasted.";
        private const string ValidRemixDescription = "Make the voice slightly deeper and warmer.";

        private static (ElevenLabsClient Client, StubHttpMessageHandler Handler) CreateMockClient(
            Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        {
            var handler = new StubHttpMessageHandler(responder);
            var httpClient = new HttpClient(handler);
            var auth = new ElevenLabsAuthentication("test-api-key");
            var client = new ElevenLabsClient(auth, httpClient: httpClient);
            return (client, handler);
        }

        [Test]
        public void Test_01_ClientExposesTextToVoiceEndpointAndRemovesVoiceGenerationEndpoint()
        {
            using var client = new ElevenLabsClient(new ElevenLabsAuthentication("test-api-key"));
            Assert.NotNull(client.TextToVoiceEndpoint);
            Assert.IsNull(typeof(ElevenLabsClient).GetProperty("VoiceGenerationEndpoint"));
        }

        [Test]
        public void Test_02_VoiceDesignRequestSerializationOmitsNullOptionalProperties()
        {
            var minimalRequest = new VoiceDesignRequest(ValidDesignDescription);
            var minimalJson = JsonSerializer.Serialize(minimalRequest, ElevenLabsClient.JsonSerializationOptions);
            using var minimalDoc = JsonDocument.Parse(minimalJson);

            Assert.AreEqual(ValidDesignDescription, minimalDoc.RootElement.GetProperty("voice_description").GetString());
            Assert.AreEqual(1, minimalDoc.RootElement.EnumerateObject().Count());

            var fullRequest = new VoiceDesignRequest(
                voiceDescription: ValidDesignDescription,
                modelId: "eleven_ttv_v3",
                text: ValidPreviewText,
                autoGenerateText: false,
                loudness: 0.5,
                seed: 42,
                guidanceScale: 5.0,
                streamPreviews: true,
                shouldEnhance: true,
                remixingSessionId: "session-1",
                remixingSessionIterationId: "iter-1",
                quality: 0.9,
                referenceAudioBase64: "SGVsbG8=",
                promptStrength: 0.25);

            var fullJson = JsonSerializer.Serialize(fullRequest, ElevenLabsClient.JsonSerializationOptions);
            using var fullDoc = JsonDocument.Parse(fullJson);
            var root = fullDoc.RootElement;

            Assert.AreEqual(ValidDesignDescription, root.GetProperty("voice_description").GetString());
            Assert.AreEqual("eleven_ttv_v3", root.GetProperty("model_id").GetString());
            Assert.AreEqual(ValidPreviewText, root.GetProperty("text").GetString());
            Assert.AreEqual(false, root.GetProperty("auto_generate_text").GetBoolean());
            Assert.AreEqual(0.5, root.GetProperty("loudness").GetDouble());
            Assert.AreEqual(42, root.GetProperty("seed").GetInt32());
            Assert.AreEqual(5.0, root.GetProperty("guidance_scale").GetDouble());
            Assert.AreEqual(true, root.GetProperty("stream_previews").GetBoolean());
            Assert.AreEqual(true, root.GetProperty("should_enhance").GetBoolean());
            Assert.AreEqual("session-1", root.GetProperty("remixing_session_id").GetString());
            Assert.AreEqual("iter-1", root.GetProperty("remixing_session_iteration_id").GetString());
            Assert.AreEqual(0.9, root.GetProperty("quality").GetDouble());
            Assert.AreEqual("SGVsbG8=", root.GetProperty("reference_audio_base64").GetString());
            Assert.AreEqual(0.25, root.GetProperty("prompt_strength").GetDouble());
        }

        [Test]
        public void Test_03_VoiceRemixRequestSerializationOmitsNullOptionalProperties()
        {
            var minimalRequest = new VoiceRemixRequest(ValidRemixDescription);
            var minimalJson = JsonSerializer.Serialize(minimalRequest, ElevenLabsClient.JsonSerializationOptions);
            using var minimalDoc = JsonDocument.Parse(minimalJson);

            Assert.AreEqual(ValidRemixDescription, minimalDoc.RootElement.GetProperty("voice_description").GetString());
            Assert.AreEqual(1, minimalDoc.RootElement.EnumerateObject().Count());

            var fullRequest = new VoiceRemixRequest(
                voiceDescription: ValidRemixDescription,
                text: ValidPreviewText,
                autoGenerateText: false,
                loudness: 0.25,
                seed: 11,
                guidanceScale: 2.0,
                streamPreviews: true,
                remixingSessionId: "session-2",
                remixingSessionIterationId: "iter-2",
                promptStrength: 0.4);

            var fullJson = JsonSerializer.Serialize(fullRequest, ElevenLabsClient.JsonSerializationOptions);
            using var fullDoc = JsonDocument.Parse(fullJson);
            var root = fullDoc.RootElement;

            Assert.AreEqual(ValidRemixDescription, root.GetProperty("voice_description").GetString());
            Assert.AreEqual(ValidPreviewText, root.GetProperty("text").GetString());
            Assert.AreEqual(false, root.GetProperty("auto_generate_text").GetBoolean());
            Assert.AreEqual(0.25, root.GetProperty("loudness").GetDouble());
            Assert.AreEqual(11, root.GetProperty("seed").GetInt32());
            Assert.AreEqual(2.0, root.GetProperty("guidance_scale").GetDouble());
            Assert.AreEqual(true, root.GetProperty("stream_previews").GetBoolean());
            Assert.AreEqual("session-2", root.GetProperty("remixing_session_id").GetString());
            Assert.AreEqual("iter-2", root.GetProperty("remixing_session_iteration_id").GetString());
            Assert.AreEqual(0.4, root.GetProperty("prompt_strength").GetDouble());
        }

        [Test]
        public void Test_04_CreateVoiceRequestSerializationHandlesOptionalFields()
        {
            var minimalRequest = new CreateVoiceRequest("Narrator Voice", ValidDesignDescription, "gen_voice_123");
            var minimalJson = JsonSerializer.Serialize(minimalRequest, ElevenLabsClient.JsonSerializationOptions);
            using var minimalDoc = JsonDocument.Parse(minimalJson);

            Assert.AreEqual("Narrator Voice", minimalDoc.RootElement.GetProperty("voice_name").GetString());
            Assert.AreEqual(ValidDesignDescription, minimalDoc.RootElement.GetProperty("voice_description").GetString());
            Assert.AreEqual("gen_voice_123", minimalDoc.RootElement.GetProperty("generated_voice_id").GetString());
            Assert.IsFalse(minimalDoc.RootElement.TryGetProperty("labels", out _));
            Assert.IsFalse(minimalDoc.RootElement.TryGetProperty("played_not_selected_voice_ids", out _));

            var fullRequest = new CreateVoiceRequest(
                "Narrator Voice",
                ValidDesignDescription,
                "gen_voice_123",
                labels: new Dictionary<string, string> { { "language", "en" }, { "accent", "british" } },
                playedNotSelectedVoiceIds: new[] { "gen_voice_456", "gen_voice_789" });

            var fullJson = JsonSerializer.Serialize(fullRequest, ElevenLabsClient.JsonSerializationOptions);
            using var fullDoc = JsonDocument.Parse(fullJson);

            Assert.AreEqual("en", fullDoc.RootElement.GetProperty("labels").GetProperty("language").GetString());
            Assert.AreEqual("british", fullDoc.RootElement.GetProperty("labels").GetProperty("accent").GetString());
            var playedIds = fullDoc.RootElement.GetProperty("played_not_selected_voice_ids").EnumerateArray().Select(e => e.GetString()).ToArray();
            CollectionAssert.AreEqual(new[] { "gen_voice_456", "gen_voice_789" }, playedIds);
        }

        [Test]
        public void Test_05_RequestValidationEnforcesOpenApiBounds()
        {
            // VoiceDesignRequest bounds: voice_description 20..1000, text 100..1000
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceDesignRequest(new string('a', 19)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceDesignRequest(new string('a', 1001)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceDesignRequest(ValidDesignDescription, text: new string('a', 99)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceDesignRequest(ValidDesignDescription, text: new string('a', 1001)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceDesignRequest(ValidDesignDescription, loudness: -1.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceDesignRequest(ValidDesignDescription, loudness: 1.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceDesignRequest(ValidDesignDescription, seed: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceDesignRequest(ValidDesignDescription, guidanceScale: -0.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceDesignRequest(ValidDesignDescription, guidanceScale: 100.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceDesignRequest(ValidDesignDescription, quality: -1.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceDesignRequest(ValidDesignDescription, quality: 1.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceDesignRequest(ValidDesignDescription, promptStrength: -0.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceDesignRequest(ValidDesignDescription, promptStrength: 1.1));

            // Boundary values succeed
            Assert.DoesNotThrow(() => new VoiceDesignRequest(new string('a', 20), text: new string('b', 100), loudness: -1.0, seed: 0, guidanceScale: 0.0, quality: -1.0, promptStrength: 0.0));
            Assert.DoesNotThrow(() => new VoiceDesignRequest(new string('a', 1000), text: new string('b', 1000), loudness: 1.0, seed: int.MaxValue, guidanceScale: 100.0, quality: 1.0, promptStrength: 1.0));

            // VoiceRemixRequest bounds: voice_description 5..1000, text 100..1000
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceRemixRequest("abcd"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceRemixRequest(new string('a', 1001)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceRemixRequest(ValidRemixDescription, text: new string('a', 99)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceRemixRequest(ValidRemixDescription, text: new string('a', 1001)));
            Assert.DoesNotThrow(() => new VoiceRemixRequest("abcde", text: new string('b', 100)));

            // CreateVoiceRequest bounds: voice_description 20..1000
            Assert.Throws<ArgumentOutOfRangeException>(() => new CreateVoiceRequest("Name", new string('a', 19), "gen_id"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CreateVoiceRequest("Name", new string('a', 1001), "gen_id"));
            Assert.Throws<ArgumentException>(() => new CreateVoiceRequest("   ", ValidDesignDescription, "gen_id"));
            Assert.Throws<ArgumentException>(() => new CreateVoiceRequest("Name", ValidDesignDescription, ""));
        }

        [Test]
        public async Task Test_06_DesignVoiceAsyncSendsPostAndDeserializesPreviews()
        {
            var expectedAudio = new byte[] { 0x49, 0x44, 0x33, 0x03, 0x00 };
            var responseJson = JsonSerializer.Serialize(new
            {
                previews = new[]
                {
                    new
                    {
                        audio_base_64 = Convert.ToBase64String(expectedAudio),
                        generated_voice_id = "gen_design_001",
                        media_type = "audio/mpeg",
                        duration_secs = 4.25,
                        language = "en"
                    }
                },
                text = ValidPreviewText
            });

            HttpRequestMessage capturedRequest = null;
            string capturedBody = null;

            var (client, _) = CreateMockClient(async (req, ct) =>
            {
                capturedRequest = req;
                capturedBody = await req.Content.ReadAsStringAsync(ct);
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
                };
            });

            using (client)
            {
                var request = new VoiceDesignRequest(ValidDesignDescription, autoGenerateText: true);
                var result = await client.TextToVoiceEndpoint.DesignVoiceAsync(request, OutputFormat.MP3_44100_192);

                Assert.NotNull(capturedRequest);
                Assert.AreEqual(HttpMethod.Post, capturedRequest.Method);
                Assert.AreEqual("/v1/text-to-voice/design", capturedRequest.RequestUri.AbsolutePath);
                Assert.AreEqual("?output_format=mp3_44100_192", capturedRequest.RequestUri.Query);

                using var bodyDoc = JsonDocument.Parse(capturedBody);
                Assert.AreEqual(ValidDesignDescription, bodyDoc.RootElement.GetProperty("voice_description").GetString());
                Assert.AreEqual(true, bodyDoc.RootElement.GetProperty("auto_generate_text").GetBoolean());
                Assert.IsFalse(bodyDoc.RootElement.TryGetProperty("text", out _));

                Assert.NotNull(result);
                Assert.AreEqual(ValidPreviewText, result.Text);
                Assert.NotNull(result.Previews);
                Assert.AreEqual(1, result.Previews.Count);

                var preview = result.Previews[0];
                Assert.AreEqual("gen_design_001", preview.GeneratedVoiceId);
                Assert.AreEqual("audio/mpeg", preview.MediaType);
                Assert.AreEqual(4.25, preview.DurationSecs);
                Assert.AreEqual("en", preview.Language);
                CollectionAssert.AreEqual(expectedAudio, preview.GetAudioBytes());
            }
        }

        [Test]
        public async Task Test_07_RemixVoiceAsyncSendsPostWithVoiceIdAndOptionalOutputFormat()
        {
            var responseJson = JsonSerializer.Serialize(new
            {
                previews = new[]
                {
                    new
                    {
                        audio_base_64 = string.Empty,
                        generated_voice_id = "gen_remix_001",
                        media_type = "audio/mpeg",
                        duration_secs = 3.5,
                        language = (string)null
                    }
                },
                text = ValidPreviewText
            });

            HttpRequestMessage capturedRequest = null;

            var (client, _) = CreateMockClient((req, _) =>
            {
                capturedRequest = req;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
                });
            });

            using (client)
            {
                var request = new VoiceRemixRequest(ValidRemixDescription, streamPreviews: true);
                var result = await client.TextToVoiceEndpoint.RemixVoiceAsync("21m00Tcm4TlvDq8ikWAM", request, OutputFormat.MP3_44100_128);

                Assert.NotNull(capturedRequest);
                Assert.AreEqual(HttpMethod.Post, capturedRequest.Method);
                Assert.AreEqual("/v1/text-to-voice/21m00Tcm4TlvDq8ikWAM/remix", capturedRequest.RequestUri.AbsolutePath);
                Assert.AreEqual("?output_format=mp3_44100_128", capturedRequest.RequestUri.Query);

                Assert.NotNull(result);
                Assert.AreEqual(1, result.Previews.Count);
                Assert.AreEqual("gen_remix_001", result.Previews[0].GeneratedVoiceId);
                Assert.IsNull(result.Previews[0].Language);
                Assert.IsEmpty(result.Previews[0].GetAudioBytes());
            }
        }

        [Test]
        public async Task Test_08_CreateVoiceAsyncSendsPostAndDeserializesVoice()
        {
            var responseJson = JsonSerializer.Serialize(new
            {
                voice_id = "created_voice_999",
                name = "Test Designed Voice",
                category = "generated",
                labels = new Dictionary<string, string> { { "language", "en" } }
            });

            HttpRequestMessage capturedRequest = null;
            string capturedBody = null;

            var (client, _) = CreateMockClient(async (req, ct) =>
            {
                capturedRequest = req;
                capturedBody = await req.Content.ReadAsStringAsync(ct);
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
                };
            });

            using (client)
            {
                var request = new CreateVoiceRequest(
                    "Test Designed Voice",
                    ValidDesignDescription,
                    "gen_design_001",
                    labels: new Dictionary<string, string> { { "language", "en" } },
                    playedNotSelectedVoiceIds: new[] { "gen_design_002" });

                var voice = await client.TextToVoiceEndpoint.CreateVoiceAsync(request);

                Assert.NotNull(capturedRequest);
                Assert.AreEqual(HttpMethod.Post, capturedRequest.Method);
                Assert.AreEqual("/v1/text-to-voice", capturedRequest.RequestUri.AbsolutePath);

                using var bodyDoc = JsonDocument.Parse(capturedBody);
                Assert.AreEqual("Test Designed Voice", bodyDoc.RootElement.GetProperty("voice_name").GetString());
                Assert.AreEqual(ValidDesignDescription, bodyDoc.RootElement.GetProperty("voice_description").GetString());
                Assert.AreEqual("gen_design_001", bodyDoc.RootElement.GetProperty("generated_voice_id").GetString());
                Assert.AreEqual("en", bodyDoc.RootElement.GetProperty("labels").GetProperty("language").GetString());
                Assert.AreEqual("gen_design_002", bodyDoc.RootElement.GetProperty("played_not_selected_voice_ids")[0].GetString());

                Assert.NotNull(voice);
                Assert.AreEqual("created_voice_999", voice.Id);
                Assert.AreEqual("Test Designed Voice", voice.Name);
            }
        }

        [Test]
        public async Task Test_09_StreamVoicePreviewAsyncStreamsAudioBytesAndRespectsCancellation()
        {
            var expectedBytes = new byte[] { 0xFF, 0xFB, 0x90, 0x64, 0x01, 0x02, 0x03, 0x04 };
            HttpRequestMessage capturedRequest = null;

            var (client, _) = CreateMockClient((req, ct) =>
            {
                ct.ThrowIfCancellationRequested();
                capturedRequest = req;
                var content = new ByteArrayContent(expectedBytes);
                content.Headers.ContentType = new MediaTypeHeaderValue("audio/mpeg");
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = content
                });
            });

            using (client)
            {
                await using var stream = await client.TextToVoiceEndpoint.StreamVoicePreviewAsync("37HceQefKmEi3bGovXjL");
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms);

                Assert.NotNull(capturedRequest);
                Assert.AreEqual(HttpMethod.Get, capturedRequest.Method);
                Assert.AreEqual("/v1/text-to-voice/37HceQefKmEi3bGovXjL/stream", capturedRequest.RequestUri.AbsolutePath);
                CollectionAssert.AreEqual(expectedBytes, ms.ToArray());

                using var cts = new CancellationTokenSource();
                cts.Cancel();
                Assert.CatchAsync<OperationCanceledException>(async () =>
                    await client.TextToVoiceEndpoint.StreamVoicePreviewAsync("37HceQefKmEi3bGovXjL", cts.Token));
            }

            var (errorClient, _) = CreateMockClient((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent("{\"detail\":\"Preview not found\"}", Encoding.UTF8, "application/json")
                }));

            using (errorClient)
            {
                Assert.ThrowsAsync<HttpRequestException>(async () =>
                    await errorClient.TextToVoiceEndpoint.StreamVoicePreviewAsync("missing_preview_id"));
            }
        }

        [Test]
        public async Task Test_10_Integration_DesignStreamRemixAndCreateVoice()
        {
            var auth = ElevenLabsAuthentication.LoadFromEnvironment();

            if (string.IsNullOrWhiteSpace(auth?.ApiKey))
            {
                Assert.Ignore("ELEVEN_LABS_API_KEY is not configured; skipping live TextToVoice integration test.");
            }

            using var client = new ElevenLabsClient(auth);
            Assert.NotNull(client.TextToVoiceEndpoint);

            var designRequest = new VoiceDesignRequest(
                ValidDesignDescription,
                text: ValidPreviewText,
                streamPreviews: true);

            var designResponse = await client.TextToVoiceEndpoint.DesignVoiceAsync(designRequest, OutputFormat.MP3_44100_128);
            Assert.NotNull(designResponse);
            Assert.NotNull(designResponse.Previews);
            Assert.IsNotEmpty(designResponse.Previews);

            var selectedPreview = designResponse.Previews[0];
            Assert.IsFalse(string.IsNullOrWhiteSpace(selectedPreview.GeneratedVoiceId));

            await using (var previewStream = await client.TextToVoiceEndpoint.StreamVoicePreviewAsync(selectedPreview.GeneratedVoiceId))
            using (var buffer = new MemoryStream())
            {
                await previewStream.CopyToAsync(buffer);
                Assert.Greater(buffer.Length, 0);
            }

            string createdVoiceId = null;

            try
            {
                var notSelectedIds = designResponse.Previews
                    .Skip(1)
                    .Select(preview => preview.GeneratedVoiceId)
                    .ToList();

                var createRequest = new CreateVoiceRequest(
                    "Test TextToVoice Created Voice",
                    ValidDesignDescription,
                    selectedPreview.GeneratedVoiceId,
                    labels: new Dictionary<string, string> { { "source", "dotnet-sdk-test" } },
                    playedNotSelectedVoiceIds: notSelectedIds.Count > 0 ? notSelectedIds : null);

                var createdVoice = await client.TextToVoiceEndpoint.CreateVoiceAsync(createRequest);
                Assert.NotNull(createdVoice);
                Assert.IsFalse(string.IsNullOrWhiteSpace(createdVoice.Id));
                createdVoiceId = createdVoice.Id;

                var remixRequest = new VoiceRemixRequest(ValidRemixDescription, text: ValidPreviewText);
                var remixResponse = await client.TextToVoiceEndpoint.RemixVoiceAsync(createdVoice.Id, remixRequest);
                Assert.NotNull(remixResponse);
                Assert.NotNull(remixResponse.Previews);
                Assert.IsNotEmpty(remixResponse.Previews);
            }
            finally
            {
                if (!string.IsNullOrWhiteSpace(createdVoiceId))
                {
                    var deleted = await client.VoicesEndpoint.DeleteVoiceAsync(createdVoiceId);
                    Assert.IsTrue(deleted);
                }
            }
        }

        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder;

            public StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
                => this.responder = responder;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
                => responder(request, cancellationToken);
        }
    }
}
