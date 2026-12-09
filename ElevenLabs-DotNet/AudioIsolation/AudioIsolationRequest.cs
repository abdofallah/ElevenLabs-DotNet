// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.IO;

namespace ElevenLabs.AudioIsolation
{
    /// <summary>
    /// Request parameters for isolating speech from background noise via the Audio Isolation API.
    /// </summary>
    public sealed class AudioIsolationRequest : IDisposable
    {
        private readonly bool ownsStream;
        private bool isDisposed;

        /// <summary>
        /// Creates a new <see cref="AudioIsolationRequest"/> from an audio stream.
        /// </summary>
        /// <param name="audioStream">The input audio stream containing speech and background noise.</param>
        /// <param name="fileName">Optional file name for the uploaded audio part. Defaults to <c>audio.mp3</c>.</param>
        /// <param name="fileFormat">Optional input audio format (<see cref="AudioFileFormat.Other"/> or <see cref="AudioFileFormat.PcmS16le16"/>).</param>
        /// <param name="previewBase64">Optional base64-encoded preview image/thumbnail for non-streaming audio isolation.</param>
        public AudioIsolationRequest(
            Stream audioStream,
            string fileName = "audio.mp3",
            AudioFileFormat? fileFormat = null,
            string previewBase64 = null)
        {
            AudioStream = audioStream ?? throw new ArgumentNullException(nameof(audioStream));
            FileName = string.IsNullOrWhiteSpace(fileName) ? "audio.mp3" : fileName;
            FileFormat = fileFormat;
            PreviewBase64 = previewBase64;
        }

        /// <summary>
        /// Creates a new <see cref="AudioIsolationRequest"/> from a local audio file path.
        /// </summary>
        public AudioIsolationRequest(
            string audioFilePath,
            AudioFileFormat? fileFormat = null,
            string previewBase64 = null)
            : this(OpenFile(audioFilePath), Path.GetFileName(audioFilePath), fileFormat, previewBase64)
        {
            ownsStream = true;
        }

        public Stream AudioStream { get; }

        public string FileName { get; }

        public AudioFileFormat? FileFormat { get; }

        public string PreviewBase64 { get; }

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
