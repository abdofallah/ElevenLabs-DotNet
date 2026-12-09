// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.History;
using ElevenLabs.Models;
using ElevenLabs.SoundGeneration;
using ElevenLabs.User;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Tests
{
    [TestFixture]
    internal class TestFixture_09_ApiSyncUnitTests
    {
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private sealed class MockHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, string, HttpResponseMessage> handler;

            public MockHttpMessageHandler(Func<HttpRequestMessage, string, HttpResponseMessage> handler)
            {
                this.handler = handler;
            }

            public HttpRequestMessage LastRequest { get; private set; }

            public string LastRequestBody { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                LastRequest = request;
                LastRequestBody = request.Content != null
                    ? await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false)
                    : null;
                return handler(request, LastRequestBody);
            }
        }

        private static ElevenLabsClient CreateClient(MockHttpMessageHandler handler)
        {
            var httpClient = new HttpClient(handler);
            var auth = new ElevenLabsAuthentication("test-api-key");
            return new ElevenLabsClient(auth, httpClient: httpClient);
        }

        [Test]
        public void Test_01_SoundGenerationRequest_DurationLimitAndOptionalFields()
        {
            var request30 = new SoundGenerationRequest("Ocean waves", duration: 30f, promptInfluence: 0.7f, loop: true, modelId: "eleven_text_to_sound_v2");
            Assert.That(request30.Duration, Is.EqualTo(30f));
            Assert.That(request30.PromptInfluence, Is.EqualTo(0.7f));
            Assert.That(request30.Loop, Is.True);
            Assert.That(request30.ModelId, Is.EqualTo("eleven_text_to_sound_v2"));

            var json = JsonSerializer.Serialize(request30, SerializerOptions);
            using var doc = JsonDocument.Parse(json);
            Assert.That(doc.RootElement.GetProperty("text").GetString(), Is.EqualTo("Ocean waves"));
            Assert.That(doc.RootElement.GetProperty("duration_seconds").GetSingle(), Is.EqualTo(30f));
            Assert.That(doc.RootElement.GetProperty("prompt_influence").GetSingle(), Is.EqualTo(0.7f));
            Assert.That(doc.RootElement.GetProperty("loop").GetBoolean(), Is.True);
            Assert.That(doc.RootElement.GetProperty("model_id").GetString(), Is.EqualTo("eleven_text_to_sound_v2"));

            var minimalRequest = new SoundGenerationRequest("Rain");
            var minimalJson = JsonSerializer.Serialize(minimalRequest, SerializerOptions);
            using var minimalDoc = JsonDocument.Parse(minimalJson);
            Assert.That(minimalDoc.RootElement.TryGetProperty("loop", out _), Is.False);
            Assert.That(minimalDoc.RootElement.TryGetProperty("model_id", out _), Is.False);

            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundGenerationRequest("Too long", duration: 30.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundGenerationRequest("Too short", duration: 0.4f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundGenerationRequest("Bad influence", promptInfluence: 1.1f));
        }

        [Test]
        public async Task Test_02_SoundGenerationEndpoint_QueryParametersAndBody()
        {
            var expectedAudio = new byte[] { 0x49, 0x44, 0x33, 0x01, 0x02 };
            var handler = new MockHttpMessageHandler((_, _) =>
            {
                var response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(expectedAudio)
                };
                response.Content.Headers.ContentType = new MediaTypeHeaderValue("audio/mpeg");
                return response;
            });

            using var client = CreateClient(handler);
            var request = new SoundGenerationRequest("Thunderclap", duration: 28.5f, promptInfluence: 0.4f, loop: true, modelId: "eleven_text_to_sound_v3");
            var clip = await client.SoundGenerationEndpoint.GenerateSoundAsync(
                request,
                outputFormat: OutputFormat.PCM_44100,
                enableLogging: false);

            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.ClipData.ToArray(), Is.EqualTo(expectedAudio));
            Assert.That(handler.LastRequest.Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(handler.LastRequest.RequestUri.AbsolutePath, Is.EqualTo("/v1/sound-generation"));
            Assert.That(handler.LastRequest.RequestUri.Query, Is.EqualTo("?output_format=pcm_44100&enable_logging=false"));

            using var bodyDoc = JsonDocument.Parse(handler.LastRequestBody);
            Assert.That(bodyDoc.RootElement.GetProperty("duration_seconds").GetDouble(), Is.EqualTo(28.5).Within(0.001));
            Assert.That(bodyDoc.RootElement.GetProperty("loop").GetBoolean(), Is.True);
            Assert.That(bodyDoc.RootElement.GetProperty("model_id").GetString(), Is.EqualTo("eleven_text_to_sound_v3"));

            // Verify backward-compatible positional CancellationToken call
            var defaultClip = await client.SoundGenerationEndpoint.GenerateSoundAsync(new SoundGenerationRequest("Wind"), CancellationToken.None);
            Assert.That(defaultClip, Is.Not.Null);
            Assert.That(handler.LastRequest.RequestUri.Query, Is.Empty);
        }

        [Test]
        public async Task Test_03_HistoryEndpoint_FiltersEncodingAndFullDeserialization()
        {
            const string responseJson = """
            {
              "history": [
                {
                  "history_item_id": "hist_123",
                  "request_id": "req_456",
                  "voice_id": "voice_789",
                  "model_id": "eleven_multilingual_v2",
                  "voice_name": "Rachel",
                  "voice_category": "premade",
                  "text": "Hello & welcome!",
                  "date_unix": 1700000000,
                  "character_count_change_from": 100,
                  "character_count_change_to": 116,
                  "content_type": "audio/mpeg",
                  "state": "created",
                  "settings": {
                    "stability": 0.5,
                    "similarity_boost": 0.75,
                    "use_speaker_boost": true
                  },
                  "share_link_id": "share_abc",
                  "source": "TTS",
                  "alignments": {
                    "alignment": {
                      "characters": ["H", "i"],
                      "character_start_times_seconds": [0.0, 0.1],
                      "character_end_times_seconds": [0.1, 0.25]
                    },
                    "normalized_alignment": {
                      "characters": ["H", "i"],
                      "character_start_times_seconds": [0.0, 0.11],
                      "character_end_times_seconds": [0.11, 0.26]
                    }
                  },
                  "dialogue": [
                    {
                      "text": "Line one",
                      "voice_id": "voice_789",
                      "voice_name": "Rachel"
                    }
                  ],
                  "output_format": "mp3_44100_128"
                }
              ],
              "last_history_item_id": "hist_123",
              "has_more": true,
              "scanned_until": 1699990000
            }
            """;

            var handler = new MockHttpMessageHandler((_, _) =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
                });

            using var client = CreateClient(handler);
            var history = await client.HistoryEndpoint.GetHistoryAsync(
                pageSize: 25,
                startAfterId: "start_1",
                voiceId: "voice_789",
                modelId: "eleven_multilingual_v2",
                dateBeforeUnix: 1700005000,
                dateAfterUnix: 1699990000,
                sortDirection: "asc",
                search: "hello & world?a=1",
                sources: new[] { "TTS", "STS", "Flows" });

            Assert.That(handler.LastRequest.Method, Is.EqualTo(HttpMethod.Get));
            Assert.That(handler.LastRequest.RequestUri.AbsolutePath, Is.EqualTo("/v1/history"));
            Assert.That(
                handler.LastRequest.RequestUri.Query,
                Is.EqualTo("?page_size=25&start_after_history_item_id=start_1&voice_id=voice_789&model_id=eleven_multilingual_v2&date_before_unix=1700005000&date_after_unix=1699990000&sort_direction=asc&search=hello%20%26%20world%3Fa%3D1&sources=TTS&sources=STS&sources=Flows"));

            Assert.That(history, Is.Not.Null);
            Assert.That(history.LastHistoryItemId, Is.EqualTo("hist_123"));
            Assert.That(history.HasMore, Is.True);
            Assert.That(history.ScannedUntil, Is.EqualTo(1699990000));
            Assert.That(history.HistoryItems, Has.Count.EqualTo(1));

            var item = history.HistoryItems[0];
            Assert.That(item.Id, Is.EqualTo("hist_123"));
            Assert.That(item.RequestId, Is.EqualTo("req_456"));
            Assert.That(item.VoiceId, Is.EqualTo("voice_789"));
            Assert.That(item.ModelId, Is.EqualTo("eleven_multilingual_v2"));
            Assert.That(item.VoiceName, Is.EqualTo("Rachel"));
            Assert.That(item.VoiceCategory, Is.EqualTo("premade"));
            Assert.That(item.Text, Is.EqualTo("Hello & welcome!"));
            Assert.That(item.DateUnix, Is.EqualTo(1700000000));
            Assert.That(item.CharacterCountChangeFrom, Is.EqualTo(100));
            Assert.That(item.CharacterCountChangeTo, Is.EqualTo(116));
            Assert.That(item.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(item.State, Is.EqualTo("created"));
            Assert.That(item.Settings["stability"].GetDouble(), Is.EqualTo(0.5));
            Assert.That(item.Settings["use_speaker_boost"].GetBoolean(), Is.True);
            Assert.That(item.ShareLinkId, Is.EqualTo("share_abc"));
            Assert.That(item.Source, Is.EqualTo("TTS"));
            Assert.That(item.Alignments.Alignment.Characters, Is.EqualTo(new[] { "H", "i" }));
            Assert.That(item.Alignments.NormalizedAlignment.CharacterEndTimesSeconds, Is.EqualTo(new[] { 0.11, 0.26 }));
            Assert.That(item.Dialogue, Has.Count.EqualTo(1));
            Assert.That(item.Dialogue[0].Text, Is.EqualTo("Line one"));
            Assert.That(item.Dialogue[0].VoiceId, Is.EqualTo("voice_789"));
            Assert.That(item.Dialogue[0].VoiceName, Is.EqualTo("Rachel"));
            Assert.That(item.OutputFormat, Is.EqualTo("mp3_44100_128"));

            // Reject combining source and sources
            Assert.ThrowsAsync<ArgumentException>(() => client.HistoryEndpoint.GetHistoryAsync(source: "TTS", sources: new[] { "STS" }));
        }

        [Test]
        public async Task Test_04_HistoryEndpoint_NullScannedUntilAndBatchDownload()
        {
            var singleAudioBytes = new byte[] { 0xFF, 0xFB, 0x90, 0x64 };
            var zipBytes = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x14, 0x00 };
            var callCount = 0;

            var handler = new MockHttpMessageHandler((req, _) =>
            {
                callCount++;
                if (req.RequestUri.AbsolutePath == "/v1/history")
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("""{"history":[],"last_history_item_id":null,"has_more":false,"scanned_until":null}""", Encoding.UTF8, "application/json")
                    };
                }

                if (callCount == 2)
                {
                    var audioResponse = new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new ByteArrayContent(singleAudioBytes)
                    };
                    audioResponse.Content.Headers.ContentType = new MediaTypeHeaderValue("audio/mpeg");
                    return audioResponse;
                }

                var zipResponse = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(zipBytes)
                };
                zipResponse.Content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
                return zipResponse;
            });

            using var client = CreateClient(handler);

            var emptyHistory = await client.HistoryEndpoint.GetHistoryAsync();
            Assert.That(emptyHistory.LastHistoryItemId, Is.Null);
            Assert.That(emptyHistory.HasMore, Is.False);
            Assert.That(emptyHistory.ScannedUntil, Is.Null);

            // Single item batch download -> raw audio bytes
            var audioResult = await client.HistoryEndpoint.DownloadHistoryItemsBatchAsync(new[] { "item_1" });
            Assert.That(audioResult, Is.EqualTo(singleAudioBytes));
            Assert.That(handler.LastRequest.Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(handler.LastRequest.RequestUri.AbsolutePath, Is.EqualTo("/v1/history/download"));
            using (var singleDoc = JsonDocument.Parse(handler.LastRequestBody))
            {
                Assert.That(singleDoc.RootElement.GetProperty("history_item_ids").GetArrayLength(), Is.EqualTo(1));
                Assert.That(singleDoc.RootElement.GetProperty("history_item_ids")[0].GetString(), Is.EqualTo("item_1"));
                Assert.That(singleDoc.RootElement.TryGetProperty("output_format", out _), Is.False);
            }

            // Multi-item batch download with output_format -> raw ZIP bytes
            var zipResult = await client.HistoryEndpoint.DownloadHistoryItemsBatchAsync(new[] { "item_1", "item_2" }, outputFormat: "wav");
            Assert.That(zipResult, Is.EqualTo(zipBytes));
            using (var multiDoc = JsonDocument.Parse(handler.LastRequestBody))
            {
                Assert.That(multiDoc.RootElement.GetProperty("history_item_ids").GetArrayLength(), Is.EqualTo(2));
                Assert.That(multiDoc.RootElement.GetProperty("output_format").GetString(), Is.EqualTo("wav"));
            }

            Assert.ThrowsAsync<ArgumentException>(() => client.HistoryEndpoint.DownloadHistoryItemsBatchAsync(Array.Empty<string>()));
            Assert.ThrowsAsync<ArgumentException>(() => client.HistoryEndpoint.DownloadHistoryItemsBatchAsync(null));
        }

        [Test]
        public async Task Test_05_UserEndpoint_IncludePictureAndFullDeserialization()
        {
            const string userJson = """
            {
              "user_id": "usr_1",
              "workspace_id": "ws_1",
              "subscription": {
                "tier": "creator",
                "character_count": 1234,
                "character_limit": 100000,
                "max_character_limit_extension": 50000,
                "max_credit_limit_extension": 25000,
                "can_extend_character_limit": true,
                "allowed_to_extend_character_limit": true,
                "next_character_count_reset_unix": 1738368000,
                "voice_slots_used": 4,
                "professional_voice_slots_used": 1,
                "professional_voice_slots_used_in_workspace": 2,
                "voice_limit": 30,
                "max_voice_add_edits": 95,
                "voice_add_edit_counter": 5,
                "professional_voice_limit": 3,
                "can_extend_voice_limit": false,
                "can_use_instant_voice_cloning": true,
                "can_use_professional_voice_cloning": true,
                "currency": "usd",
                "current_overage": {
                  "amount": "0.00",
                  "currency": "usd"
                },
                "status": "active",
                "billing_period": "monthly_period",
                "character_refresh_period": "monthly_period"
              },
              "is_new_user": false,
              "can_use_delayed_payment_methods": true,
              "is_onboarding_completed": true,
              "is_onboarding_checklist_completed": true,
              "show_compliance_terms": false,
              "first_name": "Ada",
              "email": "ada@example.com",
              "picture": "https://example.com/ada.png",
              "is_api_key_hashed": true,
              "xi_api_key_preview": "sk_...1234",
              "referral_link_code": "ref_ada",
              "partnerstack_partner_default_link": "https://partner.example.com/ada",
              "created_at": 1700000000,
              "seat_type": "workspace_admin"
            }
            """;

            var handler = new MockHttpMessageHandler((_, _) =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(userJson, Encoding.UTF8, "application/json")
                });

            using var client = CreateClient(handler);

            var user = await client.UserEndpoint.GetUserInfoAsync(includePicture: true);
            Assert.That(handler.LastRequest.RequestUri.AbsolutePath, Is.EqualTo("/v1/user"));
            Assert.That(handler.LastRequest.RequestUri.Query, Is.EqualTo("?include_picture=true"));

            Assert.That(user.UserId, Is.EqualTo("usr_1"));
            Assert.That(user.WorkspaceId, Is.EqualTo("ws_1"));
            Assert.That(user.IsNewUser, Is.False);
            Assert.That(user.CanUseDelayedPaymentMethods, Is.True);
            Assert.That(user.IsOnboardingCompleted, Is.True);
            Assert.That(user.IsOnboardingChecklistCompleted, Is.True);
            Assert.That(user.ShowComplianceTerms, Is.False);
            Assert.That(user.FirstName, Is.EqualTo("Ada"));
            Assert.That(user.Email, Is.EqualTo("ada@example.com"));
            Assert.That(user.Picture, Is.EqualTo("https://example.com/ada.png"));
            Assert.That(user.IsApiKeyHashed, Is.True);
            Assert.That(user.XiApiKeyPreview, Is.EqualTo("sk_...1234"));
            Assert.That(user.ReferralLinkCode, Is.EqualTo("ref_ada"));
            Assert.That(user.PartnerstackPartnerDefaultLink, Is.EqualTo("https://partner.example.com/ada"));
            Assert.That(user.CreatedAtUnix, Is.EqualTo(1700000000));
            Assert.That(user.CreatedAt, Is.EqualTo(DateTimeOffset.FromUnixTimeSeconds(1700000000).DateTime));
            Assert.That(user.SeatType, Is.EqualTo("workspace_admin"));
            Assert.That(user.SubscriptionInfo.MaxCreditLimitExtension.Value.GetInt32(), Is.EqualTo(25000));
            Assert.That(user.SubscriptionInfo.CurrentOverage.Amount, Is.EqualTo("0.00"));
            Assert.That(user.SubscriptionInfo.CurrentOverage.Currency, Is.EqualTo("usd"));

            // Default call omits include_picture
            await client.UserEndpoint.GetUserInfoAsync();
            Assert.That(handler.LastRequest.RequestUri.Query, Is.Empty);
        }

        [Test]
        public async Task Test_06_SubscriptionInfo_NullsUnionsAndInvoiceFields()
        {
            const string subscriptionWithInvoiceJson = """
            {
              "tier": "pro",
              "character_count": 5000,
              "character_limit": 500000,
              "max_character_limit_extension": null,
              "max_credit_limit_extension": "unlimited",
              "can_extend_character_limit": true,
              "allowed_to_extend_character_limit": true,
              "next_character_count_reset_unix": null,
              "voice_slots_used": 10,
              "professional_voice_slots_used": 2,
              "professional_voice_slots_used_in_workspace": 3,
              "voice_limit": 160,
              "max_voice_add_edits": null,
              "voice_add_edit_counter": 12,
              "professional_voice_limit": 5,
              "can_extend_voice_limit": true,
              "can_use_instant_voice_cloning": true,
              "can_use_professional_voice_cloning": true,
              "currency": "usd",
              "current_overage": {
                "amount": "12.50",
                "currency": "usd"
              },
              "status": "active",
              "billing_period": "annual_period",
              "character_refresh_period": "monthly_period",
              "next_invoice": {
                "amount_due_cents": 9900,
                "subtotal_cents": 11000,
                "tax_cents": 900,
                "discount_percent_off": 20.0,
                "discount_amount_off": 2000.0,
                "discounts": [
                  {
                    "discount_percent_off": 20.0,
                    "discount_amount_off": null
                  }
                ],
                "next_payment_attempt_unix": 1738368000,
                "payment_intent_status": "succeeded",
                "payment_intent_statusses": ["processing", "succeeded"]
              },
              "open_invoices": [
                {
                  "amount_due_cents": 500,
                  "subtotal_cents": 500,
                  "tax_cents": 0,
                  "discount_percent_off": null,
                  "discount_amount_off": null,
                  "discounts": [],
                  "next_payment_attempt_unix": 1738368100,
                  "payment_intent_status": "requires_payment_method",
                  "payment_intent_statusses": ["requires_payment_method"]
                }
              ],
              "has_open_invoices": true,
              "cancels_immediately": false,
              "pending_change": {
                "kind": "change",
                "next_tier": "creator",
                "next_billing_period": "monthly_period",
                "timestamp_seconds": 1738368000
              },
              "has_used_starter_coupon_on_account": true,
              "has_used_creator_coupon_on_account": false,
              "is_eligible_for_starter_promo": false
            }
            """;

            const string subscriptionNullsJson = """
            {
              "tier": "free",
              "character_count": 0,
              "character_limit": 10000,
              "max_character_limit_extension": null,
              "max_credit_limit_extension": 0,
              "can_extend_character_limit": false,
              "allowed_to_extend_character_limit": false,
              "next_character_count_reset_unix": null,
              "voice_slots_used": 0,
              "professional_voice_slots_used": 0,
              "professional_voice_slots_used_in_workspace": 0,
              "voice_limit": 3,
              "max_voice_add_edits": null,
              "voice_add_edit_counter": 0,
              "professional_voice_limit": 0,
              "can_extend_voice_limit": false,
              "can_use_instant_voice_cloning": false,
              "can_use_professional_voice_cloning": false,
              "currency": null,
              "current_overage": {
                "amount": "0",
                "currency": "usd"
              },
              "status": "free",
              "billing_period": null,
              "character_refresh_period": null,
              "next_invoice": null,
              "open_invoices": [],
              "has_open_invoices": false,
              "cancels_immediately": true,
              "pending_change": null,
              "has_used_starter_coupon_on_account": false,
              "has_used_creator_coupon_on_account": false,
              "is_eligible_for_starter_promo": true
            }
            """;

            var responses = new Queue<string>(new[] { subscriptionWithInvoiceJson, subscriptionNullsJson });
            var handler = new MockHttpMessageHandler((_, _) =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(responses.Dequeue(), Encoding.UTF8, "application/json")
                });

            using var client = CreateClient(handler);

            var sub = await client.UserEndpoint.GetSubscriptionInfoAsync();
            Assert.That(sub.NextCharacterCountResetUnix, Is.Null);
            Assert.That(sub.NextCharacterCountReset, Is.Null);
            Assert.That(sub.MaxCreditLimitExtension.Value.GetString(), Is.EqualTo("unlimited"));
            Assert.That(sub.VoiceSlotsUsed, Is.EqualTo(10));
            Assert.That(sub.ProfessionalVoiceSlotsUsed, Is.EqualTo(2));
            Assert.That(sub.ProfessionalVoiceSlotsUsedInWorkspace, Is.EqualTo(3));
            Assert.That(sub.VoiceAddEditCounter, Is.EqualTo(12));
            Assert.That(sub.ProfessionalVoiceLimit, Is.EqualTo(5));
            Assert.That(sub.CanUseProfessionalVoiceCloning, Is.True);
            Assert.That(sub.Currency, Is.EqualTo("usd"));
            Assert.That(sub.BillingPeriod, Is.EqualTo("annual_period"));
            Assert.That(sub.CharacterRefreshPeriod, Is.EqualTo("monthly_period"));
            Assert.That(sub.HasOpenInvoices, Is.True);
            Assert.That(sub.OpenInvoices, Has.Count.EqualTo(1));
            Assert.That(sub.CancelsImmediately, Is.False);
            Assert.That(sub.PendingChange.Value.GetProperty("kind").GetString(), Is.EqualTo("change"));
            Assert.That(sub.PendingChange.Value.GetProperty("next_tier").GetString(), Is.EqualTo("creator"));
            Assert.That(sub.HasUsedStarterCouponOnAccount, Is.True);
            Assert.That(sub.HasUsedCreatorCouponOnAccount, Is.False);
            Assert.That(sub.IsEligibleForStarterPromo, Is.False);

            Assert.That(sub.NextInvoice, Is.Not.Null);
            Assert.That(sub.NextInvoice.AmountDueCents, Is.EqualTo(9900));
            Assert.That(sub.NextInvoice.SubtotalCents, Is.EqualTo(11000));
            Assert.That(sub.NextInvoice.TaxCents, Is.EqualTo(900));
            Assert.That(sub.NextInvoice.DiscountPercentOff, Is.EqualTo(20.0));
            Assert.That(sub.NextInvoice.DiscountAmountOff, Is.EqualTo(2000.0));
            Assert.That(sub.NextInvoice.Discounts, Has.Count.EqualTo(1));
            Assert.That(sub.NextInvoice.Discounts[0].DiscountPercentOff, Is.EqualTo(20.0));
            Assert.That(sub.NextInvoice.NextPaymentAttemptUnix, Is.EqualTo(1738368000));
            Assert.That(sub.NextInvoice.PaymentIntentStatus, Is.EqualTo("succeeded"));
            Assert.That(sub.NextInvoice.PaymentIntentStatuses, Is.EqualTo(new[] { "processing", "succeeded" }));

            var freeSub = await client.UserEndpoint.GetSubscriptionInfoAsync();
            Assert.That(freeSub.NextInvoice, Is.Null);
            Assert.That(freeSub.PendingChange, Is.Null);
            Assert.That(freeSub.MaxCreditLimitExtension.Value.GetInt32(), Is.EqualTo(0));
            Assert.That(freeSub.CancelsImmediately, Is.True);
            Assert.That(freeSub.IsEligibleForStarterPromo, Is.True);
        }

        [Test]
        public async Task Test_07_ModelsEndpoint_FullModelResponseDeserialization()
        {
            const string modelsJson = """
            [
              {
                "model_id": "eleven_multilingual_v2",
                "name": "Eleven Multilingual v2",
                "can_be_finetuned": true,
                "can_do_text_to_speech": true,
                "can_do_voice_conversion": false,
                "can_use_style": true,
                "can_use_speaker_boost": true,
                "serves_pro_voices": false,
                "token_cost_factor": 1.0,
                "description": "Most life-like model",
                "requires_alpha_access": false,
                "max_characters_request_free_user": 2500,
                "max_characters_request_subscribed_user": 5000,
                "maximum_text_length_per_request": 10000,
                "languages": [
                  { "language_id": "en", "name": "English" }
                ],
                "model_rates": {
                  "character_cost_multiplier": 1.0,
                  "cost_discount_multiplier": 0.5
                },
                "concurrency_group": "standard"
              }
            ]
            """;

            var handler = new MockHttpMessageHandler((_, _) =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(modelsJson, Encoding.UTF8, "application/json")
                });

            using var client = CreateClient(handler);
            var models = await client.ModelsEndpoint.GetModelsAsync();

            Assert.That(models, Has.Count.EqualTo(1));
            var model = models[0];
            Assert.That(model.Id, Is.EqualTo("eleven_multilingual_v2"));
            Assert.That(model.Name, Is.EqualTo("Eleven Multilingual v2"));
            Assert.That(model.Description, Is.EqualTo("Most life-like model"));
            Assert.That(model.CanBeFineTuned, Is.True);
            Assert.That(model.CanDoTextToSpeech, Is.True);
            Assert.That(model.CanDoVoiceConversion, Is.False);
            Assert.That(model.CanUseStyle, Is.True);
            Assert.That(model.CanUseSpeakerBoost, Is.True);
            Assert.That(model.ServesProVoices, Is.False);
            Assert.That(model.TokenCostFactor, Is.EqualTo(1.0));
            Assert.That(model.RequiresAlphaAccess, Is.False);
            Assert.That(model.MaxCharactersRequestFreeUser, Is.EqualTo(2500));
            Assert.That(model.MaxCharactersRequestSubscribedUser, Is.EqualTo(5000));
            Assert.That(model.MaximumTextLengthPerRequest, Is.EqualTo(10000));
            Assert.That(model.Languages, Has.Count.EqualTo(1));
            Assert.That(model.Languages[0].Id, Is.EqualTo("en"));
            Assert.That(model.ModelRates, Is.Not.Null);
            Assert.That(model.ModelRates.CharacterCostMultiplier, Is.EqualTo(1.0));
            Assert.That(model.ModelRates.CostDiscountMultiplier, Is.EqualTo(0.5));
            Assert.That(model.ConcurrencyGroup, Is.EqualTo("standard"));
        }
    }
}
