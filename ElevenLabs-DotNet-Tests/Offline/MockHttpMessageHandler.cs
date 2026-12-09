// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Tests.Offline
{
    internal sealed class CapturedHttpRequest
    {
        public HttpMethod Method { get; init; }

        public Uri RequestUri { get; init; }

        public string AbsolutePath => RequestUri?.AbsolutePath ?? string.Empty;

        public string QueryString => RequestUri?.Query ?? string.Empty;

        public IReadOnlyDictionary<string, string> QueryParameters { get; init; }

        public IReadOnlyDictionary<string, IReadOnlyList<string>> Headers { get; init; }

        public string ContentType { get; init; }

        public string Body { get; init; }
    }

    internal sealed class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly ConcurrentQueue<CapturedHttpRequest> requests = new();
        private readonly List<(Func<CapturedHttpRequest, bool> Predicate, Func<CapturedHttpRequest, HttpResponseMessage> Responder)> routes = new();
        private Func<CapturedHttpRequest, HttpResponseMessage> fallbackResponder;

        public IReadOnlyList<CapturedHttpRequest> Requests => requests.ToArray();

        public void ClearRequests()
        {
            while (requests.TryDequeue(out _))
            {
            }
        }

        public void OnRequest(Func<CapturedHttpRequest, bool> predicate, Func<CapturedHttpRequest, HttpResponseMessage> responder)
        {
            routes.Add((predicate, responder));
        }

        public void On(HttpMethod method, string exactPath, Func<CapturedHttpRequest, HttpResponseMessage> responder)
        {
            OnRequest(
                req => req.Method == method && string.Equals(req.AbsolutePath, exactPath, StringComparison.Ordinal),
                responder);
        }

        public void OnJson(HttpMethod method, string exactPath, string json, HttpStatusCode statusCode = HttpStatusCode.OK, IReadOnlyDictionary<string, string> headers = null)
        {
            On(method, exactPath, _ => CreateJsonResponse(json, statusCode, headers));
        }

        public void OnBinary(HttpMethod method, string exactPath, byte[] bytes, string mediaType = "audio/mpeg", HttpStatusCode statusCode = HttpStatusCode.OK, IReadOnlyDictionary<string, string> headers = null)
        {
            On(method, exactPath, _ => CreateBinaryResponse(bytes, mediaType, statusCode, headers));
        }

        public void OnText(HttpMethod method, string exactPath, string text, string mediaType = "text/plain", HttpStatusCode statusCode = HttpStatusCode.OK, IReadOnlyDictionary<string, string> headers = null)
        {
            On(method, exactPath, _ => CreateTextResponse(text, mediaType, statusCode, headers));
        }

        public void OnSse(HttpMethod method, string exactPath, string ssePayload, HttpStatusCode statusCode = HttpStatusCode.OK, IReadOnlyDictionary<string, string> headers = null)
        {
            On(method, exactPath, _ => CreateTextResponse(ssePayload, "text/event-stream", statusCode, headers));
        }

        public void SetFallback(Func<CapturedHttpRequest, HttpResponseMessage> responder)
        {
            fallbackResponder = responder;
        }

        public static HttpResponseMessage CreateJsonResponse(string json, HttpStatusCode statusCode = HttpStatusCode.OK, IReadOnlyDictionary<string, string> headers = null)
        {
            var response = new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            ApplyHeaders(response, headers);
            return response;
        }

        public static HttpResponseMessage CreateBinaryResponse(byte[] bytes, string mediaType = "audio/mpeg", HttpStatusCode statusCode = HttpStatusCode.OK, IReadOnlyDictionary<string, string> headers = null)
        {
            var content = new ByteArrayContent(bytes);
            content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
            var response = new HttpResponseMessage(statusCode)
            {
                Content = content
            };
            ApplyHeaders(response, headers);
            return response;
        }

        public static HttpResponseMessage CreateTextResponse(string text, string mediaType = "text/plain", HttpStatusCode statusCode = HttpStatusCode.OK, IReadOnlyDictionary<string, string> headers = null)
        {
            var response = new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(text, Encoding.UTF8, mediaType)
            };
            ApplyHeaders(response, headers);
            return response;
        }

        private static void ApplyHeaders(HttpResponseMessage response, IReadOnlyDictionary<string, string> headers)
        {
            if (headers == null)
            {
                return;
            }

            foreach (var (key, value) in headers)
            {
                response.Headers.TryAddWithoutValidation(key, value);
            }
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var headers = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);

            foreach (var header in request.Headers)
            {
                headers[header.Key] = header.Value.ToArray();
            }

            string body = null;
            string contentType = null;

            if (request.Content != null)
            {
                foreach (var header in request.Content.Headers)
                {
                    headers[header.Key] = header.Value.ToArray();
                }

                contentType = request.Content.Headers.ContentType?.ToString();
                body = await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            }

            var captured = new CapturedHttpRequest
            {
                Method = request.Method,
                RequestUri = request.RequestUri,
                QueryParameters = ParseQuery(request.RequestUri?.Query),
                Headers = headers,
                ContentType = contentType,
                Body = body
            };

            requests.Enqueue(captured);

            foreach (var (predicate, responder) in routes)
            {
                if (predicate(captured))
                {
                    return responder(captured);
                }
            }

            if (fallbackResponder != null)
            {
                return fallbackResponder(captured);
            }

            throw new InvalidOperationException($"No mock HTTP route registered for {captured.Method} {captured.RequestUri}");
        }

        private static IReadOnlyDictionary<string, string> ParseQuery(string query)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);

            if (string.IsNullOrEmpty(query))
            {
                return result;
            }

            var trimmed = query.TrimStart('?');
            if (string.IsNullOrEmpty(trimmed))
            {
                return result;
            }

            foreach (var pair in trimmed.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var idx = pair.IndexOf('=');
                if (idx >= 0)
                {
                    var key = Uri.UnescapeDataString(pair[..idx]);
                    var value = Uri.UnescapeDataString(pair[(idx + 1)..]);
                    result[key] = value;
                }
                else
                {
                    result[Uri.UnescapeDataString(pair)] = string.Empty;
                }
            }

            return result;
        }
    }
}
