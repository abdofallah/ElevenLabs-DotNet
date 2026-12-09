// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Dubbing;
using ElevenLabs.History;
using ElevenLabs.Models;
using ElevenLabs.SoundGeneration;
using ElevenLabs.SpeechToText;
using ElevenLabs.TextToSpeech;
using ElevenLabs.VoiceGeneration;
using ElevenLabs.Voices;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ElevenLabs.Tests.Offline
{
    internal sealed class OfflineHttpEndpointsTests : OfflineTestBase
    {
        private const string VoiceId = "pNInz6obpgDQGcFmaJgB";
        private const string SampleId = "sample_001";
        private const string HistoryItemId1 = "hist_item_001";
        private const string HistoryItemId2 = "hist_item_002";
        private const string DubbingId = "dub_proj_001";

        #region UserEndpoint

        [Test]
        public async Task UserEndpoint_GetUserInfoAndSubscription_CapturesRoutesAndHeaders()
        {
            MockHandler.OnJson(HttpMethod.Get, "/v1/user", """
                {
                  "subscription": {
                    "tier": "creator",
                    "character_count": 1200,
                    "character_limit": 100000,
                    "can_extend_character_limit": true,
                    "allowed_to_extend_character_limit": true,
                    "next_character_count_reset_unix": 1735689600,
                    "voice_limit": 30,
                    "professional_voice_limit": 1,
                    "can_extend_voice_limit": true,
                    "can_use_instant_voice_cloning": true,
                    "can_use_professional_voice_cloning": true,
                    "currency": "usd",
                    "status": "active"
                  },
                  "is_new_user": false,
                  "xi_api_key": "xi-offline-test-api-key",
                  "can_use_delayed_payment_methods": false
                }
                """);

            MockHandler.OnJson(HttpMethod.Get, "/v1/user/subscription", """
                {
                  "tier": "creator",
                  "character_count": 1200,
                  "character_limit": 100000,
                  "can_extend_character_limit": true,
                  "allowed_to_extend_character_limit": true,
                  "next_character_count_reset_unix": 1735689600,
                  "voice_limit": 30,
                  "professional_voice_limit": 1,
                  "can_extend_voice_limit": true,
                  "can_use_instant_voice_cloning": true,
                  "can_use_professional_voice_cloning": true,
                  "currency": "usd",
                  "status": "active"
                }
                """);

            var userInfo = await Client.UserEndpoint.GetUserInfoAsync();
            var subscriptionInfo = await Client.UserEndpoint.GetSubscriptionInfoAsync();

            Assert.IsNotNull(userInfo);
            Assert.AreEqual("creator", userInfo.SubscriptionInfo.Tier);
            Assert.IsNotNull(subscriptionInfo);
            Assert.AreEqual(100000, subscriptionInfo.CharacterLimit);

            Assert.AreEqual(2, MockHandler.Requests.Count);
            Assert.AreEqual("https://api.elevenlabs.io/v1/user", MockHandler.Requests[0].RequestUri.ToString());
            Assert.AreEqual("https://api.elevenlabs.io/v1/user/subscription", MockHandler.Requests[1].RequestUri.ToString());
            Assert.AreEqual(TestApiKey, MockHandler.Requests[0].Headers["xi-api-key"].Single());
            Assert.AreEqual("ElevenLabs-DotNet", MockHandler.Requests[0].Headers["User-Agent"].Single());
        }

        #endregion UserEndpoint

        #region ModelsEndpoint

        [Test]
        public async Task ModelsEndpoint_GetModels_DeserializesModelList()
        {
            MockHandler.OnJson(HttpMethod.Get, "/v1/models", """
                [
                  {
                    "model_id": "eleven_multilingual_v2",
                    "name": "Eleven Multilingual v2",
                    "can_be_finetuned": true,
                    "can_do_text_to_speech": true,
                    "can_do_voice_conversion": true,
                    "can_use_style": true,
                    "can_use_speaker_boost": true,
                    "serves_pro_voices": false,
                    "token_cost_factor": 1.0,
                    "description": "Multilingual speech synthesis model",
                    "requires_alpha_access": false,
                    "max_characters_request_free_user": 2500,
                    "max_characters_request_subscribed_user": 5000,
                    "languages": [
                      { "language_id": "en", "name": "English" }
                    ]
                  }
                ]
                """);

            var models = await Client.ModelsEndpoint.GetModelsAsync();

            Assert.IsNotNull(models);
            Assert.AreEqual(1, models.Count);
            Assert.AreEqual("eleven_multilingual_v2", models[0].Id);
            Assert.AreEqual(1, models[0].Languages.Count);
            Assert.AreEqual("en", models[0].Languages[0].Id);
            Assert.AreEqual("https://api.elevenlabs.io/v1/models", MockHandler.Requests.Single().RequestUri.ToString());
        }

        #endregion ModelsEndpoint

        #region VoicesEndpoint

        [Test]
        public async Task VoicesEndpoint_CrudAndSamples_HitsExpectedRoutes()
        {
            var voiceJson = $$"""
                {
                  "voice_id": "{{VoiceId}}",
                  "name": "Adam",
                  "category": "premade",
                  "samples": [
                    {
                      "sample_id": "{{SampleId}}",
                      "file_name": "sample.mp3",
                      "mime_type": "audio/mpeg",
                      "size_bytes": 4,
                      "hash": "abc123"
                    }
                  ],
                  "settings": {
                    "stability": 0.5,
                    "similarity_boost": 0.75,
                    "style": 0.0,
                    "use_speaker_boost": true,
                    "speed": 1.0
                  }
                }
                """;

            var settingsJson = """
                {
                  "stability": 0.5,
                  "similarity_boost": 0.75,
                  "style": 0.1,
                  "use_speaker_boost": true,
                  "speed": 1.0
                }
                """;

            MockHandler.OnJson(HttpMethod.Get, "/v1/voices", $"{{\"voices\":[{voiceJson}]}}");
            MockHandler.OnJson(HttpMethod.Get, "/v1/voices/settings/default", settingsJson);
            MockHandler.OnJson(HttpMethod.Get, $"/v1/voices/{VoiceId}/settings", settingsJson);
            MockHandler.OnJson(HttpMethod.Get, $"/v1/voices/{VoiceId}", voiceJson);
            MockHandler.OnJson(HttpMethod.Post, $"/v1/voices/{VoiceId}/settings/edit", """{"status":"ok"}""");
            MockHandler.OnJson(HttpMethod.Post, "/v1/voices/add", $"{{\"voice_id\":\"{VoiceId}\"}}");
            MockHandler.OnJson(HttpMethod.Post, $"/v1/voices/{VoiceId}/edit", """{"status":"ok"}""");
            MockHandler.OnBinary(HttpMethod.Get, $"/v1/voices/{VoiceId}/samples/{SampleId}/audio", [1, 2, 3, 4]);
            MockHandler.OnJson(HttpMethod.Delete, $"/v1/voices/{VoiceId}/samples/{SampleId}", """{"status":"ok"}""");
            MockHandler.OnJson(HttpMethod.Delete, $"/v1/voices/{VoiceId}", """{"status":"ok"}""");

            var allWithSettings = await Client.VoicesEndpoint.GetAllVoicesAsync(downloadSettings: true);
            Assert.AreEqual(1, allWithSettings.Count);
            Assert.AreEqual(0.5f, allWithSettings[0].Settings.Stability);

            var defaultSettings = await Client.VoicesEndpoint.GetDefaultVoiceSettingsAsync();
            Assert.AreEqual(0.75f, defaultSettings.SimilarityBoost);

            var voice = await Client.VoicesEndpoint.GetVoiceAsync(VoiceId, withSettings: true);
            Assert.AreEqual(VoiceId, voice.Id);

            var editedSettings = await Client.VoicesEndpoint.EditVoiceSettingsAsync(VoiceId, new VoiceSettings(0.6f, 0.8f));
            Assert.IsTrue(editedSettings);

            var addRequest = new VoiceRequest("Test Voice", new byte[] { 10, 20, 30 }, new Dictionary<string, string> { { "accent", "american" } });
            var addedVoice = await Client.VoicesEndpoint.AddVoiceAsync(addRequest);
            Assert.AreEqual(VoiceId, addedVoice.Id);

            var tempSamplePath = Path.Combine(Path.GetTempPath(), $"elevenlabs_test_{Guid.NewGuid():N}.ogg");
            try
            {
                await File.WriteAllBytesAsync(tempSamplePath, [5, 6, 7, 8]);
                var editedVoice = await Client.VoicesEndpoint.EditVoiceAsync(voice, [tempSamplePath], new Dictionary<string, string> { { "key", "value" } });
                Assert.IsTrue(editedVoice);
            }
            finally
            {
                if (File.Exists(tempSamplePath))
                {
                    File.Delete(tempSamplePath);
                }
            }

            var sampleClip = await Client.VoicesEndpoint.DownloadVoiceSampleAudioAsync(voice, voice.Samples[0]);
            Assert.AreEqual(new byte[] { 1, 2, 3, 4 }, sampleClip.ClipData.ToArray());

            var deletedSample = await Client.VoicesEndpoint.DeleteVoiceSampleAsync(VoiceId, SampleId);
            Assert.IsTrue(deletedSample);

            var deletedVoice = await Client.VoicesEndpoint.DeleteVoiceAsync(VoiceId);
            Assert.IsTrue(deletedVoice);

            var getVoiceReq = MockHandler.Requests.First(r => r.AbsolutePath == $"/v1/voices/{VoiceId}" && r.QueryString.Contains("with_settings=true"));
            Assert.AreEqual("true", getVoiceReq.QueryParameters["with_settings"]);
        }

        #endregion VoicesEndpoint

        #region VoicesV2Endpoint

        [Test]
        public async Task VoicesV2Endpoint_GetVoices_SerializesAllQueryFiltersAndPagination()
        {
            MockHandler.On(HttpMethod.Get, "/v2/voices", req =>
            {
                var isSecondPage = req.QueryParameters.TryGetValue("next_page_token", out var token) && token == "page_2_token";
                var json = isSecondPage
                    ? """
                      {
                        "voices": [
                          { "voice_id": "v2_voice_2", "name": "Voice Two", "category": "cloned" }
                        ],
                        "has_more": false,
                        "total_count": 2,
                        "next_page_token": null
                      }
                      """
                    : """
                      {
                        "voices": [
                          { "voice_id": "v2_voice_1", "name": "Voice One", "category": "cloned" }
                        ],
                        "has_more": true,
                        "total_count": 2,
                        "next_page_token": "page_2_token"
                      }
                      """;
                return MockHttpMessageHandler.CreateJsonResponse(json);
            });

            var query = new VoiceQuery(
                pageSize: 1,
                search: "narration",
                sort: "created_at_unix",
                sortDirection: SortDirections.CreatedAtUnix,
                voiceType: VoiceTypes.Personal,
                category: CategoryTypes.Cloned,
                fineTuningState: FineTuningStateTypes.FineTuned,
                collectionId: "col_123",
                includeTotalCount: true,
                voiceIds: ["v2_voice_1", "v2_voice_2"]);

            var page1 = await Client.VoicesV2Endpoint.GetVoicesAsync(query);
            Assert.IsTrue(page1.HasMore);
            Assert.AreEqual(2, page1.TotalCount);
            Assert.AreEqual("page_2_token", page1.NextPageToken);

            var page2 = await Client.VoicesV2Endpoint.GetVoicesAsync(query.WithNextPageToken(page1.NextPageToken));
            Assert.IsFalse(page2.HasMore);
            Assert.AreEqual("v2_voice_2", page2.Voices[0].Id);

            var firstReq = MockHandler.Requests[0];
            Assert.AreEqual("/v2/voices", firstReq.AbsolutePath);
            Assert.AreEqual("1", firstReq.QueryParameters["page_size"]);
            Assert.AreEqual("narration", firstReq.QueryParameters["search"]);
            Assert.AreEqual("created_at_unix", firstReq.QueryParameters["sort"]);
            Assert.AreEqual("created_at_unix", firstReq.QueryParameters["sort_direction"]);
            Assert.AreEqual("personal", firstReq.QueryParameters["voice_type"]);
            Assert.AreEqual("cloned", firstReq.QueryParameters["category"]);
            Assert.AreEqual("fine_tuned", firstReq.QueryParameters["fine_tuning_state"]);
            Assert.AreEqual("col_123", firstReq.QueryParameters["collection_id"]);
            Assert.AreEqual("True", firstReq.QueryParameters["include_total_count"]);
            Assert.AreEqual("v2_voice_1,v2_voice_2", firstReq.QueryParameters["voice_ids"]);

            var secondReq = MockHandler.Requests[1];
            Assert.AreEqual("page_2_token", secondReq.QueryParameters["next_page_token"]);
        }

        #endregion VoicesV2Endpoint

        #region SharedVoicesEndpoint

        [Test]
        public async Task SharedVoicesEndpoint_GetSharedVoices_SerializesAllFilters()
        {
            MockHandler.OnJson(HttpMethod.Get, "/v1/shared-voices", """
                {
                  "voices": [
                    {
                      "public_owner_id": "owner_1",
                      "voice_id": "shared_voice_1",
                      "date_unix": 1700000000,
                      "name": "British Narrator",
                      "accent": "british",
                      "gender": "male",
                      "age": "middle_aged",
                      "category": "professional"
                    }
                  ],
                  "has_more": false
                }
                """);

            var query = new SharedVoiceQuery
            {
                PageSize = 25,
                Category = "professional",
                Gender = "male",
                Age = "middle_aged",
                Accent = "british",
                Language = "en",
                SearchTerms = "narrator",
                UseCases = ["audiobook", "narration"],
                Descriptives = ["calm", "deep"],
                Featured = true,
                ReaderAppEnabled = false,
                OwnerId = "owner_1",
                Sort = "trending",
                Page = 2
            };

            var result = await Client.SharedVoicesEndpoint.GetSharedVoicesAsync(query);

            Assert.IsNotNull(result);
            Assert.AreEqual(1, result.Voices.Count);
            Assert.AreEqual("british", result.Voices[0].Accent);

            var req = MockHandler.Requests.Single();
            Assert.AreEqual("/v1/shared-voices", req.AbsolutePath);
            Assert.AreEqual("25", req.QueryParameters["page_size"]);
            Assert.AreEqual("professional", req.QueryParameters["category"]);
            Assert.AreEqual("male", req.QueryParameters["gender"]);
            Assert.AreEqual("middle_aged", req.QueryParameters["age"]);
            Assert.AreEqual("british", req.QueryParameters["accent"]);
            Assert.AreEqual("en", req.QueryParameters["language"]);
            Assert.AreEqual("narrator", req.QueryParameters["search"]);
            Assert.AreEqual("audiobook,narration", req.QueryParameters["use_cases"]);
            Assert.AreEqual("calm,deep", req.QueryParameters["descriptives"]);
            Assert.AreEqual("true", req.QueryParameters["featured"]);
            Assert.AreEqual("false", req.QueryParameters["reader_app_enabled"]);
            Assert.AreEqual("owner_1", req.QueryParameters["owner_id"]);
            Assert.AreEqual("trending", req.QueryParameters["sort"]);
            Assert.AreEqual("2", req.QueryParameters["page"]);
        }

        #endregion SharedVoicesEndpoint

        #region HistoryEndpoint (including Sound Generation History Scenarios)

        [Test]
        public async Task HistoryEndpoint_GetDownloadBatchAndDelete_CoversSoundGenerationHistoryWorkflows()
        {
            var deletedIds = new HashSet<string>();

            var item1Json = $$"""
                {
                  "history_item_id": "{{HistoryItemId1}}",
                  "request_id": "req_1",
                  "voice_id": "{{VoiceId}}",
                  "model_id": "eleven_multilingual_v2",
                  "voice_name": "Adam",
                  "text": "Star Wars Light Saber parry",
                  "date_unix": 1700000100,
                  "character_count_change_from": 0,
                  "character_count_change_to": 27,
                  "content_type": "audio/mpeg",
                  "state": "created"
                }
                """;

            var item2Json = $$"""
                {
                  "history_item_id": "{{HistoryItemId2}}",
                  "request_id": "req_2",
                  "voice_id": "{{VoiceId}}",
                  "model_id": "eleven_multilingual_v2",
                  "voice_name": "Adam",
                  "text": "Other generated clip",
                  "date_unix": 1700000200,
                  "character_count_change_from": 27,
                  "character_count_change_to": 47,
                  "content_type": "audio/mpeg",
                  "state": "created"
                }
                """;

            MockHandler.On(HttpMethod.Get, "/v1/history", _ =>
            {
                var remaining = new List<string>();
                if (!deletedIds.Contains(HistoryItemId1))
                {
                    remaining.Add(item1Json);
                }

                if (!deletedIds.Contains(HistoryItemId2))
                {
                    remaining.Add(item2Json);
                }

                var listJson = $"{{\"history\":[{string.Join(',', remaining)}],\"last_history_item_id\":\"{HistoryItemId2}\",\"has_more\":false}}";
                return MockHttpMessageHandler.CreateJsonResponse(listJson);
            });

            MockHandler.OnJson(HttpMethod.Get, $"/v1/history/{HistoryItemId1}", item1Json);
            MockHandler.OnJson(HttpMethod.Get, $"/v1/history/{HistoryItemId2}", item2Json);
            MockHandler.OnJson(HttpMethod.Get, $"/v1/voices/{VoiceId}", $"{{\"voice_id\":\"{VoiceId}\",\"name\":\"Adam\"}}");
            MockHandler.OnBinary(HttpMethod.Get, $"/v1/history/{HistoryItemId1}/audio", [0x11, 0x22, 0x33]);
            MockHandler.OnBinary(HttpMethod.Get, $"/v1/history/{HistoryItemId2}/audio", [0x44, 0x55, 0x66]);
            MockHandler.On(HttpMethod.Delete, $"/v1/history/{HistoryItemId1}", _ =>
            {
                deletedIds.Add(HistoryItemId1);
                return MockHttpMessageHandler.CreateJsonResponse("""{"status":"ok"}""");
            });

            // Case 1: GetHistory with pageSize: 20 and startAfterId
            var historyInfo = await Client.HistoryEndpoint.GetHistoryAsync(pageSize: 20, startAfterId: "cursor_0");
            Assert.AreEqual(2, historyInfo.HistoryItems.Count);
            Assert.AreEqual("20", MockHandler.Requests[0].QueryParameters["page_size"]);
            Assert.AreEqual("cursor_0", MockHandler.Requests[0].QueryParameters["start_after_history_item_id"]);

            // Case 2: Download single history item audio (by item and by id)
            var latestItem = historyInfo.HistoryItems.OrderByDescending(i => i.Date).First();
            var downloadedClip = await Client.HistoryEndpoint.DownloadHistoryAudioAsync(latestItem);
            Assert.AreEqual(new byte[] { 0x44, 0x55, 0x66 }, downloadedClip.ClipData.ToArray());

            var downloadedById = await Client.HistoryEndpoint.DownloadHistoryAudioAsync(HistoryItemId1);
            Assert.AreEqual(new byte[] { 0x11, 0x22, 0x33 }, downloadedById.ClipData.ToArray());

            // Case 3: Download single and multiple history items
            var singleBatch = await Client.HistoryEndpoint.DownloadHistoryItemsAsync([HistoryItemId1]);
            Assert.AreEqual(1, singleBatch.Count);
            Assert.AreEqual(HistoryItemId1, singleBatch[0].Id);

            var allBatch = await Client.HistoryEndpoint.DownloadHistoryItemsAsync();
            Assert.AreEqual(2, allBatch.Count);

            // Case 4: Delete matching history item and verify updated history list
            var itemsToDelete = historyInfo.HistoryItems.Where(i => i.Text.Contains("Star Wars Light Saber parry")).ToList();
            Assert.AreEqual(1, itemsToDelete.Count);
            var deleted = await Client.HistoryEndpoint.DeleteHistoryItemAsync(itemsToDelete[0].Id);
            Assert.IsTrue(deleted);

            var updatedHistory = await Client.HistoryEndpoint.GetHistoryAsync();
            Assert.AreEqual(1, updatedHistory.HistoryItems.Count);
            Assert.AreEqual(HistoryItemId2, updatedHistory.HistoryItems[0].Id);
        }

        #endregion HistoryEndpoint

        #region TextToSpeechEndpoint

        [Test]
        public async Task TextToSpeechEndpoint_StandardStreamAndTimestamps_SendsExpectedRoutesAndParsesResponses()
        {
            var audioBytes = new byte[] { 0x49, 0x44, 0x33, 0x03, 0x00 };
            var audioBase64 = Convert.ToBase64String(audioBytes);
            var sseLine = $"{{\"audio_base64\":\"{audioBase64}\",\"alignment\":{{\"characters\":[\"H\",\"i\"],\"character_start_times_seconds\":[0.0,0.1],\"character_end_times_seconds\":[0.1,0.2]}}}}";
            var responseHeaders = new Dictionary<string, string> { { "history-item-id", "tts_hist_001" } };

            MockHandler.OnJson(HttpMethod.Get, "/v1/voices/settings/default", """{"stability":0.5,"similarity_boost":0.75}""");
            MockHandler.OnBinary(HttpMethod.Post, $"/v1/text-to-speech/{VoiceId}", audioBytes, headers: responseHeaders);
            MockHandler.OnBinary(HttpMethod.Post, $"/v1/text-to-speech/{VoiceId}/stream", audioBytes, headers: responseHeaders);
            MockHandler.OnJson(HttpMethod.Post, $"/v1/text-to-speech/{VoiceId}/with-timestamps", sseLine, headers: responseHeaders);
            MockHandler.OnSse(HttpMethod.Post, $"/v1/text-to-speech/{VoiceId}/stream/with-timestamps", $"data: {sseLine}\n\ndata: [DONE]\n", headers: responseHeaders);

            var voice = new Voice(VoiceId, "Adam") { Settings = new VoiceSettings(0.5f, 0.75f) };
            Client.TextToSpeechEndpoint.DisableRetention = false;

            // Standard binary TTS
            var standardClip = await Client.TextToSpeechEndpoint.TextToSpeechAsync(
                new TextToSpeechRequest(voice, "Hi", outputFormat: OutputFormat.MP3_44100_128));
            Assert.AreEqual("tts_hist_001", standardClip.Id);
            Assert.AreEqual(audioBytes, standardClip.ClipData.ToArray());
            Assert.AreEqual($"/v1/text-to-speech/{VoiceId}", MockHandler.Requests[0].AbsolutePath);
            Assert.AreEqual("mp3_44100_128", MockHandler.Requests[0].QueryParameters["output_format"]);
            Assert.AreEqual("false", MockHandler.Requests[0].QueryParameters["enable_logging"]);

            // Streaming binary TTS
            var streamedChunks = new List<VoiceClip>();
            var streamedClip = await Client.TextToSpeechEndpoint.TextToSpeechAsync(
                new TextToSpeechRequest(voice, "Hi", outputFormat: OutputFormat.PCM_24000),
                partialClip =>
                {
                    streamedChunks.Add(partialClip);
                    return Task.CompletedTask;
                });
            Assert.IsNotEmpty(streamedChunks);
            Assert.AreEqual(audioBytes, streamedClip.ClipData.ToArray());
            Assert.AreEqual($"/v1/text-to-speech/{VoiceId}/stream", MockHandler.Requests[1].AbsolutePath);

            // With timestamps
            var timestampedClip = await Client.TextToSpeechEndpoint.TextToSpeechAsync(
                new TextToSpeechRequest(voice, "Hi", withTimestamps: true));
            Assert.AreEqual(2, timestampedClip.TimestampedTranscriptCharacters.Length);
            Assert.AreEqual("H", timestampedClip.TimestampedTranscriptCharacters[0].Character);
            Assert.AreEqual($"/v1/text-to-speech/{VoiceId}/with-timestamps", MockHandler.Requests[2].AbsolutePath);

            // Streaming with timestamps (SSE)
            var ssePartials = new List<VoiceClip>();
            var sseClip = await Client.TextToSpeechEndpoint.TextToSpeechAsync(
                new TextToSpeechRequest(voice, "Hi", outputFormat: OutputFormat.PCM_24000, withTimestamps: true),
                partialClip =>
                {
                    ssePartials.Add(partialClip);
                    return Task.CompletedTask;
                });
            Assert.AreEqual(1, ssePartials.Count);
            Assert.AreEqual(2, sseClip.TimestampedTranscriptCharacters.Length);
            Assert.AreEqual($"/v1/text-to-speech/{VoiceId}/stream/with-timestamps", MockHandler.Requests[3].AbsolutePath);
        }

        #endregion TextToSpeechEndpoint

        #region SpeechToTextEndpoint

        [Test]
        public async Task SpeechToTextEndpoint_ConvertAsync_UsesExactSingleRouteAndMultipartPayload()
        {
            MockHandler.OnJson(HttpMethod.Post, "/v1/speech-to-text", """
                {
                  "text": "Hello world",
                  "language_code": "en",
                  "language_probability": 0.99,
                  "transcription_id": "trans_001",
                  "words": [
                    { "text": "Hello", "start": 0.0, "end": 0.4, "type": "word", "speaker_id": "speaker_0" },
                    { "text": "world", "start": 0.5, "end": 0.9, "type": "word", "speaker_id": "speaker_0" }
                  ]
                }
                """);

            await using var audioStream = new MemoryStream(Encoding.UTF8.GetBytes("fake-mp3-bytes"));
            var request = new SpeechToTextRequest(
                audioFile: audioStream,
                modelId: "scribe_v1",
                languageCode: "en",
                tagAudioEvents: true,
                numSpeakers: 2,
                timestamps: true,
                diarize: true);

            var response = await Client.SpeechToTextEndpoint.ConvertAsync(request);

            Assert.IsNotNull(response);
            Assert.AreEqual("Hello world", response.Text);
            Assert.AreEqual("en", response.LanguageCode);
            Assert.AreEqual("trans_001", response.TranscriptionId);
            Assert.AreEqual(2, response.Words.Length);

            var captured = MockHandler.Requests.Single();
            Assert.AreEqual(HttpMethod.Post, captured.Method);
            // Explicitly guard against doubled path regression (/v1/speech-to-textspeech-to-text)
            Assert.AreEqual("https://api.elevenlabs.io/v1/speech-to-text", captured.RequestUri.ToString());
            Assert.AreEqual("/v1/speech-to-text", captured.AbsolutePath);
            StringAssert.Contains("multipart/form-data", captured.ContentType);
            StringAssert.Contains("name=model_id", captured.Body);
            StringAssert.Contains("scribe_v1", captured.Body);
            StringAssert.Contains("name=language_code", captured.Body);
            StringAssert.Contains("name=num_speakers", captured.Body);
            StringAssert.Contains("name=timestamps_granularity", captured.Body);
            StringAssert.Contains("word", captured.Body);
            StringAssert.Contains("name=diarize", captured.Body);
        }

        #endregion SpeechToTextEndpoint

        #region VoiceGenerationEndpoint

        [Test]
        public async Task VoiceGenerationEndpoint_OptionsPreviewAndCreate_HitsExpectedRoutes()
        {
            MockHandler.OnJson(HttpMethod.Get, "/v1/voice-generation/generate-voice/parameters", """
                {
                  "genders": [{ "name": "Female", "code": "female" }],
                  "accents": [{ "name": "American", "code": "american" }],
                  "ages": [{ "name": "Young", "code": "young" }],
                  "minimum_characters": 100,
                  "maximum_characters": 1000,
                  "minimum_accent_strength": 0.3,
                  "maximum_accent_strength": 2.0
                }
                """);

            MockHandler.OnBinary(
                HttpMethod.Post,
                "/v1/voice-generation/generate-voice",
                [0xAA, 0xBB, 0xCC],
                headers: new Dictionary<string, string> { { "generated_voice_id", "gen_voice_001" } });

            MockHandler.OnJson(HttpMethod.Post, "/v1/voice-generation/create-voice", """
                {
                  "voice_id": "created_voice_001",
                  "name": "Generated Voice"
                }
                """);

            var options = await Client.VoiceGenerationEndpoint.GetVoiceGenerationOptionsAsync();
            Assert.AreEqual(1, options.Genders.Count);
            Assert.AreEqual("female", options.Genders[0].Code);

            var previewRequest = new GeneratedVoicePreviewRequest(
                new string('a', 120),
                options.Genders[0],
                options.Accents[0],
                options.Ages[0]);
            var (generatedVoiceId, audioData) = await Client.VoiceGenerationEndpoint.GenerateVoicePreviewAsync(previewRequest);
            Assert.AreEqual("gen_voice_001", generatedVoiceId);
            Assert.AreEqual(new byte[] { 0xAA, 0xBB, 0xCC }, audioData.ToArray());

            var created = await Client.VoiceGenerationEndpoint.CreateVoiceAsync(
                new CreateVoiceRequest("Generated Voice", "Offline test voice", generatedVoiceId));
            Assert.AreEqual("created_voice_001", created.Id);

            Assert.AreEqual("/v1/voice-generation/generate-voice/parameters", MockHandler.Requests[0].AbsolutePath);
            Assert.AreEqual("/v1/voice-generation/generate-voice", MockHandler.Requests[1].AbsolutePath);
            Assert.AreEqual("/v1/voice-generation/create-voice", MockHandler.Requests[2].AbsolutePath);
        }

        #endregion VoiceGenerationEndpoint

        #region SoundGenerationEndpoint

        [Test]
        public async Task SoundGenerationEndpoint_GenerateSound_PostsJsonAndReturnsBinaryClip()
        {
            MockHandler.OnBinary(HttpMethod.Post, "/v1/sound-generation", [0x01, 0x02, 0x03, 0x04]);

            var request = new SoundGenerationRequest("Star Wars Light Saber parry", duration: 2.5f, promptInfluence: 0.4f);
            var clip = await Client.SoundGenerationEndpoint.GenerateSoundAsync(request);

            Assert.IsNotNull(clip);
            Assert.AreEqual("Star Wars Light Saber parry", clip.Text);
            Assert.AreEqual(new byte[] { 0x01, 0x02, 0x03, 0x04 }, clip.ClipData.ToArray());

            var captured = MockHandler.Requests.Single();
            Assert.AreEqual(HttpMethod.Post, captured.Method);
            Assert.AreEqual("https://api.elevenlabs.io/v1/sound-generation", captured.RequestUri.ToString());
            StringAssert.Contains("\"text\":\"Star Wars Light Saber parry\"", captured.Body);

            // Also verify SoundHistoryItem model deserialization
            var soundHistoryItem = JsonSerializer.Deserialize<SoundHistoryItem>("""
                {
                  "sound_generation_history_item_id": "snd_hist_1",
                  "text": "Star Wars Light Saber parry",
                  "created_at_unix": 1700000000,
                  "content_type": "audio/mpeg"
                }
                """, ElevenLabsClient.JsonSerializationOptions);
            Assert.AreEqual("snd_hist_1", soundHistoryItem.Id);
            Assert.AreEqual("Star Wars Light Saber parry", soundHistoryItem.Text);
        }

        #endregion SoundGenerationEndpoint

        #region DubbingEndpoint

        [Test]
        public async Task DubbingEndpoint_DubPollStreamTranscriptAndDelete_HitsAllRoutes()
        {
            var pollCount = 0;

            MockHandler.OnJson(HttpMethod.Post, "/v1/dubbing", $$"""
                {
                  "dubbing_id": "{{DubbingId}}",
                  "expected_duration_sec": 0.01
                }
                """);

            MockHandler.On(HttpMethod.Get, $"/v1/dubbing/{DubbingId}", _ =>
            {
                pollCount++;
                var status = pollCount == 1 ? "dubbing" : "dubbed";
                return MockHttpMessageHandler.CreateJsonResponse($$"""
                    {
                      "dubbing_id": "{{DubbingId}}",
                      "name": "Offline Dub",
                      "status": "{{status}}",
                      "target_languages": ["en"]
                    }
                    """);
            });

            MockHandler.OnText(HttpMethod.Get, $"/v1/dubbing/{DubbingId}/transcript/en", "1\n00:00:00,000 --> 00:00:01,000\nHello\n");
            MockHandler.OnBinary(HttpMethod.Get, $"/v1/dubbing/{DubbingId}/audio/en", [0xDE, 0xAD, 0xBE, 0xEF], mediaType: "audio/mpeg");
            MockHandler.OnJson(HttpMethod.Delete, $"/v1/dubbing/{DubbingId}", """{"status":"ok"}""");

            var progressStatuses = new List<string>();
            var progress = new SynchronousProgress<DubbingProjectMetadata>(m => progressStatuses.Add(m.Status));

            var request = new DubbingRequest(
                new Uri("https://example.com/sample.mp4"),
                sourceLanguage: "es",
                targetLanguage: "en",
                numberOfSpeakers: 1,
                watermark: true,
                dropBackgroundAudio: true,
                useProfanityFilter: true);

            var metadata = await Client.DubbingEndpoint.DubAsync(
                request,
                maxRetries: 5,
                pollingInterval: TimeSpan.FromMilliseconds(1),
                progress: progress);

            Assert.AreEqual(DubbingId, metadata.DubbingId);
            Assert.AreEqual("dubbed", metadata.Status);
            Assert.AreEqual(new[] { "dubbing", "dubbed" }, progressStatuses);

            var transcript = await Client.DubbingEndpoint.GetTranscriptForDubAsync(DubbingId, "en", DubbingFormat.WebVtt);
            StringAssert.Contains("Hello", transcript);

            var streamedBytes = new List<byte>();
            await foreach (var chunk in Client.DubbingEndpoint.GetDubbedFileAsync(DubbingId, "en", bufferSize: 2))
            {
                streamedBytes.AddRange(chunk);
            }
            Assert.AreEqual(new byte[] { 0xDE, 0xAD, 0xBE, 0xEF }, streamedBytes.ToArray());

            var deleted = await Client.DubbingEndpoint.DeleteDubbingProjectAsync(DubbingId);
            Assert.IsTrue(deleted);

            var transcriptReq = MockHandler.Requests.Single(r => r.AbsolutePath == $"/v1/dubbing/{DubbingId}/transcript/en");
            Assert.AreEqual("webvtt", transcriptReq.QueryParameters["format_type"]);
        }

        private sealed class SynchronousProgress<T>(Action<T> handler) : IProgress<T>
        {
            public void Report(T value) => handler(value);
        }

        #endregion DubbingEndpoint
    }
}
