// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Generic;
using System.IO;
using System.Text.Json.Serialization;

namespace ElevenLabs.SpeechToText
{
    public sealed class SpeechToTextRequest
    {
        public SpeechToTextRequest(
            Stream audioFile,
            string modelId = "scribe_v1",
            string languageCode = null,
            bool tagAudioEvents = true,
            int? numSpeakers = null,
            bool timestamps = false,
            bool diarize = false)
        {
            AudioFile = audioFile;
            ModelId = modelId;
            LanguageCode = languageCode;
            TagAudioEvents = tagAudioEvents;
            NumSpeakers = numSpeakers;
            TimestampsGranularity = timestamps ? "word" : "none";
            Diarize = diarize;
        }

        public SpeechToTextRequest(string modelId = "scribe_v1")
        {
            ModelId = modelId;
            TagAudioEvents = true;
            TimestampsGranularity = "word";
            Diarize = false;
        }

        public Stream AudioFile { get; set; }

        public string FileName { get; set; }

        public string ModelId { get; set; }

        public string Token { get; set; }

        public bool? EnableLogging { get; set; }

        public string LanguageCode { get; set; }

        public IReadOnlyList<string> SecondaryLanguageCodes { get; set; }

        public string NumbersFormat { get; set; }

        public string TranscriptEdit { get; set; }

        public bool TagAudioEvents { get; set; }

        public int? NumSpeakers { get; set; }

        public string TimestampsGranularity { get; set; }

        public bool Diarize { get; set; }

        public double? DiarizationThreshold { get; set; }

        public IReadOnlyList<TranscriptExportOptions> AdditionalFormats { get; set; }

        public string FileFormat { get; set; }

        public string CloudStorageUrl { get; set; }

        public string SourceUrl { get; set; }

        public bool? Webhook { get; set; }

        public string WebhookId { get; set; }

        public double? Temperature { get; set; }

        public int? Seed { get; set; }

        public bool? UseMultiChannel { get; set; }

        public string MultichannelOutputStyle { get; set; }

        public object WebhookMetadata { get; set; }

        public IReadOnlyList<string> EntityDetection { get; set; }

        public bool? NoVerbatim { get; set; }

        public bool? UseSpeakerLibrary { get; set; }

        public bool? DetectSpeakerRoles { get; set; }

        public bool? InferSpeakerNames { get; set; }

        public IReadOnlyList<string> EntityRedaction { get; set; }

        public string EntityRedactionMode { get; set; }

        public IReadOnlyList<string> Keyterms { get; set; }
    }

    public sealed record TranscriptExportOptions
    {
        [JsonPropertyName("format")]
        public string Format { get; init; }

        [JsonPropertyName("include_speakers")]
        public bool? IncludeSpeakers { get; init; }

        [JsonPropertyName("include_timestamps")]
        public bool? IncludeTimestamps { get; init; }

        [JsonPropertyName("segment_on_silence_longer_than_s")]
        public double? SegmentOnSilenceLongerThanSeconds { get; init; }

        [JsonPropertyName("max_segment_duration_s")]
        public double? MaxSegmentDurationSeconds { get; init; }

        [JsonPropertyName("max_segment_chars")]
        public int? MaxSegmentChars { get; init; }

        [JsonPropertyName("max_characters_per_line")]
        public int? MaxCharactersPerLine { get; init; }
    }
}