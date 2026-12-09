// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.Voices
{
    public sealed class VoiceSharing
    {
        [JsonInclude]
        [JsonPropertyName("status")]
        public string Status { get; private set; }

        [JsonInclude]
        [JsonPropertyName("history_item_sample_id")]
        public string HistoryItemSampleId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("date_unix")]
        public int DateUnix { get; private set; }

        [JsonIgnore]
        public DateTime Date => DateTimeOffset.FromUnixTimeSeconds(DateUnix).DateTime;

        [JsonInclude]
        [JsonPropertyName("whitelisted_emails")]
        public IReadOnlyList<string> WhitelistedEmails { get; private set; }

        [JsonInclude]
        [JsonPropertyName("public_owner_id")]
        public string PublicOwnerId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("original_voice_id")]
        public string OriginalVoiceId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("financial_rewards_enabled")]
        public bool FinancialRewardsEnabled { get; private set; }

        [JsonInclude]
        [JsonPropertyName("free_users_allowed")]
        public bool FreeUsersAllowed { get; private set; }

        [JsonInclude]
        [JsonPropertyName("live_moderation_enabled")]
        public bool LiveModerationEnabled { get; private set; }

        [JsonInclude]
        [JsonPropertyName("rate")]
        public float? Rate { get; private set; }

        [JsonInclude]
        [JsonPropertyName("fiat_rate")]
        public float? FiatRate { get; private set; }

        [JsonInclude]
        [JsonPropertyName("notice_period")]
        public int NoticePeriod { get; private set; }

        [JsonInclude]
        [JsonPropertyName("disable_at_unix")]
        public int? DisableAtUnix { get; private set; }

        [JsonIgnore]
        public DateTime? DisableAt => DisableAtUnix.HasValue
            ? DateTimeOffset.FromUnixTimeSeconds(DisableAtUnix.Value).DateTime
            : null;

        [JsonInclude]
        [JsonPropertyName("voice_mixing_allowed")]
        public bool VoiceMixingAllowed { get; private set; }

        [JsonInclude]
        [JsonPropertyName("featured")]
        public bool Featured { get; private set; }

        [JsonInclude]
        [JsonPropertyName("category")]
        public string Category { get; private set; }

        [JsonInclude]
        [JsonPropertyName("reader_app_enabled")]
        public bool? ReaderAppEnabled { get; private set; }

        [JsonInclude]
        [JsonPropertyName("image_url")]
        public string ImageUrl { get; private set; }

        [JsonInclude]
        [JsonPropertyName("ban_reason")]
        public string BanReason { get; private set; }

        [JsonInclude]
        [JsonPropertyName("liked_by_count")]
        public int LikedByCount { get; private set; }

        [JsonInclude]
        [JsonPropertyName("cloned_by_count")]
        public int ClonedByCount { get; private set; }

        [JsonInclude]
        [JsonPropertyName("name")]
        public string Name { get; private set; }

        [JsonInclude]
        [JsonPropertyName("description")]
        public string Description { get; private set; }

        [JsonInclude]
        [JsonPropertyName("labels")]
        public IReadOnlyDictionary<string, string> Labels { get; private set; }

        [JsonInclude]
        [JsonPropertyName("review_status")]
        public string ReviewStatus { get; private set; }

        [JsonInclude]
        [JsonPropertyName("review_message")]
        public string ReviewMessage { get; private set; }

        [JsonInclude]
        [JsonPropertyName("enabled_in_library")]
        public bool EnabledInLibrary { get; private set; }

        [JsonInclude]
        [JsonPropertyName("instagram_username")]
        public string InstagramUsername { get; private set; }

        [JsonInclude]
        [JsonPropertyName("twitter_username")]
        public string TwitterUsername { get; private set; }

        [JsonInclude]
        [JsonPropertyName("youtube_username")]
        public string YoutubeUsername { get; private set; }

        [JsonInclude]
        [JsonPropertyName("tiktok_username")]
        public string TikTokUsername { get; private set; }

        [JsonInclude]
        [JsonPropertyName("moderation_check")]
        public VoiceSharingModerationCheck ModerationCheck { get; private set; }

        [JsonInclude]
        [JsonPropertyName("reader_restricted_on")]
        public IReadOnlyList<ReaderResource> ReaderRestrictedOn { get; private set; }
    }

    public sealed class VoiceSharingModerationCheck
    {
        [JsonInclude]
        [JsonPropertyName("date_checked_unix")]
        public int? DateCheckedUnix { get; private set; }

        [JsonIgnore]
        public DateTime? DateChecked => DateCheckedUnix.HasValue
            ? DateTimeOffset.FromUnixTimeSeconds(DateCheckedUnix.Value).DateTime
            : null;

        [JsonInclude]
        [JsonPropertyName("name_value")]
        public string NameValue { get; private set; }

        [JsonInclude]
        [JsonPropertyName("name_check")]
        public bool? NameCheck { get; private set; }

        [JsonInclude]
        [JsonPropertyName("description_value")]
        public string DescriptionValue { get; private set; }

        [JsonInclude]
        [JsonPropertyName("description_check")]
        public bool? DescriptionCheck { get; private set; }

        [JsonInclude]
        [JsonPropertyName("sample_ids")]
        public IReadOnlyList<string> SampleIds { get; private set; }

        [JsonInclude]
        [JsonPropertyName("sample_checks")]
        public IReadOnlyList<float> SampleChecks { get; private set; }

        [JsonInclude]
        [JsonPropertyName("captcha_ids")]
        public IReadOnlyList<string> CaptchaIds { get; private set; }

        [JsonInclude]
        [JsonPropertyName("captcha_checks")]
        public IReadOnlyList<float> CaptchaChecks { get; private set; }
    }

    public sealed class ReaderResource
    {
        [JsonInclude]
        [JsonPropertyName("resource_type")]
        public string ResourceType { get; private set; }

        [JsonInclude]
        [JsonPropertyName("resource_id")]
        public string ResourceId { get; private set; }
    }
}
