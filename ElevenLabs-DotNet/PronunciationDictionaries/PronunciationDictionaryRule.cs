// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Text.Json.Serialization;

namespace ElevenLabs.PronunciationDictionaries
{
    /// <summary>
    /// Base type for polymorphic pronunciation dictionary rules discriminated by <c>type</c> (<c>alias</c> or <c>phoneme</c>).
    /// </summary>
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(PronunciationDictionaryAliasRule), "alias")]
    [JsonDerivedType(typeof(PronunciationDictionaryPhonemeRule), "phoneme")]
    public abstract record PronunciationDictionaryRule
    {
        protected PronunciationDictionaryRule() { }

        protected PronunciationDictionaryRule(string stringToReplace, bool? caseSensitive = null, bool? wordBoundaries = null)
        {
            if (string.IsNullOrWhiteSpace(stringToReplace))
            {
                throw new ArgumentNullException(nameof(stringToReplace));
            }

            StringToReplace = stringToReplace;
            CaseSensitive = caseSensitive;
            WordBoundaries = wordBoundaries;
        }

        [JsonInclude]
        [JsonPropertyName("string_to_replace")]
        public string StringToReplace { get; private set; }

        [JsonInclude]
        [JsonPropertyName("case_sensitive")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? CaseSensitive { get; private set; }

        [JsonInclude]
        [JsonPropertyName("word_boundaries")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? WordBoundaries { get; private set; }
    }

    /// <summary>
    /// Pronunciation rule that replaces a matching string with a spoken alias.
    /// </summary>
    public sealed record PronunciationDictionaryAliasRule : PronunciationDictionaryRule
    {
        public PronunciationDictionaryAliasRule() { }

        public PronunciationDictionaryAliasRule(
            string stringToReplace,
            string alias,
            bool? caseSensitive = null,
            bool? wordBoundaries = null)
            : base(stringToReplace, caseSensitive, wordBoundaries)
        {
            if (string.IsNullOrWhiteSpace(alias))
            {
                throw new ArgumentNullException(nameof(alias));
            }

            Alias = alias;
        }

        [JsonInclude]
        [JsonPropertyName("alias")]
        public string Alias { get; private set; }
    }

    /// <summary>
    /// Pronunciation rule that maps a matching string to a phonetic transcription in a specified alphabet (e.g., IPA or CMU).
    /// </summary>
    public sealed record PronunciationDictionaryPhonemeRule : PronunciationDictionaryRule
    {
        public PronunciationDictionaryPhonemeRule() { }

        public PronunciationDictionaryPhonemeRule(
            string stringToReplace,
            string phoneme,
            string alphabet,
            bool? caseSensitive = null,
            bool? wordBoundaries = null)
            : base(stringToReplace, caseSensitive, wordBoundaries)
        {
            if (string.IsNullOrWhiteSpace(phoneme))
            {
                throw new ArgumentNullException(nameof(phoneme));
            }

            if (string.IsNullOrWhiteSpace(alphabet))
            {
                throw new ArgumentNullException(nameof(alphabet));
            }

            Phoneme = phoneme;
            Alphabet = alphabet;
        }

        [JsonInclude]
        [JsonPropertyName("phoneme")]
        public string Phoneme { get; private set; }

        [JsonInclude]
        [JsonPropertyName("alphabet")]
        public string Alphabet { get; private set; }
    }
}
