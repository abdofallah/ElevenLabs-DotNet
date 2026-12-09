// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Tests.Companion
{
    internal sealed class RecordedRequest
    {
        public HttpMethod Method { get; init; } = HttpMethod.Get;

        public Uri? RequestUri { get; init; }

        public string? ContentType { get; init; }

        public string? Body { get; init; }

        public Dictionary<string, IEnumerable<string>> Headers { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    }

    internal sealed class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder;

        public MockHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        {
            this.responder = responder;
        }

        public List<RecordedRequest> Requests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string? body = null;
            if (request.Content != null)
            {
                body = await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            }

            var headers = new Dictionary<string, IEnumerable<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var h in request.Headers)
            {
                headers[h.Key] = h.Value;
            }

            Requests.Add(new RecordedRequest
            {
                Method = request.Method,
                RequestUri = request.RequestUri,
                ContentType = request.Content?.Headers.ContentType?.ToString(),
                Body = body,
                Headers = headers
            });

            return await responder(request, cancellationToken).ConfigureAwait(false);
        }

        public static HttpResponseMessage JsonResponse(string json, HttpStatusCode statusCode = HttpStatusCode.OK)
            => new(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
    }
}
