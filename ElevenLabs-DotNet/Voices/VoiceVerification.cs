// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.Voices
{
    public sealed class VoiceVerification
    {
        [JsonInclude]
        [JsonPropertyName("requires_verification")]
        public bool RequiresVerification { get; private set; }

        [JsonInclude]
        [JsonPropertyName("is_verified")]
        public bool IsVerified { get; private set; }

        [JsonInclude]
        [JsonPropertyName("verification_failures")]
        public IReadOnlyList<string> VerificationFailures { get; private set; }

        [JsonInclude]
        [JsonPropertyName("verification_attempts_count")]
        public int VerificationAttemptsCount { get; private set; }

        [JsonInclude]
        [JsonPropertyName("language")]
        public string Language { get; private set; }

        [JsonInclude]
        [JsonPropertyName("verification_attempts")]
        public IReadOnlyList<VerificationAttempt> VerificationAttempts { get; private set; }
    }

    public sealed class VerificationAttempt
    {
        [JsonInclude]
        [JsonPropertyName("text")]
        public string Text { get; private set; }

        [JsonInclude]
        [JsonPropertyName("date_unix")]
        public int DateUnix { get; private set; }

        [JsonIgnore]
        public DateTime Date => DateTimeOffset.FromUnixTimeSeconds(DateUnix).DateTime;

        [JsonInclude]
        [JsonPropertyName("accepted")]
        public bool Accepted { get; private set; }

        [JsonInclude]
        [JsonPropertyName("similarity")]
        public float Similarity { get; private set; }

        [JsonInclude]
        [JsonPropertyName("levenshtein_distance")]
        public float LevenshteinDistance { get; private set; }

        [JsonInclude]
        [JsonPropertyName("recording")]
        public VerificationRecording Recording { get; private set; }
    }

    public sealed class VerificationRecording
    {
        [JsonInclude]
        [JsonPropertyName("recording_id")]
        public string RecordingId { get; private set; }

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

        [JsonInclude]
        [JsonPropertyName("transcription")]
        public string Transcription { get; private set; }
    }
}
