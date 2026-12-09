// Licensed under the MIT License. See LICENSE in the project root for license information.

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.WebSockets;
using System.Security.Authentication;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Proxy
{
    public static class EndpointRouteBuilder
    {
        private const int WebSocketBufferSize = 16384;
        private static readonly TimeSpan CloseHandshakeTimeout = TimeSpan.FromSeconds(5);

        // Copied from https://github.com/microsoft/reverse-proxy/blob/51d797986b1fea03500a1ad173d13a1176fb5552/src/ReverseProxy/Forwarder/RequestUtilities.cs#L61-L83
        private static readonly HashSet<string> excludedHeaders = new(StringComparer.OrdinalIgnoreCase)
        {
            "xi-api-key",
            HeaderNames.Authorization,
            HeaderNames.Connection,
            HeaderNames.TransferEncoding,
            HeaderNames.KeepAlive,
            HeaderNames.Upgrade,
            HeaderNames.Host,
            HeaderNames.SecWebSocketKey,
            HeaderNames.SecWebSocketVersion,
            HeaderNames.SecWebSocketExtensions,
            HeaderNames.SecWebSocketProtocol,
            HeaderNames.SecWebSocketAccept,
            "Proxy-Connection",
            "Proxy-Authenticate",
            "Proxy-Authentication-Info",
            "Proxy-Authorization",
            "Proxy-Features",
            "Proxy-Instruction",
            "Security-Scheme",
            "ALPN",
            "Close",
            "Set-Cookie",
            HeaderNames.TE,
#if NET
            HeaderNames.AltSvc,
#else
            "Alt-Svc",
#endif
        };

        /// <summary>
        /// Maps the <see cref="ElevenLabsClient"/> endpoints.
        /// </summary>
        /// <param name="endpoints"><see cref="IEndpointRouteBuilder"/>.</param>
        /// <param name="client"><see cref="ElevenLabsClient"/>.</param>
        /// <param name="authenticationFilter"><see cref="IAuthenticationFilter"/>.</param>
        /// <param name="routePrefix">Optional, custom route prefix. i.e. '/elevenlabs'.</param>
        public static void MapElevenLabsEndpoints(this IEndpointRouteBuilder endpoints, ElevenLabsClient client, IAuthenticationFilter authenticationFilter, string routePrefix = "")
        {
            endpoints.Map($"{routePrefix}/{{version}}/{{**endpoint}}", HandleRequest);
            return;

            async Task HandleRequest(HttpContext httpContext, string version, string endpoint)
            {
                try
                {
                    await authenticationFilter.ValidateAuthenticationAsync(httpContext.Request.Headers).ConfigureAwait(false);

                    if (httpContext.WebSockets.IsWebSocketRequest)
                    {
                        await HandleWebSocketRequestAsync(httpContext, client, version, endpoint).ConfigureAwait(false);
                        return;
                    }

                    var method = new HttpMethod(httpContext.Request.Method);
                    var originalQuery = QueryHelpers.ParseQuery(httpContext.Request.QueryString.Value ?? "");
                    var modifiedQuery = new Dictionary<string, string>(originalQuery.Count);

                    foreach (var pair in originalQuery)
                    {
                        modifiedQuery[pair.Key] = pair.Value.FirstOrDefault();
                    }

                    var uri = new Uri(string.Format(
                        client.Settings.BaseRequestUrlFormat,
                        version,
                        QueryHelpers.AddQueryString(endpoint, modifiedQuery)
                    ));

                    using var request = new HttpRequestMessage(method, uri);
                    request.Content = new StreamContent(httpContext.Request.Body);

                    foreach (var (key, value) in httpContext.Request.Headers)
                    {
                        if (excludedHeaders.Contains(key) ||
                            string.Equals(key, HeaderNames.ContentType, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(key, HeaderNames.ContentLength, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        request.Headers.TryAddWithoutValidation(key, [.. value]);
                    }

                    if (httpContext.Request.ContentType != null)
                    {
                        request.Content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse(httpContext.Request.ContentType);
                    }

                    var proxyResponse = await client.Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, httpContext.RequestAborted).ConfigureAwait(false);
                    httpContext.Response.StatusCode = (int)proxyResponse.StatusCode;
                    httpContext.Response.ContentLength = proxyResponse.Content.Headers.ContentLength;
                    httpContext.Response.ContentType = proxyResponse.Content.Headers.ContentType?.ToString();

                    foreach (var (key, value) in proxyResponse.Headers)
                    {
                        if (excludedHeaders.Contains(key)) { continue; }
                        httpContext.Response.Headers[key] = value.ToArray();
                    }

                    foreach (var (key, value) in proxyResponse.Content.Headers)
                    {
                        if (excludedHeaders.Contains(key)) { continue; }
                        httpContext.Response.Headers[key] = value.ToArray();
                    }

                    const string streamingContent = "text/event-stream";

                    if (httpContext.Response.ContentType != null &&
                        httpContext.Response.ContentType.Equals(streamingContent, StringComparison.OrdinalIgnoreCase))
                    {
                        var stream = await proxyResponse.Content.ReadAsStreamAsync().ConfigureAwait(false);
                        await WriteServerStreamEventsAsync(httpContext, stream).ConfigureAwait(false);
                    }
                    else
                    {
                        await proxyResponse.Content.CopyToAsync(httpContext.Response.Body, httpContext.RequestAborted).ConfigureAwait(false);
                    }
                }
                catch (AuthenticationException authenticationException)
                {
                    Console.WriteLine($"{nameof(AuthenticationException)}: {authenticationException.Message}");
                    httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await httpContext.Response.WriteAsync(authenticationException.Message).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (httpContext.RequestAborted.IsCancellationRequested)
                {
                    // Client disconnected before request completion.
                }
                catch (WebSocketException webEx)
                {
                    Console.WriteLine($"{nameof(WebSocketException)} [{webEx.WebSocketErrorCode}] {webEx.Message}");
                    if (!httpContext.Response.HasStarted)
                    {
                        httpContext.Response.StatusCode = StatusCodes.Status502BadGateway;
                        httpContext.Response.ContentType = "application/json";
                        var response = JsonSerializer.Serialize(new { error = new { webEx.Message, webEx.WebSocketErrorCode } });
                        await httpContext.Response.WriteAsync(response).ConfigureAwait(false);
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine($"{nameof(Exception)}: {e.Message}");
                    if (httpContext.Response.HasStarted) { throw; }
                    httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
                    var response = JsonSerializer.Serialize(new { error = new { e.Message, e.StackTrace } });
                    await httpContext.Response.WriteAsync(response).ConfigureAwait(false);
                }

                static async Task WriteServerStreamEventsAsync(HttpContext httpContext, Stream contentStream)
                {
                    var responseStream = httpContext.Response.Body;
                    await contentStream.CopyToAsync(responseStream, httpContext.RequestAborted).ConfigureAwait(false);
                    await responseStream.FlushAsync(httpContext.RequestAborted).ConfigureAwait(false);
                }
            }
        }

        private static async Task HandleWebSocketRequestAsync(HttpContext httpContext, ElevenLabsClient client, string version, string endpoint)
        {
            var upstreamUri = new Uri(string.Format(
                client.Settings.BaseWebSocketUrlFormat,
                version,
                $"{endpoint}{httpContext.Request.QueryString}"));

            using var upstreamWebSocket = new ClientWebSocket();
            upstreamWebSocket.Options.SetRequestHeader("xi-api-key", client.ElevenLabsAuthentication.ApiKey);

            foreach (var (key, value) in httpContext.Request.Headers)
            {
                if (excludedHeaders.Contains(key) ||
                    string.Equals(key, HeaderNames.ContentType, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(key, HeaderNames.ContentLength, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                try
                {
                    upstreamWebSocket.Options.SetRequestHeader(key, value.ToString());
                }
                catch (ArgumentException)
                {
                    // Skip headers that ClientWebSocket restricts from being manually set.
                }
            }

            foreach (var subProtocol in httpContext.WebSockets.WebSocketRequestedProtocols)
            {
                upstreamWebSocket.Options.AddSubProtocol(subProtocol);
            }

            await upstreamWebSocket.ConnectAsync(upstreamUri, httpContext.RequestAborted).ConfigureAwait(false);

            using var downstreamWebSocket = await httpContext.WebSockets
                .AcceptWebSocketAsync(upstreamWebSocket.SubProtocol)
                .ConfigureAwait(false);

            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(httpContext.RequestAborted);
            var clientToUpstream = PumpWebSocketAsync(downstreamWebSocket, upstreamWebSocket, linkedCts);
            var upstreamToClient = PumpWebSocketAsync(upstreamWebSocket, downstreamWebSocket, linkedCts);

            await Task.WhenAll(clientToUpstream, upstreamToClient).ConfigureAwait(false);
        }

        private static async Task PumpWebSocketAsync(WebSocket source, WebSocket destination, CancellationTokenSource linkedCts)
        {
            var buffer = ArrayPool<byte>.Shared.Rent(WebSocketBufferSize);

            try
            {
                var cancellationToken = linkedCts.Token;

                while (source.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
                {
                    var result = await source.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken).ConfigureAwait(false);

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        var closeStatus = result.CloseStatus ?? WebSocketCloseStatus.NormalClosure;
                        var closeDescription = closeStatus == WebSocketCloseStatus.Empty
                            ? null
                            : result.CloseStatusDescription;

                        if (destination.State is WebSocketState.Open or WebSocketState.CloseReceived)
                        {
                            try
                            {
                                await destination.CloseOutputAsync(closeStatus, closeDescription, CancellationToken.None).ConfigureAwait(false);
                            }
                            catch (Exception ex) when (ex is WebSocketException or ObjectDisposedException or InvalidOperationException)
                            {
                                // Destination closed concurrently.
                            }
                        }

                        linkedCts.CancelAfter(CloseHandshakeTimeout);
                        return;
                    }

                    if (destination.State != WebSocketState.Open)
                    {
                        return;
                    }

                    await destination.SendAsync(
                        new ArraySegment<byte>(buffer, 0, result.Count),
                        result.MessageType,
                        result.EndOfMessage,
                        cancellationToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                // Expected when peer disconnects or close handshake times out.
            }
            catch (WebSocketException)
            {
                // Abrupt disconnect on either side; cancel the reverse pump so no socket or task hangs.
                try
                {
                    linkedCts.Cancel();
                }
                catch (ObjectDisposedException)
                {
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }
    }
}
