// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.Voices
{
    public sealed class Voice
    {
        public Voice(string id, string name)
        {
            Id = id;
            Name = name;
        }

        [JsonInclude]
        [JsonPropertyName("voice_id")]
        public string Id { get; private set; }

        [JsonInclude]
        [JsonPropertyName("name")]
        public string Name { get; private set; }

        [JsonInclude]
        [JsonPropertyName("samples")]
        public IReadOnlyList<Sample> Samples { get; private set; }

        [JsonInclude]
        [JsonPropertyName("category")]
        public string Category { get; private set; }

        [JsonInclude]
        [JsonPropertyName("fine_tuning")]
        public FineTuning FineTuning { get; private set; }

        [JsonInclude]
        [JsonPropertyName("labels")]
        public IReadOnlyDictionary<string, string> Labels { get; private set; }

        [JsonInclude]
        [JsonPropertyName("description")]
        public string Description { get; private set; }

        [JsonInclude]
        [JsonPropertyName("preview_url")]
        public string PreviewUrl { get; private set; }

        [JsonInclude]
        [JsonPropertyName("available_for_tiers")]
        public IReadOnlyList<string> AvailableForTiers { get; private set; }

        [JsonInclude]
        [JsonPropertyName("settings")]
        public VoiceSettings Settings { get; internal set; }

        [JsonInclude]
        [JsonPropertyName("sharing")]
        public VoiceSharing Sharing { get; private set; }

        [JsonInclude]
        [JsonPropertyName("high_quality_base_model_ids")]
        public IReadOnlyList<string> HighQualityBaseModelIds { get; private set; }

        [JsonInclude]
        [JsonPropertyName("verified_languages")]
        public IReadOnlyList<VerifiedVoiceLanguage> VerifiedLanguages { get; private set; }

        [JsonInclude]
        [JsonPropertyName("collection_ids")]
        public IReadOnlyList<string> CollectionIds { get; private set; }

        [JsonInclude]
        [JsonPropertyName("safety_control")]
        public string SafetyControl { get; private set; }

        [JsonInclude]
        [JsonPropertyName("voice_verification")]
        public VoiceVerification VoiceVerification { get; private set; }

        [JsonInclude]
        [JsonPropertyName("permission_on_resource")]
        public string PermissionOnResource { get; private set; }

        [JsonInclude]
        [JsonPropertyName("is_owner")]
        public bool? IsOwner { get; private set; }

        [JsonInclude]
        [JsonPropertyName("is_legacy")]
        public bool IsLegacy { get; private set; }

        [JsonInclude]
        [JsonPropertyName("is_mixed")]
        public bool IsMixed { get; private set; }

        [JsonInclude]
        [JsonPropertyName("favorited_at_unix")]
        public int? FavoritedAtUnix { get; private set; }

        [JsonIgnore]
        public DateTime? FavoritedAt => FavoritedAtUnix.HasValue
            ? DateTimeOffset.FromUnixTimeSeconds(FavoritedAtUnix.Value).DateTime
            : null;

        [JsonInclude]
        [JsonPropertyName("created_at_unix")]
        public int? CreatedAtUnix { get; private set; }

        [JsonIgnore]
        public DateTime? CreatedAt => CreatedAtUnix.HasValue
            ? DateTimeOffset.FromUnixTimeSeconds(CreatedAtUnix.Value).DateTime
            : null;

        [JsonInclude]
        [JsonPropertyName("is_bookmarked")]
        public bool? IsBookmarked { get; private set; }

        [JsonInclude]
        [JsonPropertyName("recording_quality")]
        public string RecordingQuality { get; private set; }

        [JsonInclude]
        [JsonPropertyName("labelling_status")]
        public string LabellingStatus { get; private set; }

        [JsonInclude]
        [JsonPropertyName("recording_quality_reason")]
        public string RecordingQualityReason { get; private set; }

        public static implicit operator string(Voice voice) => voice.ToString();

        public override string ToString() => Id;

        #region Premade Voices

        [JsonIgnore]
        public static Voice Adam { get; } = new Voice("pNInz6obpgDQGcFmaJgB", nameof(Adam));

        [JsonIgnore]
        public static Voice Antoni { get; } = new Voice("ErXwobaYiN019PkySvjV", nameof(Antoni));

        [JsonIgnore]
        public static Voice Arnold { get; } = new Voice("VR6AewLTigWG4xSOukaG", nameof(Arnold));

        [JsonIgnore]
        public static Voice Bella { get; } = new Voice("EXAVITQu4vr4xnSDxMaL", nameof(Bella));

        [JsonIgnore]
        public static Voice Domi { get; } = new Voice("AZnzlk1XvdvUeBnXmlld", nameof(Domi));

        [JsonIgnore]
        public static Voice Elli { get; } = new Voice("MF3mGyEYCl7XYWbV9V6O", nameof(Elli));

        [JsonIgnore]
        public static Voice Josh { get; } = new Voice("TxGEqnHWrfWFTfGW9XjX", nameof(Josh));

        [JsonIgnore]
        public static Voice Rachel { get; } = new Voice("21m00Tcm4TlvDq8ikWAM", nameof(Rachel));

        [JsonIgnore]
        public static Voice Sam { get; } = new Voice("yoZ06aMxZJJ28mfd3POQ", nameof(Sam));

        #endregion Premade Voices

        public bool Equals(Voice other)
        {
            if (ReferenceEquals(null, other))
            {
                return string.IsNullOrWhiteSpace(Id);
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Name == other.Name &&
                   Id == other.Id &&
                   Equals(Samples, other.Samples) &&
                   Category == other.Category &&
                   Equals(Labels, other.Labels) &&
                   PreviewUrl == other.PreviewUrl &&
                   Equals(AvailableForTiers, other.AvailableForTiers) &&
                   Equals(HighQualityBaseModelIds, other.HighQualityBaseModelIds) &&
                   Equals(Settings, other.Settings);
        }

        public override bool Equals(object voice)
            => ReferenceEquals(this, voice) || voice is Voice other && Equals(other);

        public override int GetHashCode()
            => HashCode.Combine(Name, Id, Samples, Category, Labels, PreviewUrl, AvailableForTiers, Settings);

        public static bool operator !=(Voice left, Voice right) => !(left == right);

        public static bool operator ==(Voice left, Voice right)
        {
            if (left is null && right is null)
            {
                return true;
            }

            if (left is null)
            {
                return string.IsNullOrWhiteSpace(right.Id);
            }

            if (right is null)
            {
                return string.IsNullOrWhiteSpace(left.Id);
            }

            return left.Equals(right);
        }
    }
}
