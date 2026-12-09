// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.Voices
{
    public sealed class FineTuning
    {
        [JsonInclude]
        [JsonPropertyName("is_allowed_to_fine_tune")]
        public bool IsAllowedToFineTune { get; private set; }

        [JsonInclude]
        [JsonPropertyName("state")]
        public IReadOnlyDictionary<string, string> State { get; private set; }

        [JsonInclude]
        [JsonPropertyName("verification_failures")]
        public IReadOnlyList<string> VerificationFailures { get; private set; }

        [JsonInclude]
        [JsonPropertyName("verification_attempts_count")]
        public int VerificationAttemptsCount { get; private set; }

        [JsonInclude]
        [JsonPropertyName("manual_verification_requested")]
        public bool ManualVerificationRequested { get; private set; }

        [JsonInclude]
        [JsonPropertyName("language")]
        public string Language { get; private set; }

        [JsonInclude]
        [JsonPropertyName("progress")]
        public IReadOnlyDictionary<string, float> Progress { get; private set; }

        [JsonInclude]
        [JsonPropertyName("message")]
        public IReadOnlyDictionary<string, string> Message { get; private set; }

        [JsonInclude]
        [JsonPropertyName("dataset_duration_seconds")]
        public float? DatasetDurationSeconds { get; private set; }

        [JsonInclude]
        [JsonPropertyName("verification_attempts")]
        public IReadOnlyList<VerificationAttempt> VerificationAttempts { get; private set; }

        [JsonInclude]
        [JsonPropertyName("slice_ids")]
        public IReadOnlyList<string> SliceIds { get; private set; }

        [JsonInclude]
        [JsonPropertyName("manual_verification")]
        public ManualVerification ManualVerification { get; private set; }

        [JsonInclude]
        [JsonPropertyName("max_verification_attempts")]
        public int? MaxVerificationAttempts { get; private set; }

        [JsonInclude]
        [JsonPropertyName("next_max_verification_attempts_reset_unix_ms")]
        public long? NextMaxVerificationAttemptsResetUnixMs { get; private set; }
    }

    public sealed class ManualVerification
    {
        [JsonInclude]
        [JsonPropertyName("extra_text")]
        public string ExtraText { get; private set; }

        [JsonInclude]
        [JsonPropertyName("request_time_unix")]
        public int RequestTimeUnix { get; private set; }

        [JsonIgnore]
        public DateTime RequestTime => DateTimeOffset.FromUnixTimeSeconds(RequestTimeUnix).DateTime;

        [JsonInclude]
        [JsonPropertyName("files")]
        public IReadOnlyList<ManualVerificationFile> Files { get; private set; }
    }

    public sealed class ManualVerificationFile
    {
        [JsonInclude]
        [JsonPropertyName("file_id")]
        public string FileId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("file_name")]
        public string FileName { get; private set; }

        [JsonInclude]
        [JsonPropertyName("mime_type")]
        public string MimeType { get; private set; }

        [JsonInclude]
        [JsonPropertyName("size_bytes")]
        public int SizeBytes { get; private set; }

        [JsonInclude]
        [JsonPropertyName("upload_date_unix")]
        public int UploadDateUnix { get; private set; }

        [JsonIgnore]
        public DateTime UploadDate => DateTimeOffset.FromUnixTimeSeconds(UploadDateUnix).DateTime;
    }
}
