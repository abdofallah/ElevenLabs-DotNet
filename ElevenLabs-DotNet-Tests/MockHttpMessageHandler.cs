// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Tests
{
    internal sealed class CapturedMultipartPart
    {
        public string Name { get; init; }
        public string FileName { get; init; }
        public string ContentType { get; init; }
        public byte[] Bytes { get; init; }
        public string StringValue => Encoding.UTF8.GetString(Bytes ?? Array.Empty<byte>());
    }

    internal sealed class CapturedHttpRequest
    {
        public HttpMethod Method { get; init; }
        public Uri RequestUri { get; init; }
        public Dictionary<string, string[]> Headers { get; init; } = new(StringComparer.OrdinalIgnoreCase);
        public string BodyString { get; init; }
        public byte[] BodyBytes { get; init; }
        public string ContentType { get; init; }
        public List<CapturedMultipartPart> MultipartParts { get; init; } = new();

        public CapturedMultipartPart GetPart(string name)
            => MultipartParts.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.Ordinal));
    }

    internal sealed class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder;

        public MockHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        {
            this.responder = responder ?? throw new ArgumentNullException(nameof(responder));
        }

        public List<CapturedHttpRequest> Requests { get; } = new();

        public CapturedHttpRequest LastRequest => Requests.LastOrDefault();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var captured = new CapturedHttpRequest
            {
                Method = request.Method,
                RequestUri = request.RequestUri,
                Headers = request.Headers.ToDictionary(h => h.Key, h => h.Value.ToArray(), StringComparer.OrdinalIgnoreCase),
                ContentType = request.Content?.Headers.ContentType?.ToString()
            };

            if (request.Content is MultipartFormDataContent multipart)
            {
                foreach (var part in multipart)
                {
                    var bytes = await part.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
                    var disposition = part.Headers.ContentDisposition;
                    captured.MultipartParts.Add(new CapturedMultipartPart
                    {
                        Name = disposition?.Name?.Trim('"'),
                        FileName = disposition?.FileName?.Trim('"'),
                        ContentType = part.Headers.ContentType?.MediaType,
                        Bytes = bytes
                    });
                }
            }
            else if (request.Content != null)
            {
                var bytes = await request.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
                captured = new CapturedHttpRequest
                {
                    Method = captured.Method,
                    RequestUri = captured.RequestUri,
                    Headers = captured.Headers,
                    ContentType = captured.ContentType,
                    BodyBytes = bytes,
                    BodyString = Encoding.UTF8.GetString(bytes)
                };
            }

            Requests.Add(captured);
            var response = await responder(request, cancellationToken).ConfigureAwait(false);
            response.RequestMessage = request;
            return response;
        }

        internal static ElevenLabsClient CreateClient(MockHttpMessageHandler handler, string apiKey = "test-api-key")
        {
            var httpClient = new HttpClient(handler);
            var auth = new ElevenLabsAuthentication(apiKey);
            return new ElevenLabsClient(auth, httpClient: httpClient);
        }

        internal static HttpResponseMessage JsonResponse(string json, HttpStatusCode statusCode = HttpStatusCode.OK, string historyItemId = null)
        {
            var response = new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

            if (!string.IsNullOrWhiteSpace(historyItemId))
            {
                response.Headers.Add("history-item-id", historyItemId);
            }

            return response;
        }

        internal static HttpResponseMessage BinaryResponse(byte[] bytes, string mediaType = "audio/mpeg", string historyItemId = null)
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(bytes)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);

            if (!string.IsNullOrWhiteSpace(historyItemId))
            {
                response.Headers.Add("history-item-id", historyItemId);
            }

            return response;
        }

        internal static HttpResponseMessage ChunkedBinaryResponse(byte[][] chunks, string mediaType = "audio/mpeg", string historyItemId = null)
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(new ChunkedReadStream(chunks))
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);

            if (!string.IsNullOrWhiteSpace(historyItemId))
            {
                response.Headers.Add("history-item-id", historyItemId);
            }

            return response;
        }

        private sealed class ChunkedReadStream : Stream
        {
            private readonly byte[][] chunks;
            private int chunkIndex;
            private int chunkOffset;

            public ChunkedReadStream(byte[][] chunks) => this.chunks = chunks;

            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

            public override int Read(byte[] buffer, int offset, int count)
            {
                while (chunkIndex < chunks.Length)
                {
                    var current = chunks[chunkIndex];
                    var remaining = current.Length - chunkOffset;

                    if (remaining <= 0)
                    {
                        chunkIndex++;
                        chunkOffset = 0;
                        continue;
                    }

                    var toCopy = Math.Min(count, remaining);
                    Array.Copy(current, chunkOffset, buffer, offset, toCopy);
                    chunkOffset += toCopy;

                    if (chunkOffset >= current.Length)
                    {
                        chunkIndex++;
                        chunkOffset = 0;
                    }

                    return toCopy;
                }

                return 0;
            }

            public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                var temp = new byte[buffer.Length];
                var read = Read(temp, 0, temp.Length);
                temp.AsSpan(0, read).CopyTo(buffer.Span);
                return ValueTask.FromResult(read);
            }

            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
    }
}
