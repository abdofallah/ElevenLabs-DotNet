// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ElevenLabs.Dubbing
{
    /// <summary>
    /// Request parameters for creating a dubbing project via <c>POST /v1/dubbing/project</c>.
    /// </summary>
    public sealed class CreateDubbingProjectRequest : IDisposable
    {
        private readonly bool ownsFileStream;
        private readonly bool ownsTranscriptStream;
        private bool isDisposed;

        /// <summary>
        /// Creates a dubbing project request from a local media file path.
        /// The file is streamed directly during upload without buffering into memory.
        /// </summary>
        public CreateDubbingProjectRequest(
            string filePath,
            string reference = null,
            string sourceLanguage = null,
            string modelId = null,
            IEnumerable<string> keyterms = null,
            IEnumerable<string> webhookIds = null,
            string targetLanguage = null,
            Stream transcriptStream = null,
            string transcriptJson = null,
            bool leaveTranscriptOpen = false)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

            var fileInfo = new FileInfo(filePath);

            if (!fileInfo.Exists)
            {
                throw new FileNotFoundException($"File not found: {filePath}", filePath);
            }

            FileStream = fileInfo.OpenRead();
            FileName = fileInfo.Name;
            FileMediaType = GetMediaTypeFromExtension(fileInfo.Extension);
            ownsFileStream = true;

            Reference = reference;
            SourceLanguage = sourceLanguage;
            ModelId = modelId;
            Keyterms = keyterms?.ToList();
            WebhookIds = webhookIds?.ToList();
            TargetLanguage = targetLanguage;

            InitializeTranscript(transcriptStream, transcriptJson, leaveTranscriptOpen, out ownsTranscriptStream);
        }

        /// <summary>
        /// Creates a dubbing project request from a readable media <see cref="Stream"/>.
        /// The stream is uploaded directly via <see cref="System.Net.Http.StreamContent"/> without buffering into memory.
        /// </summary>
        public CreateDubbingProjectRequest(
            Stream fileStream,
            string fileName,
            string mediaType = null,
            bool leaveOpen = false,
            string reference = null,
            string sourceLanguage = null,
            string modelId = null,
            IEnumerable<string> keyterms = null,
            IEnumerable<string> webhookIds = null,
            string targetLanguage = null,
            Stream transcriptStream = null,
            string transcriptJson = null,
            bool leaveTranscriptOpen = false)
        {
            ArgumentNullException.ThrowIfNull(fileStream);
            ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

            if (!fileStream.CanRead)
            {
                throw new ArgumentException("File stream must be readable.", nameof(fileStream));
            }

            if (fileStream.CanSeek && fileStream.Length == 0)
            {
                throw new ArgumentException("File stream cannot be empty.", nameof(fileStream));
            }

            FileStream = fileStream;
            FileName = fileName;
            FileMediaType = string.IsNullOrWhiteSpace(mediaType)
                ? GetMediaTypeFromExtension(Path.GetExtension(fileName))
                : mediaType;
            ownsFileStream = !leaveOpen;
            LeaveFileOpen = leaveOpen;

            Reference = reference;
            SourceLanguage = sourceLanguage;
            ModelId = modelId;
            Keyterms = keyterms?.ToList();
            WebhookIds = webhookIds?.ToList();
            TargetLanguage = targetLanguage;

            InitializeTranscript(transcriptStream, transcriptJson, leaveTranscriptOpen, out ownsTranscriptStream);
        }

        /// <summary>
        /// Creates a dubbing project request from a public HTTP(S) source media URL.
        /// </summary>
        public CreateDubbingProjectRequest(
            Uri sourceUrl,
            string reference = null,
            string sourceLanguage = null,
            string modelId = null,
            IEnumerable<string> keyterms = null,
            IEnumerable<string> webhookIds = null,
            string targetLanguage = null,
            Stream transcriptStream = null,
            string transcriptJson = null,
            bool leaveTranscriptOpen = false)
        {
            ArgumentNullException.ThrowIfNull(sourceUrl);

            if (!sourceUrl.IsAbsoluteUri)
            {
                throw new ArgumentException("Source URL must be an absolute URI.", nameof(sourceUrl));
            }

            SourceUrl = sourceUrl;
            Reference = reference;
            SourceLanguage = sourceLanguage;
            ModelId = modelId;
            Keyterms = keyterms?.ToList();
            WebhookIds = webhookIds?.ToList();
            TargetLanguage = targetLanguage;

            InitializeTranscript(transcriptStream, transcriptJson, leaveTranscriptOpen, out ownsTranscriptStream);
        }

        private void InitializeTranscript(Stream transcriptStream, string transcriptJson, bool leaveTranscriptOpen, out bool ownsTranscript)
        {
            if (transcriptStream != null && !string.IsNullOrWhiteSpace(transcriptJson))
            {
                throw new ArgumentException("Provide either transcriptStream or transcriptJson, not both.");
            }

            if (transcriptStream != null)
            {
                if (!transcriptStream.CanRead)
                {
                    throw new ArgumentException("Transcript stream must be readable.", nameof(transcriptStream));
                }

                TranscriptStream = transcriptStream;
                LeaveTranscriptOpen = leaveTranscriptOpen;
                ownsTranscript = !leaveTranscriptOpen;
            }
            else
            {
                TranscriptJson = transcriptJson;
                ownsTranscript = false;
            }
        }

        /// <summary>
        /// Readable stream for the source media file (up to 3 GiB). Mutually exclusive with <see cref="SourceUrl"/>.
        /// </summary>
        public Stream FileStream { get; }

        /// <summary>
        /// Filename for the uploaded source media.
        /// </summary>
        public string FileName { get; }

        /// <summary>
        /// MIME content type for the uploaded source media.
        /// </summary>
        public string FileMediaType { get; }

        /// <summary>
        /// Whether to leave <see cref="FileStream"/> open after upload and disposal.
        /// </summary>
        public bool LeaveFileOpen { get; }

        /// <summary>
        /// Public HTTP(S) URL of the source media. Mutually exclusive with <see cref="FileStream"/>.
        /// </summary>
        public Uri SourceUrl { get; }

        /// <summary>
        /// Optional free-form reference string (at most 500 characters) stored and echoed back verbatim.
        /// </summary>
        public string Reference { get; }

        /// <summary>
        /// Optional BCP-47 language tag of the source media.
        /// </summary>
        public string SourceLanguage { get; }

        /// <summary>
        /// Optional dubbing model identifier (e.g., <c>dubbing_v1</c> or <c>dubbing_v2</c>).
        /// </summary>
        public string ModelId { get; }

        /// <summary>
        /// Optional key terms to bias transcription and translation toward.
        /// </summary>
        public IReadOnlyList<string> Keyterms { get; }

        /// <summary>
        /// Optional workspace webhook IDs to notify as the project and its language targets progress.
        /// </summary>
        public IReadOnlyList<string> WebhookIds { get; }

        /// <summary>
        /// Optional BCP-47 target language shortcut to create an initial language target automatically.
        /// </summary>
        public string TargetLanguage { get; }

        /// <summary>
        /// Enterprise only. Optional JSON transcript stream to use instead of transcribing the source.
        /// </summary>
        public Stream TranscriptStream { get; private set; }

        /// <summary>
        /// Whether to leave <see cref="TranscriptStream"/> open after upload and disposal.
        /// </summary>
        public bool LeaveTranscriptOpen { get; private set; }

        /// <summary>
        /// Enterprise only. Optional JSON transcript string to use instead of transcribing the source.
        /// </summary>
        public string TranscriptJson { get; private set; }

        internal static string GetMediaTypeFromExtension(string extension)
            => extension?.ToLowerInvariant() switch
            {
                ".3gp" => "video/3gpp",
                ".aac" or ".acc" => "audio/aac",
                ".avi" => "video/x-msvideo",
                ".flac" => "audio/flac",
                ".m4a" => "audio/mp4",
                ".mkv" => "video/x-matroska",
                ".mov" => "video/quicktime",
                ".mp3" => "audio/mpeg",
                ".mp4" => "video/mp4",
                ".ogg" => "audio/ogg",
                ".raw" => "audio/raw",
                ".wav" => "audio/wav",
                ".webm" => "video/webm",
                _ => "application/octet-stream"
            };

        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            isDisposed = true;

            if (ownsFileStream)
            {
                FileStream?.Dispose();
            }

            if (ownsTranscriptStream)
            {
                TranscriptStream?.Dispose();
            }
        }
    }
}
