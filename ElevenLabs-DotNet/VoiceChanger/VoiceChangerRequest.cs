// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Models;
using ElevenLabs.Voices;
using System;
using System.IO;

namespace ElevenLabs.VoiceChanger
{
    /// <summary>
    /// Request parameters for converting speech audio into another voice via the Voice Changer (Speech-to-Speech) API.
    /// </summary>
    public sealed class VoiceChangerRequest : IDisposable
    {
        private readonly bool ownsStream;
        private bool isDisposed;

        /// <summary>
        /// Creates a new <see cref="VoiceChangerRequest"/> from an audio stream.
        /// </summary>
        /// <param name="voice">Target <see cref="Voice"/> to convert the input speech into.</param>
        /// <param name="audioStream">The input audio stream to transform.</param>
        /// <param name="fileName">Optional file name for the uploaded audio part. Defaults to <c>audio.mp3</c>.</param>
        /// <param name="model">Optional speech-to-speech <see cref="Model"/>. Defaults to <see cref="Models.Model.EnglishSpeechToSpeechV2"/>.</param>
        /// <param name="voiceSettings">Optional <see cref="VoiceSettings"/> overriding stored settings for the voice.</param>
        /// <param name="outputFormat">Output format of the generated audio. Defaults to <see cref="OutputFormat.MP3_44100_128"/>.</param>
        /// <param name="seed">Optional deterministic sampling seed between 0 and 4294967295.</param>
        /// <param name="removeBackgroundNoise">If true, removes background noise from the input audio sample.</param>
        /// <param name="fileFormat">Optional input audio file format (<see cref="AudioFileFormat.Other"/> or <see cref="AudioFileFormat.PcmS16le16"/>).</param>
        /// <param name="enableLogging">Optional flag controlling request logging (set to <c>false</c> for zero retention mode).</param>
        public VoiceChangerRequest(
            Voice voice,
            Stream audioStream,
            string fileName = "audio.mp3",
            Model model = null,
            VoiceSettings voiceSettings = null,
            OutputFormat outputFormat = OutputFormat.MP3_44100_128,
            int? seed = null,
            bool removeBackgroundNoise = false,
            AudioFileFormat? fileFormat = null,
            bool? enableLogging = null)
        {
            if (voice == null || string.IsNullOrWhiteSpace(voice.Id))
            {
                throw new ArgumentNullException(nameof(voice));
            }

            AudioStream = audioStream ?? throw new ArgumentNullException(nameof(audioStream));
            Voice = voice;
            FileName = string.IsNullOrWhiteSpace(fileName) ? "audio.mp3" : fileName;
            Model = model ?? Models.Model.EnglishSpeechToSpeechV2;
            VoiceSettings = voiceSettings;
            OutputFormat = outputFormat;
            Seed = seed;
            RemoveBackgroundNoise = removeBackgroundNoise;
            FileFormat = fileFormat;
            EnableLogging = enableLogging;
        }

        /// <summary>
        /// Creates a new <see cref="VoiceChangerRequest"/> from a local audio file path.
        /// </summary>
        public VoiceChangerRequest(
            Voice voice,
            string audioFilePath,
            Model model = null,
            VoiceSettings voiceSettings = null,
            OutputFormat outputFormat = OutputFormat.MP3_44100_128,
            int? seed = null,
            bool removeBackgroundNoise = false,
            AudioFileFormat? fileFormat = null,
            bool? enableLogging = null)
            : this(
                voice,
                OpenFile(audioFilePath),
                Path.GetFileName(audioFilePath),
                model,
                voiceSettings,
                outputFormat,
                seed,
                removeBackgroundNoise,
                fileFormat,
                enableLogging)
        {
            ownsStream = true;
        }

        public Voice Voice { get; }

        public Stream AudioStream { get; }

        public string FileName { get; }

        public Model Model { get; }

        public VoiceSettings VoiceSettings { get; }

        public OutputFormat OutputFormat { get; }

        public int? Seed { get; }

        public bool RemoveBackgroundNoise { get; }

        public AudioFileFormat? FileFormat { get; }

        public bool? EnableLogging { get; }

        public void Dispose()
        {
            if (!isDisposed)
            {
                if (ownsStream)
                {
                    AudioStream?.Dispose();
                }

                isDisposed = true;
            }
        }

        private static FileStream OpenFile(string audioFilePath)
        {
            if (string.IsNullOrWhiteSpace(audioFilePath))
            {
                throw new ArgumentNullException(nameof(audioFilePath));
            }

            return File.OpenRead(audioFilePath);
        }
    }
}
