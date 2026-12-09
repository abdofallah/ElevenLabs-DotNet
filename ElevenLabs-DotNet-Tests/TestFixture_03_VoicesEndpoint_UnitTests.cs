// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Voices;
using NUnit.Framework;
using System;
using System.Collections.Generic;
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
    internal class TestFixture_03_VoicesEndpoint_UnitTests
    {
        private sealed class CapturedRequest
        {
            public HttpMethod Method { get; init; }
            public Uri RequestUri { get; init; }
            public string Body { get; init; }
            public Dictionary<string, List<string>> MultipartFields { get; init; }
            public List<string> MultipartFileNames { get; init; }
        }

        private sealed class MockHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> responder;

            public List<CapturedRequest> Requests { get; } = new();

            public MockHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
            {
                this.responder = responder;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string body = null;
                Dictionary<string, List<string>> multipartFields = null;
                List<string> multipartFileNames = null;

                if (request.Content is MultipartFormDataContent multipart)
                {
                    multipartFields = new Dictionary<string, List<string>>();
                    multipartFileNames = new List<string>();

                    foreach (var part in multipart)
                    {
                        var name = part.Headers.ContentDisposition?.Name?.Trim('"');
                        var fileName = part.Headers.ContentDisposition?.FileName?.Trim('"');

                        if (!string.IsNullOrEmpty(fileName))
                        {
                            multipartFileNames.Add(fileName);
                        }
                        else if (!string.IsNullOrEmpty(name))
                        {
                            var value = await part.ReadAsStringAsync(cancellationToken);

                            if (!multipartFields.TryGetValue(name, out var values))
                            {
                                values = new List<string>();
                                multipartFields[name] = values;
                            }

                            values.Add(value);
                        }
                    }
                }
                else if (request.Content != null)
                {
                    body = await request.Content.ReadAsStringAsync(cancellationToken);
                }

                Requests.Add(new CapturedRequest
                {
                    Method = request.Method,
                    RequestUri = request.RequestUri,
                    Body = body,
                    MultipartFields = multipartFields,
                    MultipartFileNames = multipartFileNames
                });

                return responder(request);
            }
        }

        private static ElevenLabsClient CreateClient(MockHttpMessageHandler handler)
        {
            var httpClient = new HttpClient(handler);
            var auth = new ElevenLabsAuthentication("test-api-key");
            return new ElevenLabsClient(auth, httpClient: httpClient);
        }

        private static HttpResponseMessage JsonResponse(string json, HttpStatusCode statusCode = HttpStatusCode.OK)
            => new(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

        private static Dictionary<string, string> ParseQueryString(Uri uri)
        {
            var result = new Dictionary<string, string>();
            var query = uri.Query.TrimStart('?');

            if (string.IsNullOrEmpty(query))
            {
                return result;
            }

            foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var idx = pair.IndexOf('=');
                if (idx >= 0)
                {
                    result[Uri.UnescapeDataString(pair[..idx])] = Uri.UnescapeDataString(pair[(idx + 1)..]);
                }
            }

            return result;
        }

        [Test]
        public async Task GetAllVoicesAsync_ShowLegacy_And_ExistingOverloads()
        {
            var handler = new MockHttpMessageHandler(req =>
            {
                if (req.RequestUri.AbsolutePath.EndsWith("/settings"))
                {
                    return JsonResponse("""{"stability":0.5,"similarity_boost":0.75}""");
                }

                return JsonResponse("""{"voices":[{"voice_id":"v1","name":"Voice 1","category":"premade","labels":{},"available_for_tiers":[],"high_quality_base_model_ids":[]}]}""");
            });

            using var client = CreateClient(handler);

            // Default overload (downloads settings, no show_legacy)
            var voices1 = await client.VoicesEndpoint.GetAllVoicesAsync();
            Assert.AreEqual(1, voices1.Count);
            Assert.AreEqual("/v1/voices", handler.Requests[0].RequestUri.AbsolutePath);
            Assert.IsEmpty(handler.Requests[0].RequestUri.Query);
            Assert.AreEqual("/v1/voices/v1/settings", handler.Requests[1].RequestUri.AbsolutePath);

            // CancellationToken overload
            handler.Requests.Clear();
            await client.VoicesEndpoint.GetAllVoicesAsync(CancellationToken.None);
            Assert.IsEmpty(handler.Requests[0].RequestUri.Query);

            // downloadSettings + CancellationToken overload
            handler.Requests.Clear();
            await client.VoicesEndpoint.GetAllVoicesAsync(false, CancellationToken.None);
            Assert.AreEqual(1, handler.Requests.Count);
            Assert.IsEmpty(handler.Requests[0].RequestUri.Query);

            // showLegacy = true
            handler.Requests.Clear();
            await client.VoicesEndpoint.GetAllVoicesAsync(false, showLegacy: true);
            Assert.AreEqual(1, handler.Requests.Count);
            Assert.AreEqual("?show_legacy=true", handler.Requests[0].RequestUri.Query);

            // showLegacy = false
            handler.Requests.Clear();
            await client.VoicesEndpoint.GetAllVoicesAsync(false, showLegacy: false);
            Assert.AreEqual(1, handler.Requests.Count);
            Assert.AreEqual("?show_legacy=false", handler.Requests[0].RequestUri.Query);
        }

        [Test]
        public async Task GetVoiceAsync_OmitsDeprecatedWithSettings()
        {
            var handler = new MockHttpMessageHandler(_ =>
                JsonResponse("""{"voice_id":"v1","name":"Rachel","category":"premade","labels":{},"available_for_tiers":[],"high_quality_base_model_ids":[]}"""));

            using var client = CreateClient(handler);

            var voice1 = await client.VoicesEndpoint.GetVoiceAsync("v1");
            Assert.AreEqual("v1", voice1.Id);
            Assert.AreEqual("/v1/voices/v1", handler.Requests[0].RequestUri.AbsolutePath);
            Assert.IsEmpty(handler.Requests[0].RequestUri.Query);

            var voice2 = await client.VoicesEndpoint.GetVoiceAsync("v1", withSettings: true);
            Assert.AreEqual("v1", voice2.Id);
            Assert.AreEqual("/v1/voices/v1", handler.Requests[1].RequestUri.AbsolutePath);
            Assert.IsEmpty(handler.Requests[1].RequestUri.Query);
        }

        [Test]
        public async Task EditVoiceSettingsAsync_UsesSerializationOptions_And_OmitsNulls()
        {
            var handler = new MockHttpMessageHandler(_ => JsonResponse("""{"status":"ok"}"""));
            using var client = CreateClient(handler);

            var partialSettings = new VoiceSettings(
                stability: 0.6f,
                similarityBoost: null,
                style: null,
                speakerBoost: null,
                speed: null,
                cloneStrength: null);

            var ok1 = await client.VoicesEndpoint.EditVoiceSettingsAsync("v1", partialSettings);
            Assert.IsTrue(ok1);
            Assert.AreEqual("/v1/voices/v1/settings/edit", handler.Requests[0].RequestUri.AbsolutePath);

            using (var doc = JsonDocument.Parse(handler.Requests[0].Body))
            {
                Assert.IsTrue(doc.RootElement.TryGetProperty("stability", out var stab));
                Assert.AreEqual(0.6f, stab.GetSingle(), 0.0001f);
                Assert.IsFalse(doc.RootElement.TryGetProperty("similarity_boost", out _));
                Assert.IsFalse(doc.RootElement.TryGetProperty("style", out _));
                Assert.IsFalse(doc.RootElement.TryGetProperty("use_speaker_boost", out _));
                Assert.IsFalse(doc.RootElement.TryGetProperty("speed", out _));
                Assert.IsFalse(doc.RootElement.TryGetProperty("clone_strength", out _));
            }

            var withCloneStrength = new VoiceSettings(cloneStrength: 0.5f);
            var ok2 = await client.VoicesEndpoint.EditVoiceSettingsAsync("v1", withCloneStrength);
            Assert.IsTrue(ok2);

            using (var doc = JsonDocument.Parse(handler.Requests[1].Body))
            {
                Assert.AreEqual(0.75f, doc.RootElement.GetProperty("stability").GetSingle(), 0.0001f);
                Assert.AreEqual(0.75f, doc.RootElement.GetProperty("similarity_boost").GetSingle(), 0.0001f);
                Assert.AreEqual(0.45f, doc.RootElement.GetProperty("style").GetSingle(), 0.0001f);
                Assert.IsTrue(doc.RootElement.GetProperty("use_speaker_boost").GetBoolean());
                Assert.AreEqual(1.0f, doc.RootElement.GetProperty("speed").GetSingle(), 0.0001f);
                Assert.AreEqual(0.5f, doc.RootElement.GetProperty("clone_strength").GetSingle(), 0.0001f);
            }
        }

        [Test]
        public async Task AddVoiceAsync_SendsDescriptionAndRemoveBackgroundNoise()
        {
            var handler = new MockHttpMessageHandler(req =>
            {
                if (req.Method == HttpMethod.Post)
                {
                    return JsonResponse("""{"voice_id":"new_voice_1"}""");
                }

                return JsonResponse("""{"voice_id":"new_voice_1","name":"Cloned Voice","description":"Warm narrator","category":"cloned","labels":{"accent":"american"},"available_for_tiers":[],"high_quality_base_model_ids":[]}""");
            });

            using var client = CreateClient(handler);

            var labels = new Dictionary<string, string> { { "accent", "american" } };
            var request = new VoiceRequest(
                name: "Cloned Voice",
                sample: new byte[] { 1, 2, 3, 4 },
                labels: labels,
                description: "Warm narrator",
                removeBackgroundNoise: true);

            var voice = await client.VoicesEndpoint.AddVoiceAsync(request);
            Assert.AreEqual("new_voice_1", voice.Id);
            Assert.AreEqual("Warm narrator", voice.Description);

            var postReq = handler.Requests[0];
            Assert.AreEqual(HttpMethod.Post, postReq.Method);
            Assert.AreEqual("/v1/voices/add", postReq.RequestUri.AbsolutePath);
            Assert.AreEqual("Cloned Voice", postReq.MultipartFields["name"].Single());
            Assert.AreEqual("Warm narrator", postReq.MultipartFields["description"].Single());
            Assert.AreEqual("true", postReq.MultipartFields["remove_background_noise"].Single());
            Assert.AreEqual("""{"accent":"american"}""", postReq.MultipartFields["labels"].Single());
            Assert.AreEqual(1, postReq.MultipartFileNames.Count);

            // Also verify omitted optional fields when null
            handler.Requests.Clear();
            var minimalRequest = new VoiceRequest("Minimal Voice", new byte[] { 5, 6 });
            await client.VoicesEndpoint.AddVoiceAsync(minimalRequest);
            var minPost = handler.Requests[0];
            Assert.IsFalse(minPost.MultipartFields.ContainsKey("description"));
            Assert.IsFalse(minPost.MultipartFields.ContainsKey("remove_background_noise"));
            Assert.IsFalse(minPost.MultipartFields.ContainsKey("labels"));
        }

        [Test]
        public async Task EditVoiceAsync_AllowsNullSamplePaths_And_SendsOptionalMetadata()
        {
            var handler = new MockHttpMessageHandler(_ => JsonResponse("""{"status":"ok"}"""));
            using var client = CreateClient(handler);

            var voice = new Voice("voice_edit_1", "Edited Voice");
            var labels = new Dictionary<string, string> { { "gender", "female" } };

            var ok = await client.VoicesEndpoint.EditVoiceAsync(
                voice: voice,
                samplePaths: null,
                labels: labels,
                description: "Updated description",
                removeBackgroundNoise: true,
                moderateMetadata: true);

            Assert.IsTrue(ok);
            var req = handler.Requests[0];
            Assert.AreEqual(HttpMethod.Post, req.Method);
            Assert.AreEqual("/v1/voices/voice_edit_1/edit", req.RequestUri.AbsolutePath);
            Assert.AreEqual("Edited Voice", req.MultipartFields["name"].Single());
            Assert.AreEqual("Updated description", req.MultipartFields["description"].Single());
            Assert.AreEqual("true", req.MultipartFields["remove_background_noise"].Single());
            Assert.AreEqual("true", req.MultipartFields["moderate_metadata"].Single());
            Assert.AreEqual("""{"gender":"female"}""", req.MultipartFields["labels"].Single());
            Assert.IsEmpty(req.MultipartFileNames);

            // Existing 4-arg positional overload with null samplePaths
            handler.Requests.Clear();
            var okPositional = await client.VoicesEndpoint.EditVoiceAsync(voice, null, labels, CancellationToken.None);
            Assert.IsTrue(okPositional);
            Assert.IsFalse(handler.Requests[0].MultipartFields.ContainsKey("description"));
            Assert.IsFalse(handler.Requests[0].MultipartFields.ContainsKey("remove_background_noise"));
            Assert.IsFalse(handler.Requests[0].MultipartFields.ContainsKey("moderate_metadata"));
        }

        [Test]
        public async Task VoicesV2Endpoint_SerializesAllVoiceQueryFiltersAndEnums()
        {
            var handler = new MockHttpMessageHandler(_ =>
                JsonResponse("""{"voices":[],"has_more":false,"total_count":0,"next_page_token":null}"""));
            using var client = CreateClient(handler);

            var query = new VoiceQuery(
                nextPageToken: "tok_123",
                pageSize: 50,
                search: "narrator",
                sort: "created_at_unix",
                sortDirection: SortDirections.Descending,
                voiceType: VoiceTypes.NonCommunity,
                category: CategoryTypes.Professional,
                fineTuningState: FineTuningStateTypes.FineTuned,
                collectionId: "col_42",
                includeTotalCount: false,
                voiceIds: new[] { "v1", "v2" },
                gender: "male",
                age: "young",
                language: new[] { "en", "es" },
                accent: "american",
                useCases: new[] { "conversational", "narrative_story" },
                minNoticePeriodDays: 30,
                includeCustomRates: true,
                includeLiveModerated: false,
                highQuality: true);

            await client.VoicesV2Endpoint.GetVoicesAsync(query);

            var req = handler.Requests[0];
            Assert.AreEqual("/v2/voices", req.RequestUri.AbsolutePath);
            var qs = ParseQueryString(req.RequestUri);

            Assert.AreEqual("tok_123", qs["next_page_token"]);
            Assert.AreEqual("50", qs["page_size"]);
            Assert.AreEqual("narrator", qs["search"]);
            Assert.AreEqual("created_at_unix", qs["sort"]);
            Assert.AreEqual("desc", qs["sort_direction"]);
            Assert.AreEqual("non-community", qs["voice_type"]);
            Assert.AreEqual("professional", qs["category"]);
            Assert.AreEqual("fine_tuned", qs["fine_tuning_state"]);
            Assert.AreEqual("col_42", qs["collection_id"]);
            Assert.AreEqual("false", qs["include_total_count"]);
            Assert.AreEqual("v1,v2", qs["voice_ids"]);
            Assert.AreEqual("male", qs["gender"]);
            Assert.AreEqual("young", qs["age"]);
            Assert.AreEqual("en,es", qs["language"]);
            Assert.AreEqual("american", qs["accent"]);
            Assert.AreEqual("conversational,narrative_story", qs["use_cases"]);
            Assert.AreEqual("30", qs["min_notice_period_days"]);
            Assert.AreEqual("true", qs["include_custom_rates"]);
            Assert.AreEqual("false", qs["include_live_moderated"]);
            Assert.AreEqual("true", qs["high_quality"]);

            // Verify Ascending and Saved enum values too
            handler.Requests.Clear();
            var query2 = new VoiceQuery(sortDirection: SortDirections.Ascending, voiceType: VoiceTypes.Saved);
            await client.VoicesV2Endpoint.GetVoicesAsync(query2);
            var qs2 = ParseQueryString(handler.Requests[0].RequestUri);
            Assert.AreEqual("asc", qs2["sort_direction"]);
            Assert.AreEqual("saved", qs2["voice_type"]);
        }

        [Test]
        public async Task SharedVoicesEndpoint_SerializesAllSharedVoiceQueryFilters()
        {
            var handler = new MockHttpMessageHandler(_ =>
                JsonResponse("""{"voices":[],"has_more":false,"total_count":0,"last_sort_id":null}"""));
            using var client = CreateClient(handler);

            var query = new SharedVoiceQuery
            {
                PageSize = 25,
                Category = "professional",
                Gender = "female",
                Age = "middle_aged",
                Accent = "british",
                Language = "en",
                Locale = "en-GB",
                SearchTerms = "audiobook",
                UseCases = new List<string> { "audiobook", "narration" },
                Descriptives = new List<string> { "warm", "calm" },
                Featured = true,
                MinNoticePeriodDays = 14,
                IncludeCustomRates = false,
                IncludeLiveModerated = true,
                ReaderAppEnabled = true,
                OwnerId = "owner_99",
                Sort = "trending",
                Page = 2
            };

            await client.SharedVoicesEndpoint.GetSharedVoicesAsync(query);

            var req = handler.Requests[0];
            Assert.AreEqual("/v1/shared-voices", req.RequestUri.AbsolutePath);
            var qs = ParseQueryString(req.RequestUri);

            Assert.AreEqual("25", qs["page_size"]);
            Assert.AreEqual("professional", qs["category"]);
            Assert.AreEqual("female", qs["gender"]);
            Assert.AreEqual("middle_aged", qs["age"]);
            Assert.AreEqual("british", qs["accent"]);
            Assert.AreEqual("en", qs["language"]);
            Assert.AreEqual("en-GB", qs["locale"]);
            Assert.AreEqual("audiobook", qs["search"]);
            Assert.AreEqual("audiobook,narration", qs["use_cases"]);
            Assert.AreEqual("warm,calm", qs["descriptives"]);
            Assert.AreEqual("true", qs["featured"]);
            Assert.AreEqual("14", qs["min_notice_period_days"]);
            Assert.AreEqual("false", qs["include_custom_rates"]);
            Assert.AreEqual("true", qs["include_live_moderated"]);
            Assert.AreEqual("true", qs["reader_app_enabled"]);
            Assert.AreEqual("owner_99", qs["owner_id"]);
            Assert.AreEqual("trending", qs["sort"]);
            Assert.AreEqual("2", qs["page"]);
        }

        [Test]
        public async Task VoiceAndSampleDeserialization_MapsAllOpenApiFields()
        {
            const string voiceJson = """
            {
              "voice_id": "voice_full_1",
              "name": "Full Voice",
              "samples": [
                {
                  "sample_id": "sample_1",
                  "file_name": "clip.mp3",
                  "mime_type": "audio/mpeg",
                  "size_bytes": 102400,
                  "hash": "abc123",
                  "duration_secs": 12.5,
                  "remove_background_noise": true,
                  "has_isolated_audio": true,
                  "has_isolated_audio_preview": false,
                  "trim_start": 100,
                  "trim_end": 12000,
                  "speaker_separation": {
                    "voice_id": "voice_full_1",
                    "sample_id": "sample_1",
                    "status": "completed",
                    "selected_speaker_ids": ["spk_1"],
                    "speakers": {
                      "spk_1": {
                        "speaker_id": "spk_1",
                        "duration_secs": 11.2,
                        "utterances": [
                          { "start": 0.5, "end": 5.5 }
                        ]
                      }
                    }
                  }
                }
              ],
              "category": "professional",
              "fine_tuning": {
                "is_allowed_to_fine_tune": true,
                "state": { "eleven_multilingual_v2": "fine_tuned" },
                "verification_failures": [],
                "verification_attempts_count": 1,
                "manual_verification_requested": false,
                "language": "en",
                "progress": { "eleven_multilingual_v2": 1.0 },
                "message": { "eleven_multilingual_v2": "done" },
                "dataset_duration_seconds": 1800.5,
                "slice_ids": ["slice_1"],
                "max_verification_attempts": 5,
                "next_max_verification_attempts_reset_unix_ms": 1735689600000,
                "verification_attempts": [
                  {
                    "text": "The quick brown fox",
                    "date_unix": 1700000000,
                    "accepted": true,
                    "similarity": 0.98,
                    "levenshtein_distance": 1.0,
                    "recording": {
                      "recording_id": "rec_1",
                      "mime_type": "audio/wav",
                      "size_bytes": 50000,
                      "upload_date_unix": 1700000001,
                      "transcription": "The quick brown fox"
                    }
                  }
                ],
                "manual_verification": {
                  "extra_text": "Verified by support",
                  "request_time_unix": 1700000010,
                  "files": [
                    {
                      "file_id": "mf_1",
                      "file_name": "id.pdf",
                      "mime_type": "application/pdf",
                      "size_bytes": 4096,
                      "upload_date_unix": 1700000011
                    }
                  ]
                }
              },
              "labels": { "accent": "american" },
              "description": "Studio narrator",
              "preview_url": "https://example.com/preview.mp3",
              "available_for_tiers": ["creator", "pro"],
              "settings": {
                "stability": 0.5,
                "similarity_boost": 0.8,
                "style": 0.2,
                "use_speaker_boost": true,
                "speed": 1.1,
                "clone_strength": 0.4
              },
              "sharing": {
                "status": "enabled",
                "history_item_sample_id": "hist_1",
                "date_unix": 1700000100,
                "whitelisted_emails": ["a@example.com"],
                "public_owner_id": "pub_1",
                "original_voice_id": "orig_1",
                "financial_rewards_enabled": true,
                "free_users_allowed": false,
                "live_moderation_enabled": true,
                "rate": 1.25,
                "fiat_rate": 0.15,
                "notice_period": 30,
                "disable_at_unix": 1800000000,
                "voice_mixing_allowed": false,
                "featured": true,
                "category": "professional",
                "reader_app_enabled": true,
                "image_url": "https://example.com/avatar.png",
                "ban_reason": null,
                "liked_by_count": 100,
                "cloned_by_count": 25,
                "name": "Shared Full Voice",
                "description": "Shared desc",
                "labels": { "gender": "male" },
                "review_status": "allowed",
                "review_message": "Looks good",
                "enabled_in_library": true,
                "instagram_username": "insta_u",
                "twitter_username": "tw_u",
                "youtube_username": "yt_u",
                "tiktok_username": "tt_u",
                "moderation_check": {
                  "date_checked_unix": 1700000200,
                  "name_value": "Shared Full Voice",
                  "name_check": true,
                  "description_value": "Shared desc",
                  "description_check": true,
                  "sample_ids": ["sample_1"],
                  "sample_checks": [0.99],
                  "captcha_ids": ["cap_1"],
                  "captcha_checks": [1.0]
                },
                "reader_restricted_on": [
                  { "resource_type": "collection", "resource_id": "res_1" }
                ]
              },
              "high_quality_base_model_ids": ["eleven_multilingual_v2"],
              "verified_languages": [
                {
                  "language": "en",
                  "model_id": "eleven_multilingual_v2",
                  "accent": "american",
                  "locale": "en-US",
                  "preview_url": "https://example.com/en.mp3"
                }
              ],
              "collection_ids": ["col_1"],
              "safety_control": "NONE",
              "voice_verification": {
                "requires_verification": true,
                "is_verified": true,
                "verification_failures": [],
                "verification_attempts_count": 1,
                "language": "en",
                "verification_attempts": []
              },
              "permission_on_resource": "admin",
              "is_owner": true,
              "is_legacy": false,
              "is_mixed": true,
              "favorited_at_unix": 1700000300,
              "created_at_unix": 1700000000,
              "is_bookmarked": true,
              "recording_quality": "studio",
              "labelling_status": "review_complete",
              "recording_quality_reason": "Clean audio"
            }
            """;

            var handler = new MockHttpMessageHandler(_ => JsonResponse(voiceJson));
            using var client = CreateClient(handler);

            var voice = await client.VoicesEndpoint.GetVoiceAsync("voice_full_1");

            Assert.AreEqual("voice_full_1", voice.Id);
            Assert.AreEqual("Studio narrator", voice.Description);
            Assert.AreEqual("NONE", voice.SafetyControl);
            Assert.AreEqual("admin", voice.PermissionOnResource);
            Assert.AreEqual(true, voice.IsOwner);
            Assert.IsFalse(voice.IsLegacy);
            Assert.IsTrue(voice.IsMixed);
            Assert.AreEqual(1700000300, voice.FavoritedAtUnix);
            Assert.IsNotNull(voice.FavoritedAt);
            Assert.AreEqual(1700000000, voice.CreatedAtUnix);
            Assert.IsNotNull(voice.CreatedAt);
            Assert.AreEqual(true, voice.IsBookmarked);
            Assert.AreEqual("studio", voice.RecordingQuality);
            Assert.AreEqual("review_complete", voice.LabellingStatus);
            Assert.AreEqual("Clean audio", voice.RecordingQualityReason);
            CollectionAssert.AreEqual(new[] { "col_1" }, voice.CollectionIds);

            // Sample + SpeakerSeparation
            Assert.AreEqual(1, voice.Samples.Count);
            var sample = voice.Samples[0];
            Assert.AreEqual(12.5f, sample.DurationSecs);
            Assert.AreEqual(true, sample.RemoveBackgroundNoise);
            Assert.AreEqual(true, sample.HasIsolatedAudio);
            Assert.AreEqual(false, sample.HasIsolatedAudioPreview);
            Assert.AreEqual(100, sample.TrimStart);
            Assert.AreEqual(12000, sample.TrimEnd);
            Assert.IsNotNull(sample.SpeakerSeparation);
            Assert.AreEqual("completed", sample.SpeakerSeparation.Status);
            Assert.AreEqual(11.2f, sample.SpeakerSeparation.Speakers["spk_1"].DurationSecs);
            Assert.AreEqual(0.5f, sample.SpeakerSeparation.Speakers["spk_1"].Utterances[0].Start);
            Assert.AreEqual(5.5f, sample.SpeakerSeparation.Speakers["spk_1"].Utterances[0].End);

            // FineTuning
            Assert.IsNotNull(voice.FineTuning);
            Assert.IsTrue(voice.FineTuning.IsAllowedToFineTune);
            Assert.AreEqual("fine_tuned", voice.FineTuning.State["eleven_multilingual_v2"]);
            Assert.AreEqual(1.0f, voice.FineTuning.Progress["eleven_multilingual_v2"]);
            Assert.AreEqual("done", voice.FineTuning.Message["eleven_multilingual_v2"]);
            Assert.AreEqual(1800.5f, voice.FineTuning.DatasetDurationSeconds);
            Assert.AreEqual(5, voice.FineTuning.MaxVerificationAttempts);
            Assert.AreEqual(1735689600000L, voice.FineTuning.NextMaxVerificationAttemptsResetUnixMs);
            Assert.AreEqual("rec_1", voice.FineTuning.VerificationAttempts[0].Recording.RecordingId);
            Assert.AreEqual("mf_1", voice.FineTuning.ManualVerification.Files[0].FileId);

            // Sharing
            Assert.IsNotNull(voice.Sharing);
            Assert.AreEqual("enabled", voice.Sharing.Status);
            Assert.AreEqual(1.25f, voice.Sharing.Rate);
            Assert.AreEqual(0.15f, voice.Sharing.FiatRate);
            Assert.AreEqual(1800000000, voice.Sharing.DisableAtUnix);
            Assert.AreEqual(true, voice.Sharing.ReaderAppEnabled);
            Assert.AreEqual("allowed", voice.Sharing.ReviewStatus);
            Assert.AreEqual(true, voice.Sharing.ModerationCheck.NameCheck);
            Assert.AreEqual("res_1", voice.Sharing.ReaderRestrictedOn[0].ResourceId);

            // VerifiedLanguages & VoiceVerification
            Assert.AreEqual("en-US", voice.VerifiedLanguages[0].Locale);
            Assert.IsTrue(voice.VoiceVerification.IsVerified);
            Assert.IsTrue(voice.VoiceVerification.RequiresVerification);

            // Settings
            Assert.AreEqual(0.4f, voice.Settings.CloneStrength);
        }

        [Test]
        public async Task VoiceSettings_DeserializesNullableFields_And_PreservesConstructorDefaults()
        {
            const string allNullJson = """
            {
              "stability": null,
              "similarity_boost": null,
              "style": null,
              "use_speaker_boost": null,
              "speed": null,
              "clone_strength": null
            }
            """;

            var handler = new MockHttpMessageHandler(_ => JsonResponse(allNullJson));
            using var client = CreateClient(handler);

            var settings = await client.VoicesEndpoint.GetDefaultVoiceSettingsAsync();
            Assert.IsNull(settings.Stability);
            Assert.IsNull(settings.SimilarityBoost);
            Assert.IsNull(settings.Style);
            Assert.IsNull(settings.SpeakerBoost);
            Assert.IsNull(settings.Speed);
            Assert.IsNull(settings.CloneStrength);

            var defaults = new VoiceSettings();
            Assert.AreEqual(0.75f, defaults.Stability);
            Assert.AreEqual(0.75f, defaults.SimilarityBoost);
            Assert.AreEqual(0.45f, defaults.Style);
            Assert.AreEqual(true, defaults.SpeakerBoost);
            Assert.AreEqual(1.0f, defaults.Speed);
            Assert.IsNull(defaults.CloneStrength);
        }

        [Test]
        public async Task SharedVoiceList_DeserializesTotalCount_NullableRate_And_NewFields()
        {
            const string sharedListJson = """
            {
              "voices": [
                {
                  "public_owner_id": "owner_1",
                  "voice_id": "shared_1",
                  "date_unix": 1700000000,
                  "name": "Shared One",
                  "accent": "american",
                  "gender": "female",
                  "age": "young",
                  "descriptive": "warm",
                  "use_case": "narration",
                  "category": "professional",
                  "language": "en",
                  "locale": "en-US",
                  "description": "A shared voice",
                  "preview_url": "https://example.com/s1.mp3",
                  "usage_character_count_1y": 1000,
                  "usage_character_count_7d": 100,
                  "play_api_usage_character_count_1y": 500,
                  "cloned_by_count": 10,
                  "rate": null,
                  "fiat_rate": null,
                  "free_users_allowed": true,
                  "live_moderation_enabled": false,
                  "featured": true,
                  "verified_languages": [
                    {
                      "language": "en",
                      "model_id": "eleven_multilingual_v2",
                      "accent": "american",
                      "locale": "en-US",
                      "preview_url": "https://example.com/en-us.mp3"
                    }
                  ],
                  "notice_period": 30,
                  "is_added_by_user": true,
                  "is_bookmarked": false
                },
                {
                  "public_owner_id": "owner_2",
                  "voice_id": "shared_2",
                  "date_unix": 1700000001,
                  "name": "Shared Two",
                  "accent": "british",
                  "gender": "male",
                  "age": "middle_aged",
                  "descriptive": "deep",
                  "use_case": "audiobook",
                  "category": "high_quality",
                  "language": "en",
                  "locale": "en-GB",
                  "usage_character_count_1y": 2000,
                  "usage_character_count_7d": 200,
                  "play_api_usage_character_count_1y": 800,
                  "cloned_by_count": 20,
                  "rate": 1.5,
                  "fiat_rate": 0.25,
                  "free_users_allowed": false,
                  "live_moderation_enabled": true,
                  "featured": false,
                  "is_added_by_user": null,
                  "is_bookmarked": null
                }
              ],
              "has_more": true,
              "total_count": 42,
              "last_sort_id": "sort_42"
            }
            """;

            var handler = new MockHttpMessageHandler(_ => JsonResponse(sharedListJson));
            using var client = CreateClient(handler);

            var list = await client.SharedVoicesEndpoint.GetSharedVoicesAsync();
            Assert.IsTrue(list.HasMore);
            Assert.AreEqual(42, list.TotalCount);
            Assert.AreEqual("sort_42", list.LastId);
            Assert.AreEqual(2, list.Voices.Count);

            var first = list.Voices[0];
            Assert.IsNull(first.Rate);
            Assert.IsNull(first.FiatRate);
            Assert.AreEqual("en-US", first.Locale);
            Assert.AreEqual(true, first.IsAddedByUser);
            Assert.AreEqual(false, first.IsBookmarked);
            Assert.AreEqual(1, first.VerifiedLanguages.Count);
            Assert.AreEqual("en-US", first.VerifiedLanguages[0].Locale);

            var second = list.Voices[1];
            Assert.AreEqual(1.5f, second.Rate);
            Assert.AreEqual(0.25f, second.FiatRate);
            Assert.AreEqual("en-GB", second.Locale);
            Assert.IsNull(second.IsAddedByUser);
            Assert.IsNull(second.IsBookmarked);
        }
    }
}
