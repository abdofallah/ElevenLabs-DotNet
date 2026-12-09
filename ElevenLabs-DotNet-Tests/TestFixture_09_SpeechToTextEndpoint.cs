// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.SpeechToText;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Tests
{
    [TestFixture]
    internal class TestFixture_09_SpeechToTextEndpoint
    {
        private sealed class CapturedPart
        {
            public string Name { get; init; }
            public string FileName { get; init; }
            public string ContentType { get; init; }
            public string StringValue { get; init; }
            public byte[] ByteValue { get; init; }
        }

        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler;

            public StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
            {
                this.handler = handler;
            }

            public HttpMethod LastMethod { get; private set; }
            public Uri LastRequestUri { get; private set; }
            public List<CapturedPart> LastMultipartParts { get; private set; } = new();

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                LastMethod = request.Method;
                LastRequestUri = request.RequestUri;
                LastMultipartParts = new List<CapturedPart>();

                if (request.Content is MultipartFormDataContent multipart)
                {
                    foreach (var part in multipart)
                    {
                        var disposition = part.Headers.ContentDisposition;
                        var name = disposition?.Name?.Trim('"');
                        var fileName = disposition?.FileName?.Trim('"');
                        var contentType = part.Headers.ContentType?.MediaType;
                        var bytes = await part.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
                        var stringValue = fileName == null ? Encoding.UTF8.GetString(bytes) : null;

                        LastMultipartParts.Add(new CapturedPart
                        {
                            Name = name,
                            FileName = fileName,
                            ContentType = contentType,
                            StringValue = stringValue,
                            ByteValue = bytes
                        });
                    }
                }

                return await handler(request, cancellationToken).ConfigureAwait(false);
            }
        }

        private static ElevenLabsClient CreateClient(StubHttpMessageHandler handler)
        {
            var httpClient = new HttpClient(handler);
            var auth = new ElevenLabsAuthentication("test-api-key");
            var settings = new ElevenLabsClientSettings();
            return new ElevenLabsClient(auth, settings, httpClient);
        }

        private static HttpResponseMessage JsonResponse(string json, HttpStatusCode statusCode = HttpStatusCode.OK)
            => new(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

        [Test]
        public async Task Test_01_ConvertAsync_PostsToCorrectUrl_WithQueryParams_AndAll30FormFields()
        {
            const string responseJson = """
                {
                  "language_code": "eng",
                  "language_probability": 0.99,
                  "text": "Hello Alice!",
                  "transcription_id": "tr_full_001",
                  "channel_index": 0,
                  "audio_duration_secs": 3.45,
                  "speaker_names": {
                    "speaker_0": "Alice"
                  },
                  "additional_formats": [
                    {
                      "requested_format": "srt",
                      "file_extension": "srt",
                      "content_type": "text/plain",
                      "is_base64_encoded": false,
                      "content": "1\n00:00:00,000 --> 00:00:01,000\nHello Alice!\n"
                    }
                  ],
                  "entities": [
                    {
                      "text": "Alice",
                      "entity_type": "person_name",
                      "start_char": 6,
                      "end_char": 11
                    }
                  ],
                  "edited_transcript": {
                    "text": "Hello, Alice!",
                    "edited_text": "Hello, Alice!",
                    "kind": "transcript"
                  },
                  "words": [
                    {
                      "text": "Hello",
                      "start": 0.0,
                      "end": 0.5,
                      "type": "word",
                      "speaker_id": "speaker_0",
                      "logprob": -0.12,
                      "channel_index": 0,
                      "characters": [
                        { "text": "H", "start": 0.0, "end": 0.1 },
                        { "text": "e", "start": 0.1, "end": 0.2 }
                      ]
                    }
                  ]
                }
                """;

            var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(JsonResponse(responseJson)));
            using var client = CreateClient(handler);
            var audioBytes = new byte[] { 1, 2, 3, 4 };
            using var audioStream = new MemoryStream(audioBytes);

            var request = new SpeechToTextRequest("scribe_v3")
            {
                AudioFile = audioStream,
                FileName = "meeting.wav",
                Token = "tok 123",
                EnableLogging = false,
                LanguageCode = "en",
                SecondaryLanguageCodes = new[] { "fr", "es" },
                NumbersFormat = "digits",
                TranscriptEdit = "Fix punctuation.",
                TagAudioEvents = true,
                NumSpeakers = 3,
                TimestampsGranularity = "character",
                Diarize = true,
                DiarizationThreshold = 0.25,
                AdditionalFormats = new[]
                {
                    new TranscriptExportOptions
                    {
                        Format = "srt",
                        IncludeSpeakers = true,
                        IncludeTimestamps = true,
                        MaxCharactersPerLine = 42
                    }
                },
                FileFormat = "other",
                CloudStorageUrl = "https://storage.example.com/audio.wav",
                SourceUrl = "https://cdn.example.com/audio.wav",
                Webhook = false,
                WebhookId = "wh_123",
                Temperature = 0.75,
                Seed = 12345,
                UseMultiChannel = false,
                MultichannelOutputStyle = "separate",
                WebhookMetadata = new Dictionary<string, string> { ["job_id"] = "job_42" },
                EntityDetection = new[] { "pii", "person_name" },
                NoVerbatim = true,
                UseSpeakerLibrary = true,
                DetectSpeakerRoles = true,
                InferSpeakerNames = true,
                EntityRedaction = new[] { "pii" },
                EntityRedactionMode = "entity_type",
                Keyterms = new[] { "ElevenLabs", "Scribe" }
            };

            var previousCulture = CultureInfo.CurrentCulture;
            try
            {
                // Verify InvariantCulture formatting under a comma-decimal culture
                CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
                var result = await client.SpeechToTextEndpoint.ConvertAsync(request);

                Assert.AreEqual(HttpMethod.Post, handler.LastMethod);
                Assert.AreEqual("https://api.elevenlabs.io/v1/speech-to-text?token=tok%20123&enable_logging=false", handler.LastRequestUri.AbsoluteUri);

                string GetSingle(string name)
                {
                    var matches = handler.LastMultipartParts.Where(p => p.Name == name).ToList();
                    Assert.AreEqual(1, matches.Count, $"Expected exactly 1 part for '{name}', found {matches.Count}");
                    return matches[0].StringValue;
                }

                List<string> GetMultiple(string name)
                    => handler.LastMultipartParts.Where(p => p.Name == name).Select(p => p.StringValue).ToList();

                var filePart = handler.LastMultipartParts.Single(p => p.Name == "file");
                Assert.AreEqual("meeting.wav", filePart.FileName);
                Assert.AreEqual("application/octet-stream", filePart.ContentType);
                CollectionAssert.AreEqual(audioBytes, filePart.ByteValue);

                Assert.AreEqual("scribe_v3", GetSingle("model_id"));
                Assert.AreEqual("en", GetSingle("language_code"));
                CollectionAssert.AreEqual(new[] { "fr", "es" }, GetMultiple("secondary_language_codes"));
                Assert.AreEqual("digits", GetSingle("numbers_format"));
                Assert.AreEqual("Fix punctuation.", GetSingle("transcript_edit"));
                Assert.AreEqual("true", GetSingle("tag_audio_events"));
                Assert.AreEqual("3", GetSingle("num_speakers"));
                Assert.AreEqual("character", GetSingle("timestamps_granularity"));
                Assert.AreEqual("true", GetSingle("diarize"));
                Assert.AreEqual("0.25", GetSingle("diarization_threshold"));
                Assert.AreEqual("other", GetSingle("file_format"));
                Assert.AreEqual("https://storage.example.com/audio.wav", GetSingle("cloud_storage_url"));
                Assert.AreEqual("https://cdn.example.com/audio.wav", GetSingle("source_url"));
                Assert.AreEqual("false", GetSingle("webhook"));
                Assert.AreEqual("wh_123", GetSingle("webhook_id"));
                Assert.AreEqual("0.75", GetSingle("temperature"));
                Assert.AreEqual("12345", GetSingle("seed"));
                Assert.AreEqual("false", GetSingle("use_multi_channel"));
                Assert.AreEqual("separate", GetSingle("multichannel_output_style"));
                CollectionAssert.AreEqual(new[] { "pii", "person_name" }, GetMultiple("entity_detection"));
                Assert.AreEqual("true", GetSingle("no_verbatim"));
                Assert.AreEqual("true", GetSingle("use_speaker_library"));
                Assert.AreEqual("true", GetSingle("detect_speaker_roles"));
                Assert.AreEqual("true", GetSingle("infer_speaker_names"));
                CollectionAssert.AreEqual(new[] { "pii" }, GetMultiple("entity_redaction"));
                Assert.AreEqual("entity_type", GetSingle("entity_redaction_mode"));
                CollectionAssert.AreEqual(new[] { "ElevenLabs", "Scribe" }, GetMultiple("keyterms"));

                using var formatsDoc = JsonDocument.Parse(GetSingle("additional_formats"));
                Assert.AreEqual(JsonValueKind.Array, formatsDoc.RootElement.ValueKind);
                Assert.AreEqual("srt", formatsDoc.RootElement[0].GetProperty("format").GetString());
                Assert.AreEqual(42, formatsDoc.RootElement[0].GetProperty("max_characters_per_line").GetInt32());

                using var metadataDoc = JsonDocument.Parse(GetSingle("webhook_metadata"));
                Assert.AreEqual("job_42", metadataDoc.RootElement.GetProperty("job_id").GetString());

                // Verify response deserialization
                Assert.IsNotNull(result);
                Assert.AreEqual("eng", result.LanguageCode);
                Assert.AreEqual(0.99, result.LanguageProbability);
                Assert.AreEqual("Hello Alice!", result.Text);
                Assert.AreEqual("tr_full_001", result.TranscriptionId);
                Assert.AreEqual(0, result.ChannelIndex);
                Assert.AreEqual(3.45, result.AudioDurationSecs);
                Assert.AreEqual("Alice", result.SpeakerNames["speaker_0"]);
                Assert.AreEqual(1, result.AdditionalFormats.Length);
                Assert.AreEqual("srt", result.AdditionalFormats[0].RequestedFormat);
                Assert.AreEqual(1, result.Entities.Length);
                Assert.AreEqual("person_name", result.Entities[0].EntityType);
                Assert.AreEqual(6, result.Entities[0].StartChar);
                Assert.AreEqual(11, result.Entities[0].EndChar);

                Assert.IsInstanceOf<EditedTranscript>(result.EditedTranscript);
                var edited = (EditedTranscript)result.EditedTranscript;
                Assert.AreEqual("transcript", edited.Kind);
                Assert.AreEqual("Hello, Alice!", edited.Text);
                Assert.AreEqual("Hello, Alice!", edited.EditedText);

                Assert.AreEqual(1, result.Words.Length);
                Assert.AreEqual(0, result.Words[0].ChannelIndex);
                Assert.AreEqual(2, result.Words[0].Characters.Length);
                Assert.AreEqual("H", result.Words[0].Characters[0].Text);
                Assert.AreEqual(0.0, result.Words[0].Characters[0].Start);
                Assert.AreEqual(0.1, result.Words[0].Characters[0].End);
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }

        [Test]
        public async Task Test_02_ConvertAsync_SourceUrlWithoutAudioFile_OmitsFilePartAndQueryString()
        {
            const string responseJson = """
                {
                  "language_code": "en",
                  "language_probability": 0.95,
                  "text": "Remote audio",
                  "words": []
                }
                """;

            var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(JsonResponse(responseJson)));
            using var client = CreateClient(handler);

            var request = new SpeechToTextRequest("scribe_v2")
            {
                SourceUrl = "https://example.com/video.mp4",
                WebhookMetadata = "{\"request_id\":\"abc\"}"
            };

            var response = await client.SpeechToTextEndpoint.ConvertAsync(request);

            Assert.AreEqual(HttpMethod.Post, handler.LastMethod);
            Assert.AreEqual("https://api.elevenlabs.io/v1/speech-to-text", handler.LastRequestUri.AbsoluteUri);
            Assert.IsFalse(handler.LastMultipartParts.Any(p => p.Name == "file"));
            Assert.AreEqual("https://example.com/video.mp4", handler.LastMultipartParts.Single(p => p.Name == "source_url").StringValue);
            Assert.AreEqual("{\"request_id\":\"abc\"}", handler.LastMultipartParts.Single(p => p.Name == "webhook_metadata").StringValue);
            Assert.AreEqual("Remote audio", response.Text);
        }

        [Test]
        public async Task Test_03_ConvertAsync_NullTimestamps_And_EditedTranscriptError_DeserializeWithoutThrowing()
        {
            const string responseJson = """
                {
                  "language_code": "en",
                  "language_probability": 0.97,
                  "text": "Hi",
                  "words": [
                    {
                      "text": "Hi",
                      "start": null,
                      "end": null,
                      "type": "word",
                      "speaker_id": null,
                      "logprob": -0.05,
                      "characters": [
                        { "text": "H", "start": null, "end": null }
                      ]
                    }
                  ],
                  "edited_transcript": {
                    "error_type": "edit_failed",
                    "message": "Could not produce edit",
                    "kind": "error"
                  }
                }
                """;

            var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(JsonResponse(responseJson)));
            using var client = CreateClient(handler);

            var request = new SpeechToTextRequest("scribe_v2")
            {
                CloudStorageUrl = "https://storage.googleapis.com/bucket/sample.mp3"
            };

            var response = await client.SpeechToTextEndpoint.ConvertAsync(request);

            Assert.IsNotNull(response);
            Assert.AreEqual(1, response.Words.Length);
            Assert.IsNull(response.Words[0].Start);
            Assert.IsNull(response.Words[0].End);
            Assert.IsNull(response.Words[0].Characters[0].Start);
            Assert.IsNull(response.Words[0].Characters[0].End);

            Assert.IsInstanceOf<TranscriptEditError>(response.EditedTranscript);
            var editError = (TranscriptEditError)response.EditedTranscript;
            Assert.AreEqual("error", editError.Kind);
            Assert.AreEqual("edit_failed", editError.ErrorType);
            Assert.AreEqual("Could not produce edit", editError.Message);
        }

        [Test]
        public async Task Test_04_ConvertMultichannelAsync_And_ConvertWebhookAsync()
        {
            const string multichannelJson = """
                {
                  "transcription_id": "tr_multi_1",
                  "audio_duration_secs": 12.5,
                  "transcripts": [
                    {
                      "language_code": "en",
                      "language_probability": 0.98,
                      "text": "Channel one.",
                      "channel_index": 0,
                      "words": []
                    },
                    {
                      "language_code": "en",
                      "language_probability": 0.96,
                      "text": "Channel two.",
                      "channel_index": 1,
                      "words": []
                    }
                  ]
                }
                """;

            var multiHandler = new StubHttpMessageHandler((_, _) => Task.FromResult(JsonResponse(multichannelJson)));
            using var multiClient = CreateClient(multiHandler);

            var multiResponse = await multiClient.SpeechToTextEndpoint.ConvertMultichannelAsync(new SpeechToTextRequest("scribe_v2")
            {
                SourceUrl = "https://example.com/stereo.wav",
                UseMultiChannel = true
            });

            Assert.AreEqual("https://api.elevenlabs.io/v1/speech-to-text", multiHandler.LastRequestUri.AbsoluteUri);
            Assert.AreEqual("tr_multi_1", multiResponse.TranscriptionId);
            Assert.AreEqual(12.5, multiResponse.AudioDurationSecs);
            Assert.AreEqual(2, multiResponse.Transcripts.Length);
            Assert.AreEqual("Channel one.", multiResponse.Transcripts[0].Text);
            Assert.AreEqual(1, multiResponse.Transcripts[1].ChannelIndex);

            const string webhookJson = """
                {
                  "message": "Request accepted. Transcription result will be sent to the webhook.",
                  "request_id": "req_999",
                  "transcription_id": "tr_hook_1"
                }
                """;

            var webhookHandler = new StubHttpMessageHandler((_, _) => Task.FromResult(JsonResponse(webhookJson, HttpStatusCode.Accepted)));
            using var webhookClient = CreateClient(webhookHandler);

            var webhookResponse = await webhookClient.SpeechToTextEndpoint.ConvertWebhookAsync(new SpeechToTextRequest("scribe_v2")
            {
                SourceUrl = "https://example.com/async.mp3",
                Webhook = true
            });

            Assert.AreEqual("https://api.elevenlabs.io/v1/speech-to-text", webhookHandler.LastRequestUri.AbsoluteUri);
            Assert.AreEqual("req_999", webhookResponse.RequestId);
            Assert.AreEqual("tr_hook_1", webhookResponse.TranscriptionId);
            Assert.AreEqual("Request accepted. Transcription result will be sent to the webhook.", webhookResponse.Message);
        }

        [Test]
        public async Task Test_05_GetTranscriptAsync_SingleAndMultichannel()
        {
            const string singleJson = """
                {
                  "language_code": "en",
                  "language_probability": 0.99,
                  "text": "Stored transcript",
                  "transcription_id": "tr_123",
                  "words": []
                }
                """;

            var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(JsonResponse(singleJson)));
            using var client = CreateClient(handler);

            var single = await client.SpeechToTextEndpoint.GetTranscriptAsync("tr_123");
            Assert.AreEqual(HttpMethod.Get, handler.LastMethod);
            Assert.AreEqual("https://api.elevenlabs.io/v1/speech-to-text/transcripts/tr_123", handler.LastRequestUri.AbsoluteUri);
            Assert.AreEqual("Stored transcript", single.Text);
            Assert.AreEqual("tr_123", single.TranscriptionId);

            const string multiJson = """
                {
                  "transcription_id": "tr_456",
                  "transcripts": [
                    {
                      "language_code": "en",
                      "language_probability": 0.99,
                      "text": "Ch0",
                      "words": []
                    }
                  ]
                }
                """;

            var multiHandler = new StubHttpMessageHandler((_, _) => Task.FromResult(JsonResponse(multiJson)));
            using var multiClient = CreateClient(multiHandler);

            var multi = await multiClient.SpeechToTextEndpoint.GetMultichannelTranscriptAsync("tr_456");
            Assert.AreEqual(HttpMethod.Get, multiHandler.LastMethod);
            Assert.AreEqual("https://api.elevenlabs.io/v1/speech-to-text/transcripts/tr_456", multiHandler.LastRequestUri.AbsoluteUri);
            Assert.AreEqual("tr_456", multi.TranscriptionId);
            Assert.AreEqual(1, multi.Transcripts.Length);
        }

        [Test]
        public async Task Test_06_DeleteTranscriptAsync()
        {
            var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(JsonResponse("{}")));
            using var client = CreateClient(handler);

            var deleted = await client.SpeechToTextEndpoint.DeleteTranscriptAsync("tr_789");

            Assert.IsTrue(deleted);
            Assert.AreEqual(HttpMethod.Delete, handler.LastMethod);
            Assert.AreEqual("https://api.elevenlabs.io/v1/speech-to-text/transcripts/tr_789", handler.LastRequestUri.AbsoluteUri);
        }

        [Test]
        public void Test_07_Validation_ThrowsOnMissingSourceOrInvalidTranscriptId()
        {
            var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(JsonResponse("{}")));
            using var client = CreateClient(handler);

            Assert.ThrowsAsync<ArgumentNullException>(() => client.SpeechToTextEndpoint.ConvertAsync(null));
            Assert.ThrowsAsync<ArgumentException>(() => client.SpeechToTextEndpoint.ConvertAsync(new SpeechToTextRequest("scribe_v2")));
            Assert.ThrowsAsync<ArgumentException>(() => client.SpeechToTextEndpoint.ConvertAsync(new SpeechToTextRequest("   ")
            {
                SourceUrl = "https://example.com/audio.mp3"
            }));

            Assert.ThrowsAsync<ArgumentException>(() => client.SpeechToTextEndpoint.GetTranscriptAsync(null));
            Assert.ThrowsAsync<ArgumentException>(() => client.SpeechToTextEndpoint.GetTranscriptAsync(""));
            Assert.ThrowsAsync<ArgumentException>(() => client.SpeechToTextEndpoint.GetTranscriptAsync("   "));

            Assert.ThrowsAsync<ArgumentException>(() => client.SpeechToTextEndpoint.DeleteTranscriptAsync(null));
            Assert.ThrowsAsync<ArgumentException>(() => client.SpeechToTextEndpoint.DeleteTranscriptAsync(""));
            Assert.ThrowsAsync<ArgumentException>(() => client.SpeechToTextEndpoint.DeleteTranscriptAsync("   "));
        }

        [Test]
        public async Task Test_08_BackwardsCompatibility_ExistingConstructor()
        {
            const string responseJson = """
                {
                  "language_code": "en",
                  "language_probability": 0.98,
                  "text": "Legacy call",
                  "words": []
                }
                """;

            var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(JsonResponse(responseJson)));
            using var client = CreateClient(handler);
            using var stream = new MemoryStream(new byte[] { 9, 8, 7 });

            var request = new SpeechToTextRequest(
                audioFile: stream,
                modelId: "scribe_v1",
                languageCode: "en",
                tagAudioEvents: true,
                numSpeakers: 2,
                timestamps: true,
                diarize: true);

            var response = await client.SpeechToTextEndpoint.ConvertAsync(request);

            Assert.AreEqual("https://api.elevenlabs.io/v1/speech-to-text", handler.LastRequestUri.AbsoluteUri);
            Assert.AreEqual("audio.mp3", handler.LastMultipartParts.Single(p => p.Name == "file").FileName);
            Assert.AreEqual("word", handler.LastMultipartParts.Single(p => p.Name == "timestamps_granularity").StringValue);
            Assert.AreEqual("Legacy call", response.Text);
        }
    }
}
