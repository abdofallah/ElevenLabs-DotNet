// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Text.Json.Serialization;

namespace ElevenLabs.User
{
    public sealed class UserInfo
    {
        [JsonInclude]
        [JsonPropertyName("user_id")]
        public string UserId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("workspace_id")]
        public string WorkspaceId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("subscription")]
        public SubscriptionInfo SubscriptionInfo { get; private set; }

        [JsonInclude]
        [JsonPropertyName("is_new_user")]
        public bool IsNewUser { get; private set; }

        [JsonInclude]
        [JsonPropertyName("can_use_delayed_payment_methods")]
        public bool CanUseDelayedPaymentMethods { get; private set; }

        [JsonInclude]
        [JsonPropertyName("is_onboarding_completed")]
        public bool IsOnboardingCompleted { get; private set; }

        [JsonInclude]
        [JsonPropertyName("is_onboarding_checklist_completed")]
        public bool IsOnboardingChecklistCompleted { get; private set; }

        [JsonInclude]
        [JsonPropertyName("show_compliance_terms")]
        public bool ShowComplianceTerms { get; private set; }

        [JsonInclude]
        [JsonPropertyName("first_name")]
        public string FirstName { get; private set; }

        [JsonInclude]
        [JsonPropertyName("email")]
        public string Email { get; private set; }

        [JsonInclude]
        [JsonPropertyName("picture")]
        public string Picture { get; private set; }

        [JsonInclude]
        [JsonPropertyName("is_api_key_hashed")]
        public bool IsApiKeyHashed { get; private set; }

        [JsonInclude]
        [JsonPropertyName("xi_api_key_preview")]
        public string XiApiKeyPreview { get; private set; }

        [JsonInclude]
        [JsonPropertyName("referral_link_code")]
        public string ReferralLinkCode { get; private set; }

        [JsonInclude]
        [JsonPropertyName("partnerstack_partner_default_link")]
        public string PartnerstackPartnerDefaultLink { get; private set; }

        [JsonInclude]
        [JsonPropertyName("created_at")]
        public int CreatedAtUnix { get; private set; }

        [JsonIgnore]
        public DateTime CreatedAt => DateTimeOffset.FromUnixTimeSeconds(CreatedAtUnix).DateTime;

        [JsonInclude]
        [JsonPropertyName("seat_type")]
        public string SeatType { get; private set; }
    }
}
