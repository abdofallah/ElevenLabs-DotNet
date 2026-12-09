// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace ElevenLabs.TextToDialogue
{
    /// <summary>
    /// Request parameters for multi-speaker Text-to-Dialogue synthesis.
    /// </summary>
    public sealed class TextToDialogueRequest
    {
        public const string DefaultModelId = "eleven_v3";

        public TextToDialogueRequest(
            IEnumerable<DialogueInput> inputs,
            Model model = null,
            string languageCode = null,
            DialogueSettings settings = null,
            IReadOnlyList<PronunciationDictionaryLocator> pronunciationDictionaryLocators = null,
            int? seed = null,
            TextNormalization? applyTextNormalization = null,
            IReadOnlyList<string> previousRequestIds = null,
            IReadOnlyList<string> nextRequestIds = null,
            string previousText = null,
            string futureText = null,
            OutputFormat outputFormat = OutputFormat.MP3_44100_128,
            bool? enableLogging = null,
            bool withTimestamps = false)
        {
            if (inputs == null)
            {
                throw new ArgumentNullException(nameof(inputs));
            }

            var inputList = inputs.ToList();

            if (inputList.Count == 0)
            {
                throw new ArgumentException("At least one dialogue input is required.", nameof(inputs));
            }

            Inputs = inputList;
            Model = model?.Id ?? DefaultModelId;
            LanguageCode = languageCode;
            Settings = settings;
            PronunciationDictionaryLocators = pronunciationDictionaryLocators;
            Seed = seed;
            ApplyTextNormalization = applyTextNormalization;
            PreviousRequestIds = previousRequestIds;
            NextRequestIds = nextRequestIds;
            PreviousText = previousText;
            FutureText = futureText;
            OutputFormat = outputFormat;
            EnableLogging = enableLogging;
            WithTimestamps = withTimestamps;
        }

        [JsonPropertyName("inputs")]
        public IReadOnlyList<DialogueInput> Inputs { get; }

        [JsonPropertyName("model_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string Model { get; }

        [JsonPropertyName("language_code")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string LanguageCode { get; }

        [JsonPropertyName("settings")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DialogueSettings Settings { get; }

        [JsonPropertyName("pronunciation_dictionary_locators")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<PronunciationDictionaryLocator> PronunciationDictionaryLocators { get; }

        [JsonPropertyName("seed")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Seed { get; }

        [JsonPropertyName("apply_text_normalization")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TextNormalization? ApplyTextNormalization { get; }

        [JsonPropertyName("previous_request_ids")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<string> PreviousRequestIds { get; }

        [JsonPropertyName("next_request_ids")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<string> NextRequestIds { get; }

        [JsonPropertyName("previous_text")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string PreviousText { get; }

        [JsonPropertyName("future_text")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string FutureText { get; }

        [JsonIgnore]
        public OutputFormat OutputFormat { get; }

        [JsonIgnore]
        public bool? EnableLogging { get; }

        [JsonIgnore]
        public bool WithTimestamps { get; }
    }
}
