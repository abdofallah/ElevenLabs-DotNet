// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Buffers;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Extensions
{
    internal static class AudioStreamExtensions
    {
        private const string HistoryItemIdHeader = "history-item-id";
        private const string SseDataPrefix = "data: ";
        private const string SseDoneMarker = "[DONE]";

        /// <summary>
        /// Extracts the <c>history-item-id</c> header from an HTTP response if present.
        /// </summary>
        internal static string GetHistoryItemId(this HttpResponseMessage response)
            => response.Headers.TryGetValues(HistoryItemIdHeader, out var values)
                ? values.FirstOrDefault()
                : null;

        /// <summary>
        /// Reads a binary audio response stream using pooled buffers, optionally invoking a callback
        /// for each chunk received, and returns the complete accumulated audio bytes.
        /// </summary>
        internal static async Task<ReadOnlyMemory<byte>> ReadAudioStreamAsync(
            this HttpResponseMessage response,
            Func<ReadOnlyMemory<byte>, Task> onChunkAsync = null,
            CancellationToken cancellationToken = default)
        {
            var totalBytesRead = 0;
            var buffer = ArrayPool<byte>.Shared.Rent(8192);

            try
            {
                await using var audioDataStream = new MemoryStream();
                await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                int bytesRead;

                while ((bytesRead = await responseStream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
                {
                    var readBuffer = ArrayPool<byte>.Shared.Rent(bytesRead);
                    try
                    {
                        Array.Copy(buffer, readBuffer, bytesRead);
                        var readMemory = new ReadOnlyMemory<byte>(readBuffer, 0, bytesRead);
                        await audioDataStream.WriteAsync(readMemory, cancellationToken).ConfigureAwait(false);

                        if (onChunkAsync != null)
                        {
                            try
                            {
                                await onChunkAsync(readMemory).ConfigureAwait(false);
                            }
                            catch (Exception e)
                            {
                                Console.WriteLine(e);
                            }
                        }

                        totalBytesRead += bytesRead;
                    }
                    finally
                    {
                        ArrayPool<byte>.Shared.Return(readBuffer);
                    }
                }

                return new ReadOnlyMemory<byte>(audioDataStream.GetBuffer(), 0, totalBytesRead);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }

        /// <summary>
        /// Reads a newline-delimited JSON or SSE-formatted timestamped response stream,
        /// deserializing each non-empty payload into <typeparamref name="TChunk"/> and invoking <paramref name="onChunkAsync"/>.
        /// </summary>
        internal static async Task ReadTimestampedStreamAsync<TChunk>(
            this HttpResponseMessage response,
            Func<TChunk, Task> onChunkAsync,
            CancellationToken cancellationToken = default)
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var reader = new StreamReader(stream);

            while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
            {
                if (line.StartsWith(SseDataPrefix, StringComparison.Ordinal))
                {
                    line = line[SseDataPrefix.Length..];
                }

                if (line == SseDoneMarker)
                {
                    break;
                }

                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                var chunk = JsonSerializer.Deserialize<TChunk>(line, ElevenLabsClient.JsonSerializationOptions);

                if (chunk != null)
                {
                    await onChunkAsync(chunk).ConfigureAwait(false);
                }
            }
        }
    }
}
