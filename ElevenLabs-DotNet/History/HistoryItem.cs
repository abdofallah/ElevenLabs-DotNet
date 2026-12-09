// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ElevenLabs.History
{
    public sealed class HistoryItem
    {
        [JsonInclude]
        [JsonPropertyName("history_item_id")]
        public string Id { get; private set; }

        [JsonInclude]
        [JsonPropertyName("request_id")]
        public string RequestId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("voice_id")]
        public string VoiceId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("model_id")]
        public string ModelId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("voice_name")]
        public string VoiceName { get; private set; }

        [JsonInclude]
        [JsonPropertyName("voice_category")]
        public string VoiceCategory { get; private set; }

        [JsonInclude]
        [JsonPropertyName("text")]
        public string Text { get; private set; }

        [JsonInclude]
        [JsonPropertyName("date_unix")]
        public int DateUnix { get; private set; }

        [JsonIgnore]
        public DateTime Date => DateTimeOffset.FromUnixTimeSeconds(DateUnix).DateTime;

        [JsonInclude]
        [JsonPropertyName("character_count_change_from")]
        public int CharacterCountChangeFrom { get; private set; }

        [JsonInclude]
        [JsonPropertyName("character_count_change_to")]
        public int CharacterCountChangeTo { get; private set; }

        [JsonInclude]
        [JsonPropertyName("content_type")]
        public string ContentType { get; private set; }

        [JsonInclude]
        [JsonPropertyName("state")]
        public string State { get; private set; }

        [JsonInclude]
        [JsonPropertyName("settings")]
        public IReadOnlyDictionary<string, JsonElement> Settings { get; private set; }

        [JsonInclude]
        [JsonPropertyName("share_link_id")]
        public string ShareLinkId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("source")]
        public string Source { get; private set; }

        [JsonInclude]
        [JsonPropertyName("alignments")]
        public HistoryAlignments Alignments { get; private set; }

        [JsonInclude]
        [JsonPropertyName("dialogue")]
        public IReadOnlyList<DialogueInput> Dialogue { get; private set; }

        [JsonInclude]
        [JsonPropertyName("output_format")]
        public string OutputFormat { get; private set; }

        public static implicit operator string(HistoryItem historyItem) => historyItem?.Id;
    }
}
