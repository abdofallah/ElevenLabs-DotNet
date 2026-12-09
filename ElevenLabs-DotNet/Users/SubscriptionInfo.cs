// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ElevenLabs.User
{
    public sealed class SubscriptionInfo
    {
        [JsonInclude]
        [JsonPropertyName("tier")]
        public string Tier { get; private set; }

        [JsonInclude]
        [JsonPropertyName("character_count")]
        public int CharacterCount { get; private set; }

        [JsonInclude]
        [JsonPropertyName("character_limit")]
        public int CharacterLimit { get; private set; }

        [JsonInclude]
        [JsonPropertyName("max_character_limit_extension")]
        public int? MaxCharacterLimitExtension { get; private set; }

        [JsonInclude]
        [JsonPropertyName("max_credit_limit_extension")]
        public JsonElement? MaxCreditLimitExtension { get; private set; }

        [JsonInclude]
        [JsonPropertyName("can_extend_character_limit")]
        public bool CanExtendCharacterLimit { get; private set; }

        [JsonInclude]
        [JsonPropertyName("allowed_to_extend_character_limit")]
        public bool AllowedToExtendCharacterLimit { get; private set; }

        [JsonInclude]
        [JsonPropertyName("next_character_count_reset_unix")]
        public int? NextCharacterCountResetUnix { get; private set; }

        [JsonIgnore]
        public DateTime? NextCharacterCountReset => NextCharacterCountResetUnix.HasValue
            ? DateTimeOffset.FromUnixTimeSeconds(NextCharacterCountResetUnix.Value).DateTime
            : null;

        [JsonInclude]
        [JsonPropertyName("voice_slots_used")]
        public int VoiceSlotsUsed { get; private set; }

        [JsonInclude]
        [JsonPropertyName("professional_voice_slots_used")]
        public int ProfessionalVoiceSlotsUsed { get; private set; }

        [JsonInclude]
        [JsonPropertyName("professional_voice_slots_used_in_workspace")]
        public int ProfessionalVoiceSlotsUsedInWorkspace { get; private set; }

        [JsonInclude]
        [JsonPropertyName("voice_limit")]
        public int VoiceLimit { get; private set; }

        [JsonInclude]
        [JsonPropertyName("max_voice_add_edits")]
        public int? MaxVoiceAddEdits { get; private set; }

        [JsonInclude]
        [JsonPropertyName("voice_add_edit_counter")]
        public int VoiceAddEditCounter { get; private set; }

        [JsonInclude]
        [JsonPropertyName("professional_voice_limit")]
        public int ProfessionalVoiceLimit { get; private set; }

        [JsonInclude]
        [JsonPropertyName("can_extend_voice_limit")]
        public bool CanExtendVoiceLimit { get; private set; }

        [JsonInclude]
        [JsonPropertyName("can_use_instant_voice_cloning")]
        public bool CanUseInstantVoiceCloning { get; private set; }

        [JsonInclude]
        [JsonPropertyName("can_use_professional_voice_cloning")]
        public bool CanUseProfessionalVoiceCloning { get; private set; }

        [JsonInclude]
        [JsonPropertyName("currency")]
        public string Currency { get; private set; }

        [JsonInclude]
        [JsonPropertyName("current_overage")]
        public Price CurrentOverage { get; private set; }

        [JsonInclude]
        [JsonPropertyName("status")]
        public string Status { get; private set; }

        [JsonInclude]
        [JsonPropertyName("billing_period")]
        public string BillingPeriod { get; private set; }

        [JsonInclude]
        [JsonPropertyName("character_refresh_period")]
        public string CharacterRefreshPeriod { get; private set; }

        [JsonInclude]
        [JsonPropertyName("next_invoice")]
        public NextInvoice NextInvoice { get; private set; }

        [JsonInclude]
        [JsonPropertyName("open_invoices")]
        public IReadOnlyList<NextInvoice> OpenInvoices { get; private set; }

        [JsonInclude]
        [JsonPropertyName("has_open_invoices")]
        public bool HasOpenInvoices { get; private set; }

        [JsonInclude]
        [JsonPropertyName("cancels_immediately")]
        public bool CancelsImmediately { get; private set; }

        [JsonInclude]
        [JsonPropertyName("pending_change")]
        public JsonElement? PendingChange { get; private set; }

        [JsonInclude]
        [JsonPropertyName("has_used_starter_coupon_on_account")]
        public bool HasUsedStarterCouponOnAccount { get; private set; }

        [JsonInclude]
        [JsonPropertyName("has_used_creator_coupon_on_account")]
        public bool HasUsedCreatorCouponOnAccount { get; private set; }

        [JsonInclude]
        [JsonPropertyName("is_eligible_for_starter_promo")]
        public bool IsEligibleForStarterPromo { get; private set; }
    }
}
