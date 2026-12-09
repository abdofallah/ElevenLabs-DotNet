// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Music.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Music
{
    /// <summary>
    /// Represents a single part of a <c>multipart/mixed</c> response from <c>POST /v1/music/detailed</c>.
    /// </summary>
    public sealed class MusicMultipartPart
    {
        public string ContentType { get; init; } = "application/octet-stream";

        public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public byte[] Content { get; init; } = Array.Empty<byte>();
    }

    /// <summary>
    /// Parsed result of a <c>multipart/mixed</c> response from <c>POST /v1/music/detailed</c>.
    /// </summary>
    public sealed class MusicMultipartMixedResponse
    {
        public JsonElement? Metadata { get; init; }

        public byte[] AudioBytes { get; init; } = Array.Empty<byte>();

        public string? AudioContentType { get; init; }

        public IReadOnlyList<MusicMultipartPart> Parts { get; init; } = Array.Empty<MusicMultipartPart>();
    }

    /// <summary>
    /// Represents a single Server-Sent Event emitted by <c>POST /v1/music/detailed/stream</c>.
    /// </summary>
    public sealed class MusicStreamEvent
    {
        public string? EventType { get; init; }

        public string Data { get; init; } = string.Empty;

        public JsonElement? JsonData { get; init; }
    }

    public partial class MusicEndpoint
    {
        /// <summary>
        /// Composes music with detailed metadata and audio bytes parsed from the <c>multipart/mixed</c> response (<c>POST /v1/music/detailed</c>).
        /// </summary>
        public async Task<MusicMultipartMixedResponse> ComposeDetailedMultipartAsync(
            BodyComposeMusicWithADetailedResponseV1MusicDetailedPost request,
            string? outputFormat = null,
            bool? enableLogging = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            using var response = await ComposeDetailedAsync(request, outputFormat, enableLogging, cancellationToken).ConfigureAwait(false);
            var boundary = response.Content.Headers.ContentType?.Parameters
                .FirstOrDefault(p => string.Equals(p.Name, "boundary", StringComparison.OrdinalIgnoreCase))
                ?.Value?.Trim('"');

            var rawBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(boundary))
            {
                return new MusicMultipartMixedResponse
                {
                    AudioBytes = rawBytes,
                    AudioContentType = response.Content.Headers.ContentType?.MediaType,
                    Parts = new[]
                    {
                        new MusicMultipartPart
                        {
                            ContentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream",
                            Content = rawBytes
                        }
                    }
                };
            }

            var parts = ParseMultipartMixed(rawBytes, boundary);
            JsonElement? metadata = null;
            byte[] audioBytes = Array.Empty<byte>();
            string? audioContentType = null;

            foreach (var part in parts)
            {
                if (part.ContentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    using var doc = JsonDocument.Parse(part.Content);
                    metadata = doc.RootElement.Clone();
                }
                else if (part.ContentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) ||
                         part.ContentType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase))
                {
                    audioBytes = part.Content;
                    audioContentType = part.ContentType;
                }
            }

            return new MusicMultipartMixedResponse
            {
                Metadata = metadata,
                AudioBytes = audioBytes,
                AudioContentType = audioContentType,
                Parts = parts
            };
        }

        /// <summary>
        /// Streams Server-Sent Events from <c>POST /v1/music/detailed/stream</c> (<c>text/event-stream</c>).
        /// </summary>
        public async IAsyncEnumerable<MusicStreamEvent> ComposeDetailedEventStreamAsync(
            BodyStreamComposedMusicWithADetailedResponseV1MusicDetailedStreamPost request,
            string? outputFormat = null,
            bool? enableLogging = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            using var response = await ComposeDetailedStreamAsync(request, outputFormat, enableLogging, cancellationToken).ConfigureAwait(false);
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var reader = new StreamReader(stream, Encoding.UTF8);

            string? currentEvent = null;
            var dataBuilder = new StringBuilder();

            while (!cancellationToken.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
                if (line == null)
                {
                    break;
                }

                if (line.Length == 0)
                {
                    if (dataBuilder.Length > 0)
                    {
                        var payload = dataBuilder.ToString().TrimEnd('\n');
                        dataBuilder.Clear();
                        if (string.Equals(payload, "[DONE]", StringComparison.Ordinal))
                        {
                            yield break;
                        }

                        yield return CreateStreamEvent(currentEvent, payload);
                        currentEvent = null;
                    }

                    continue;
                }

                if (line.StartsWith(':'))
                {
                    continue;
                }

                if (line.StartsWith("event:", StringComparison.OrdinalIgnoreCase))
                {
                    currentEvent = line["event:".Length..].Trim();
                }
                else if (line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                {
                    var value = line["data:".Length..];
                    if (value.StartsWith(' '))
                    {
                        value = value[1..];
                    }

                    dataBuilder.Append(value).Append('\n');
                }
            }

            if (dataBuilder.Length > 0)
            {
                var payload = dataBuilder.ToString().TrimEnd('\n');
                if (!string.Equals(payload, "[DONE]", StringComparison.Ordinal))
                {
                    yield return CreateStreamEvent(currentEvent, payload);
                }
            }
        }

        /// <summary>
        /// Separates stems from an audio file stream (<c>POST /v1/music/stem-separation</c>).
        /// </summary>
        public async Task<byte[]> SeparateStemsFromFileAsync(
            Stream file,
            string fileName = "track.mp3",
            string? stemVariationId = null,
            string? outputFormat = null,
            bool? enableLogging = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(file);

            using var content = new MultipartFormDataContent();
            await AppendFileToFormAsync(content, "file", file, string.IsNullOrWhiteSpace(fileName) ? "track.mp3" : fileName, null, cancellationToken).ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(stemVariationId))
            {
                content.Add(new StringContent(stemVariationId), "stem_variation_id");
            }

            return await SeparateSongStemsAsync(content, outputFormat, enableLogging, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Uploads a music file for processing (<c>POST /v1/music/upload</c>).
        /// </summary>
        public async Task<MusicUploadResponse> UploadSongFileAsync(
            Stream file,
            string fileName = "track.mp3",
            bool? extractCompositionPlan = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(file);

            using var content = new MultipartFormDataContent();
            await AppendFileToFormAsync(content, "file", file, string.IsNullOrWhiteSpace(fileName) ? "track.mp3" : fileName, null, cancellationToken).ConfigureAwait(false);

            if (extractCompositionPlan.HasValue)
            {
                content.Add(new StringContent(extractCompositionPlan.Value ? "true" : "false"), "extract_composition_plan");
            }

            return await UploadSongAsync(content, cancellationToken).ConfigureAwait(false);
        }

        private static MusicStreamEvent CreateStreamEvent(string? eventType, string data)
        {
            JsonElement? json = null;
            try
            {
                using var doc = JsonDocument.Parse(data);
                json = doc.RootElement.Clone();
            }
            catch (JsonException)
            {
                // Keep raw text payload when event data is non-JSON.
            }

            return new MusicStreamEvent
            {
                EventType = eventType,
                Data = data,
                JsonData = json
            };
        }

        internal static List<MusicMultipartPart> ParseMultipartMixed(byte[] body, string boundary)
        {
            var parts = new List<MusicMultipartPart>();
            var delimiter = Encoding.ASCII.GetBytes($"--{boundary}");
            var headerSeparatorCrLf = "\r\n\r\n"u8.ToArray();
            var headerSeparatorLf = "\n\n"u8.ToArray();

            var positions = new List<int>();
            var searchFrom = 0;
            while (searchFrom <= body.Length - delimiter.Length)
            {
                var idx = IndexOfBytes(body, delimiter, searchFrom);
                if (idx < 0)
                {
                    break;
                }

                positions.Add(idx);
                searchFrom = idx + delimiter.Length;
            }

            for (var i = 0; i < positions.Count - 1; i++)
            {
                var start = positions[i] + delimiter.Length;
                if (start + 1 < body.Length && body[start] == (byte)'-' && body[start + 1] == (byte)'-')
                {
                    break;
                }

                if (start + 1 < body.Length && body[start] == (byte)'\r' && body[start + 1] == (byte)'\n')
                {
                    start += 2;
                }
                else if (start < body.Length && body[start] == (byte)'\n')
                {
                    start += 1;
                }

                var end = positions[i + 1];
                if (end >= 2 && body[end - 2] == (byte)'\r' && body[end - 1] == (byte)'\n')
                {
                    end -= 2;
                }
                else if (end >= 1 && body[end - 1] == (byte)'\n')
                {
                    end -= 1;
                }

                if (end <= start)
                {
                    continue;
                }

                var segment = body.AsSpan(start, end - start);
                var sepIdx = IndexOfBytes(segment, headerSeparatorCrLf);
                var sepLen = 4;
                if (sepIdx < 0)
                {
                    sepIdx = IndexOfBytes(segment, headerSeparatorLf);
                    sepLen = 2;
                }

                if (sepIdx < 0)
                {
                    parts.Add(new MusicMultipartPart { Content = segment.ToArray() });
                    continue;
                }

                var headerText = Encoding.ASCII.GetString(segment[..sepIdx]);
                var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var rawLine in headerText.Split('\n'))
                {
                    var line = rawLine.Trim('\r', ' ');
                    var colon = line.IndexOf(':');
                    if (colon > 0)
                    {
                        headers[line[..colon].Trim()] = line[(colon + 1)..].Trim();
                    }
                }

                headers.TryGetValue("Content-Type", out var contentType);
                var payloadBytes = segment[(sepIdx + sepLen)..].ToArray();
                parts.Add(new MusicMultipartPart
                {
                    ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Split(';')[0].Trim(),
                    Headers = headers,
                    Content = payloadBytes
                });
            }

            return parts;
        }

        private static int IndexOfBytes(byte[] haystack, byte[] needle, int startIndex)
        {
            var span = haystack.AsSpan(startIndex);
            var relative = IndexOfBytes(span, needle);
            return relative < 0 ? -1 : startIndex + relative;
        }

        private static int IndexOfBytes(ReadOnlySpan<byte> haystack, ReadOnlySpan<byte> needle)
            => haystack.IndexOf(needle);
    }
}
