// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ElevenLabs.SpeechToText
{
    public sealed record SpeechToTextResponse
    {
        [JsonPropertyName("text")]
        public string Text { get; init; }

        [JsonPropertyName("language_code")]
        public string LanguageCode { get; init; }

        [JsonPropertyName("language_probability")]
        public double LanguageProbability { get; init; }

        [JsonPropertyName("words")]
        public TranscriptionWord[] Words { get; init; }

        [JsonPropertyName("channel_index")]
        public int? ChannelIndex { get; init; }

        [JsonPropertyName("additional_formats")]
        public AdditionalFormatResponse[] AdditionalFormats { get; init; }

        [JsonPropertyName("transcription_id")]
        public string TranscriptionId { get; init; }

        [JsonPropertyName("entities")]
        public DetectedEntity[] Entities { get; init; }

        [JsonPropertyName("audio_duration_secs")]
        public double? AudioDurationSecs { get; init; }

        [JsonPropertyName("edited_transcript")]
        public EditedTranscriptResult EditedTranscript { get; init; }

        [JsonPropertyName("speaker_names")]
        public IReadOnlyDictionary<string, string> SpeakerNames { get; init; }
    }

    public sealed record AdditionalFormatResponse
    {
        [JsonPropertyName("requested_format")]
        public string RequestedFormat { get; init; }

        [JsonPropertyName("file_extension")]
        public string FileExtension { get; init; }

        [JsonPropertyName("content_type")]
        public string ContentType { get; init; }

        [JsonPropertyName("is_base64_encoded")]
        public bool IsBase64Encoded { get; init; }

        [JsonPropertyName("content")]
        public string Content { get; init; }
    }

    public sealed record DetectedEntity
    {
        [JsonPropertyName("text")]
        public string Text { get; init; }

        [JsonPropertyName("entity_type")]
        public string EntityType { get; init; }

        [JsonPropertyName("start_char")]
        public int StartChar { get; init; }

        [JsonPropertyName("end_char")]
        public int EndChar { get; init; }
    }

    [JsonConverter(typeof(EditedTranscriptResultJsonConverter))]
    public abstract record EditedTranscriptResult
    {
        [JsonPropertyName("kind")]
        public string Kind { get; init; }
    }

    public sealed record EditedTranscript : EditedTranscriptResult
    {
        public EditedTranscript()
        {
            Kind = "transcript";
        }

        [JsonPropertyName("text")]
        public string Text { get; init; }

        [JsonPropertyName("edited_text")]
        public string EditedText { get; init; }
    }

    public sealed record TranscriptEditError : EditedTranscriptResult
    {
        public TranscriptEditError()
        {
            Kind = "error";
        }

        [JsonPropertyName("error_type")]
        public string ErrorType { get; init; }

        [JsonPropertyName("message")]
        public string Message { get; init; }
    }

    internal sealed class EditedTranscriptResultJsonConverter : JsonConverter<EditedTranscriptResult>
    {
        public override EditedTranscriptResult Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new JsonException($"Expected JSON object for edited_transcript, got {root.ValueKind}.");
            }

            string kind = null;

            if (root.TryGetProperty("kind", out var kindElement) && kindElement.ValueKind == JsonValueKind.String)
            {
                kind = kindElement.GetString();
            }

            return kind switch
            {
                "transcript" => root.Deserialize<EditedTranscript>(options),
                "error" => root.Deserialize<TranscriptEditError>(options),
                _ => throw new JsonException($"Unknown edited_transcript kind '{kind}'.")
            };
        }

        public override void Write(Utf8JsonWriter writer, EditedTranscriptResult value, JsonSerializerOptions options)
        {
            switch (value)
            {
                case null:
                    writer.WriteNullValue();
                    break;
                case EditedTranscript transcript:
                    JsonSerializer.Serialize(writer, transcript, options);
                    break;
                case TranscriptEditError error:
                    JsonSerializer.Serialize(writer, error, options);
                    break;
                default:
                    throw new JsonException($"Unsupported EditedTranscriptResult type '{value.GetType().Name}'.");
            }
        }
    }

    public sealed record MultichannelSpeechToTextResponse
    {
        [JsonPropertyName("transcripts")]
        public SpeechToTextResponse[] Transcripts { get; init; }

        [JsonPropertyName("transcription_id")]
        public string TranscriptionId { get; init; }

        [JsonPropertyName("audio_duration_secs")]
        public double? AudioDurationSecs { get; init; }
    }

    public sealed record SpeechToTextWebhookResponse
    {
        [JsonPropertyName("message")]
        public string Message { get; init; }

        [JsonPropertyName("request_id")]
        public string RequestId { get; init; }

        [JsonPropertyName("transcription_id")]
        public string TranscriptionId { get; init; }
    }
}