// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.TextToVoice
{
    /// <summary>
    /// Request payload for saving a generated voice preview as a permanent voice via <c>POST /v1/text-to-voice</c>.
    /// </summary>
    public sealed class CreateVoiceRequest
    {
        public const int MinVoiceDescriptionLength = 20;
        public const int MaxVoiceDescriptionLength = 1000;

        /// <summary>
        /// Creates a new <see cref="CreateVoiceRequest"/>.
        /// </summary>
        /// <param name="voiceName">Name to use for the created voice.</param>
        /// <param name="voiceDescription">Description to use for the created voice. Must be between 20 and 1000 characters.</param>
        /// <param name="generatedVoiceId">The <c>generated_voice_id</c> obtained from design or remix previews.</param>
        /// <param name="labels">Optional metadata labels to add to the created voice.</param>
        /// <param name="playedNotSelectedVoiceIds">Optional list of voice IDs that were played but not selected (used for RLHF).</param>
        public CreateVoiceRequest(
            string voiceName,
            string voiceDescription,
            string generatedVoiceId,
            IReadOnlyDictionary<string, string> labels = null,
            IReadOnlyList<string> playedNotSelectedVoiceIds = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(voiceName);
            ArgumentException.ThrowIfNullOrWhiteSpace(voiceDescription);
            ArgumentException.ThrowIfNullOrWhiteSpace(generatedVoiceId);

            if (voiceDescription.Length is < MinVoiceDescriptionLength or > MaxVoiceDescriptionLength)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(voiceDescription),
                    $"Voice description length must be between {MinVoiceDescriptionLength} and {MaxVoiceDescriptionLength} characters.");
            }

            VoiceName = voiceName;
            VoiceDescription = voiceDescription;
            GeneratedVoiceId = generatedVoiceId;
            Labels = labels;
            PlayedNotSelectedVoiceIds = playedNotSelectedVoiceIds;
        }

        /// <summary>
        /// Name to use for the created voice.
        /// </summary>
        [JsonPropertyName("voice_name")]
        public string VoiceName { get; }

        /// <summary>
        /// Description to use for the created voice (20 to 1000 characters).
        /// </summary>
        [JsonPropertyName("voice_description")]
        public string VoiceDescription { get; }

        /// <summary>
        /// The generated voice ID to save as a permanent voice.
        /// </summary>
        [JsonPropertyName("generated_voice_id")]
        public string GeneratedVoiceId { get; }

        /// <summary>
        /// Optional metadata labels to add to the created voice.
        /// </summary>
        [JsonPropertyName("labels")]
        public IReadOnlyDictionary<string, string> Labels { get; init; }

        /// <summary>
        /// Optional list of voice IDs that the user played but did not select.
        /// </summary>
        [JsonPropertyName("played_not_selected_voice_ids")]
        public IReadOnlyList<string> PlayedNotSelectedVoiceIds { get; init; }
    }
}
