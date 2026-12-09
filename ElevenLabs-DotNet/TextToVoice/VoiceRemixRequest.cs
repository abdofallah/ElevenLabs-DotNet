// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Text.Json.Serialization;

namespace ElevenLabs.TextToVoice
{
    /// <summary>
    /// Request payload for remixing an existing voice via <c>POST /v1/text-to-voice/{voice_id}/remix</c>.
    /// </summary>
    public sealed class VoiceRemixRequest
    {
        public const int MinVoiceDescriptionLength = 5;
        public const int MaxVoiceDescriptionLength = 1000;
        public const int MinTextLength = 100;
        public const int MaxTextLength = 1000;

        private string text;
        private double? loudness;
        private int? seed;
        private double? guidanceScale;
        private double? promptStrength;

        /// <summary>
        /// Creates a new <see cref="VoiceRemixRequest"/>.
        /// </summary>
        /// <param name="voiceDescription">Description of the changes to make to the voice. Must be between 5 and 1000 characters.</param>
        /// <param name="text">Optional text to generate. When provided, length must be between 100 and 1000 characters.</param>
        /// <param name="autoGenerateText">Optional flag indicating whether to automatically generate text suitable for the voice description.</param>
        /// <param name="loudness">Optional volume level of the generated voice, between -1.0 (quietest) and 1.0 (loudest).</param>
        /// <param name="seed">Optional random seed between 0 and 2147483647 for deterministic voice generation.</param>
        /// <param name="guidanceScale">Optional prompt adherence scale between 0.0 and 100.0.</param>
        /// <param name="streamPreviews">Optional flag indicating whether previews should be streamed via the preview stream endpoint instead of returned inline.</param>
        /// <param name="remixingSessionId">Optional remixing session ID.</param>
        /// <param name="remixingSessionIterationId">Optional remixing session iteration ID.</param>
        /// <param name="promptStrength">Optional balance between prompt and reference audio, between 0.0 and 1.0.</param>
        public VoiceRemixRequest(
            string voiceDescription,
            string text = null,
            bool? autoGenerateText = null,
            double? loudness = null,
            int? seed = null,
            double? guidanceScale = null,
            bool? streamPreviews = null,
            string remixingSessionId = null,
            string remixingSessionIterationId = null,
            double? promptStrength = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(voiceDescription);

            if (voiceDescription.Length is < MinVoiceDescriptionLength or > MaxVoiceDescriptionLength)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(voiceDescription),
                    $"Voice description length must be between {MinVoiceDescriptionLength} and {MaxVoiceDescriptionLength} characters.");
            }

            VoiceDescription = voiceDescription;
            Text = text;
            AutoGenerateText = autoGenerateText;
            Loudness = loudness;
            Seed = seed;
            GuidanceScale = guidanceScale;
            StreamPreviews = streamPreviews;
            RemixingSessionId = remixingSessionId;
            RemixingSessionIterationId = remixingSessionIterationId;
            PromptStrength = promptStrength;
        }

        /// <summary>
        /// Description of the changes to make to the voice (5 to 1000 characters).
        /// </summary>
        [JsonPropertyName("voice_description")]
        public string VoiceDescription { get; }

        /// <summary>
        /// Text to generate. When provided, length must be between 100 and 1000 characters.
        /// </summary>
        [JsonPropertyName("text")]
        public string Text
        {
            get => text;
            init
            {
                if (value != null && value.Length is < MinTextLength or > MaxTextLength)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(Text),
                        $"Text length must be between {MinTextLength} and {MaxTextLength} characters.");
                }

                text = value;
            }
        }

        /// <summary>
        /// Whether to automatically generate a text suitable for the voice description.
        /// </summary>
        [JsonPropertyName("auto_generate_text")]
        public bool? AutoGenerateText { get; init; }

        /// <summary>
        /// Controls the volume level of the generated voice (-1.0 is quietest, 1.0 is loudest).
        /// </summary>
        [JsonPropertyName("loudness")]
        public double? Loudness
        {
            get => loudness;
            init
            {
                if (value is < -1.0 or > 1.0)
                {
                    throw new ArgumentOutOfRangeException(nameof(Loudness), "Loudness must be between -1.0 and 1.0.");
                }

                loudness = value;
            }
        }

        /// <summary>
        /// Random number that controls voice generation (0 to 2147483647).
        /// </summary>
        [JsonPropertyName("seed")]
        public int? Seed
        {
            get => seed;
            init
            {
                if (value is < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(Seed), "Seed must be between 0 and 2147483647.");
                }

                seed = value;
            }
        }

        /// <summary>
        /// Controls how closely the AI follows the prompt (0.0 to 100.0).
        /// </summary>
        [JsonPropertyName("guidance_scale")]
        public double? GuidanceScale
        {
            get => guidanceScale;
            init
            {
                if (value is < 0.0 or > 100.0)
                {
                    throw new ArgumentOutOfRangeException(nameof(GuidanceScale), "Guidance scale must be between 0.0 and 100.0.");
                }

                guidanceScale = value;
            }
        }

        /// <summary>
        /// Determines whether previews should be streamed via the preview stream endpoint instead of returned inline.
        /// </summary>
        [JsonPropertyName("stream_previews")]
        public bool? StreamPreviews { get; init; }

        /// <summary>
        /// The remixing session ID.
        /// </summary>
        [JsonPropertyName("remixing_session_id")]
        public string RemixingSessionId { get; init; }

        /// <summary>
        /// The ID of the remixing session iteration where these generations should be attached.
        /// </summary>
        [JsonPropertyName("remixing_session_iteration_id")]
        public string RemixingSessionIterationId { get; init; }

        /// <summary>
        /// Controls the balance of prompt versus reference audio (0.0 to 1.0).
        /// </summary>
        [JsonPropertyName("prompt_strength")]
        public double? PromptStrength
        {
            get => promptStrength;
            init
            {
                if (value is < 0.0 or > 1.0)
                {
                    throw new ArgumentOutOfRangeException(nameof(PromptStrength), "Prompt strength must be between 0.0 and 1.0.");
                }

                promptStrength = value;
            }
        }
    }
}
