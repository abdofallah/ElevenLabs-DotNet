// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Proxy;
using ElevenLabs.SpeechToText;
using ElevenLabs.TextToSpeech;
using ElevenLabs.Voices;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.WebSockets;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Tests
{
    internal class TestFixture_000_Proxy : AbstractTestFixture
    {
        private const string UpstreamServerApiKey = "upstream-server-api-key";

        private sealed class TestWebSocketAuthFilter : AbstractAuthenticationFilter
        {
            public override Task ValidateAuthenticationAsync(IHeaderDictionary request)
            {
                if (!request["xi-api-key"].ToString().Contains(TestUserToken))
                {
                    throw new AuthenticationException("User is not authorized");
                }

                return Task.CompletedTask;
            }
        }

        private sealed class ProxyWebSocketHarness : IAsyncDisposable
        {
            public WebApplication UpstreamApp { get; }
            public WebApplication ProxyApp { get; }
            public string UpstreamAddress { get; }
            public string ProxyAddress { get; }
            public ElevenLabsClient UpstreamClient { get; }

            public int UpstreamConnectionCount;
            public string LastUpstreamPath;
            public string LastUpstreamQueryString;
            public Dictionary<string, string> LastUpstreamHeaders = new(StringComparer.OrdinalIgnoreCase);
            public List<(WebSocketMessageType Type, bool EndOfMessage, byte[] Payload)> ReceivedFrames = new();
            public WebSocketCloseStatus? LastClientCloseStatus;
            public string LastClientCloseDescription;

            private ProxyWebSocketHarness(
                WebApplication upstreamApp,
                WebApplication proxyApp,
                string upstreamAddress,
                string proxyAddress,
                ElevenLabsClient upstreamClient)
            {
                UpstreamApp = upstreamApp;
                ProxyApp = proxyApp;
                UpstreamAddress = upstreamAddress;
                ProxyAddress = proxyAddress;
                UpstreamClient = upstreamClient;
            }

            public static async Task<ProxyWebSocketHarness> StartAsync()
            {
                ProxyWebSocketHarness harness = null;

                var upstreamBuilder = WebApplication.CreateBuilder();
                upstreamBuilder.WebHost.UseUrls("http://127.0.0.1:0");
                var upstreamApp = upstreamBuilder.Build();
                upstreamApp.UseWebSockets();

                upstreamApp.Map("/{**path}", async context =>
                {
                    Interlocked.Increment(ref harness.UpstreamConnectionCount);
                    harness.LastUpstreamPath = context.Request.Path.Value;
                    harness.LastUpstreamQueryString = context.Request.QueryString.Value;
                    harness.LastUpstreamHeaders = context.Request.Headers.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value.ToString(),
                        StringComparer.OrdinalIgnoreCase);

                    if (context.Request.Path.Value == "/v1/fail-upstream")
                    {
                        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                        await context.Response.WriteAsync("Upstream unavailable");
                        return;
                    }

                    if (!context.WebSockets.IsWebSocketRequest)
                    {
                        context.Response.StatusCode = StatusCodes.Status400BadRequest;
                        return;
                    }

                    using var ws = await context.WebSockets.AcceptWebSocketAsync();

                    if (context.Request.Path.Value == "/v1/close-from-upstream")
                    {
                        var hello = Encoding.UTF8.GetBytes("hello-before-close");
                        await ws.SendAsync(hello, WebSocketMessageType.Text, true, context.RequestAborted);
                        await ws.CloseAsync(WebSocketCloseStatus.PolicyViolation, "upstream-policy-close", context.RequestAborted);
                        return;
                    }

                    if (context.Request.Path.Value == "/v1/speech-to-text/realtime" &&
                        !context.Request.Query.ContainsKey("echo_only"))
                    {
                        var sessionStarted = Encoding.UTF8.GetBytes("{\"message_type\":\"session_started\",\"session_id\":\"test-session\"}");
                        await ws.SendAsync(sessionStarted, WebSocketMessageType.Text, true, context.RequestAborted);
                    }
                    else if (context.Request.Path.Value != null &&
                             context.Request.Path.Value.StartsWith("/v1/text-to-speech/", StringComparison.Ordinal) &&
                             context.Request.Path.Value.EndsWith("/stream-input", StringComparison.Ordinal))
                    {
                        var initPayload = Encoding.UTF8.GetBytes("null");
                        await ws.SendAsync(initPayload, WebSocketMessageType.Text, true, context.RequestAborted);
                    }

                    var buffer = new byte[16384];
                    while (ws.State == WebSocketState.Open && !context.RequestAborted.IsCancellationRequested)
                    {
                        var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), context.RequestAborted);
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            harness.LastClientCloseStatus = result.CloseStatus;
                            harness.LastClientCloseDescription = result.CloseStatusDescription;
                            await ws.CloseAsync(
                                result.CloseStatus ?? WebSocketCloseStatus.NormalClosure,
                                result.CloseStatusDescription,
                                CancellationToken.None);
                            break;
                        }

                        var copy = new byte[result.Count];
                        Buffer.BlockCopy(buffer, 0, copy, 0, result.Count);
                        harness.ReceivedFrames.Add((result.MessageType, result.EndOfMessage, copy));

                        await ws.SendAsync(
                            new ArraySegment<byte>(copy),
                            result.MessageType,
                            result.EndOfMessage,
                            context.RequestAborted);
                    }
                });

                await upstreamApp.StartAsync();
                var upstreamAddress = upstreamApp.Services
                    .GetRequiredService<IServer>()
                    .Features.Get<IServerAddressesFeature>()!
                    .Addresses.First();

                var upstreamSettings = new ElevenLabsClientSettings(upstreamAddress);
                var upstreamAuth = new ElevenLabsAuthentication(UpstreamServerApiKey);
                var upstreamClient = new ElevenLabsClient(upstreamAuth, upstreamSettings);

                var proxyApp = ElevenLabsProxy.CreateWebApplication<TestWebSocketAuthFilter>(
                    ["--urls", "http://127.0.0.1:0"],
                    upstreamClient);

                await proxyApp.StartAsync();
                var proxyAddress = proxyApp.Services
                    .GetRequiredService<IServer>()
                    .Features.Get<IServerAddressesFeature>()!
                    .Addresses.First();

                harness = new ProxyWebSocketHarness(upstreamApp, proxyApp, upstreamAddress, proxyAddress, upstreamClient);
                return harness;
            }

            public async ValueTask DisposeAsync()
            {
                await ProxyApp.StopAsync();
                await ProxyApp.DisposeAsync();
                await UpstreamApp.StopAsync();
                await UpstreamApp.DisposeAsync();
                UpstreamClient.Dispose();
            }
        }

        [Test]
        public async Task Test_01_Health()
        {
            using var response = await HttpClient.GetAsync("/health");
            var responseAsString = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"[{response.StatusCode}] {responseAsString}");
            Assert.IsTrue(HttpStatusCode.OK == response.StatusCode);
        }

        [Test]
        public async Task Test_02_Client_Authenticated()
        {
            var voices = await ElevenLabsClient.VoicesEndpoint.GetAllVoicesAsync();
            Assert.IsNotNull(voices);
            Assert.IsNotEmpty(voices);

            foreach (var model in voices)
            {
                Console.WriteLine(model);
            }
        }

        [Test]
        public async Task Test_03_Client_Unauthenticated()
        {
            var webApplicationFactory = new TestProxyFactory();
            var httpClient = webApplicationFactory.CreateClient();
            var settings = new ElevenLabsClientSettings(domain: "localhost:7096");
            var auth = new ElevenLabsAuthentication("invalid-token");
            var elevenLabsClient = new ElevenLabsClient(auth, settings, httpClient);

            try
            {
                await elevenLabsClient.VoicesEndpoint.GetAllVoicesAsync();
            }
            catch (HttpRequestException httpRequestException)
            {
                // System.Net.Http.HttpRequestException : GetModelsAsync Failed! HTTP status code: Unauthorized | Response body: User is not authorized
                Assert.IsTrue(httpRequestException.StatusCode == HttpStatusCode.Unauthorized);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
        }

        [Test]
        public void Test_04_ClientSettings_WebSocketUrlFormat()
        {
            var defaultSettings = new ElevenLabsClientSettings();
            Assert.AreEqual("wss://api.elevenlabs.io/{0}/{1}", defaultSettings.BaseWebSocketUrlFormat);

            var httpsSettings = new ElevenLabsClientSettings("https://proxy.example.com");
            Assert.AreEqual("https://proxy.example.com/{0}/{1}", httpsSettings.BaseRequestUrlFormat);
            Assert.AreEqual("wss://proxy.example.com/{0}/{1}", httpsSettings.BaseWebSocketUrlFormat);

            var httpSettings = new ElevenLabsClientSettings("http://localhost:5000");
            Assert.AreEqual("http://localhost:5000/{0}/{1}", httpSettings.BaseRequestUrlFormat);
            Assert.AreEqual("ws://localhost:5000/{0}/{1}", httpSettings.BaseWebSocketUrlFormat);

            var noSchemeSettings = new ElevenLabsClientSettings("proxy.example.com");
            Assert.AreEqual("https://proxy.example.com/{0}/{1}", noSchemeSettings.BaseRequestUrlFormat);
            Assert.AreEqual("wss://proxy.example.com/{0}/{1}", noSchemeSettings.BaseWebSocketUrlFormat);

            var trailingSlashSettings = new ElevenLabsClientSettings("https://proxy.example.com/");
            Assert.AreEqual("wss://proxy.example.com/{0}/{1}", trailingSlashSettings.BaseWebSocketUrlFormat);
        }

        [Test]
        public async Task Test_05_WebSocket_Unauthenticated_Returns401_WithoutUpstreamConnection()
        {
            await using var harness = await ProxyWebSocketHarness.StartAsync();
            using var ws = new ClientWebSocket();
            ws.Options.CollectHttpResponseDetails = true;
            ws.Options.SetRequestHeader("xi-api-key", "invalid-token");

            var wsUri = new Uri(harness.ProxyAddress.Replace("http://", "ws://") + "/v1/speech-to-text/realtime");

            var ex = Assert.ThrowsAsync<WebSocketException>(async () =>
                await ws.ConnectAsync(wsUri, CancellationToken.None));

            Assert.IsNotNull(ex);
            Assert.AreEqual(HttpStatusCode.Unauthorized, ws.HttpStatusCode);
            Assert.AreEqual(0, harness.UpstreamConnectionCount);
        }

        [Test]
        public async Task Test_06_WebSocket_SpeechToText_Authenticated_Tunneling()
        {
            await using var harness = await ProxyWebSocketHarness.StartAsync();
            var settings = new ElevenLabsClientSettings(harness.ProxyAddress);
            var auth = new ElevenLabsAuthentication(TestUserToken);
            using var client = new ElevenLabsClient(auth, settings);

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            using var session = await client.SpeechToTextEndpoint.CreateSpeechToTextSessionAsync(
                new SpeechToTextSessionConfiguration
                {
                    ModelId = "scribe_v1",
                    LanguageCode = "en"
                },
                cts.Token);

            Assert.IsNotNull(session);
            Assert.AreEqual(1, harness.UpstreamConnectionCount);
            Assert.AreEqual("/v1/speech-to-text/realtime", harness.LastUpstreamPath);
            Assert.IsTrue(harness.LastUpstreamQueryString.Contains("model_id=scribe_v1"));
            Assert.IsTrue(harness.LastUpstreamQueryString.Contains("language_code=en"));
            Assert.AreEqual(UpstreamServerApiKey, harness.LastUpstreamHeaders["xi-api-key"]);
            Assert.AreNotEqual(TestUserToken, harness.LastUpstreamHeaders["xi-api-key"]);
        }

        [Test]
        public async Task Test_07_WebSocket_TextToSpeech_Authenticated_Tunneling()
        {
            await using var harness = await ProxyWebSocketHarness.StartAsync();
            var settings = new ElevenLabsClientSettings(harness.ProxyAddress);
            var auth = new ElevenLabsAuthentication(TestUserToken);
            using var client = new ElevenLabsClient(auth, settings);

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            using var session = await client.TextToSpeechEndpoint.CreateTextToSpeechSessionAsync(
                new TextToSpeechSessionConfiguration
                {
                    Voice = new Voice("test-voice-id", "Test Voice")
                },
                cts.Token);

            Assert.IsNotNull(session);
            Assert.AreEqual(1, harness.UpstreamConnectionCount);
            Assert.AreEqual("/v1/text-to-speech/test-voice-id/stream-input", harness.LastUpstreamPath);
            Assert.AreEqual(UpstreamServerApiKey, harness.LastUpstreamHeaders["xi-api-key"]);
            Assert.AreNotEqual(TestUserToken, harness.LastUpstreamHeaders["xi-api-key"]);
        }

        [Test]
        public async Task Test_08_WebSocket_BidirectionalFrames_Headers_And_ClientInitiatedClose()
        {
            await using var harness = await ProxyWebSocketHarness.StartAsync();
            using var ws = new ClientWebSocket();
            ws.Options.SetRequestHeader("xi-api-key", TestUserToken);
            ws.Options.SetRequestHeader("X-Custom-Header", "custom-value");

            var wsUri = new Uri(harness.ProxyAddress.Replace("http://", "ws://") + "/v1/speech-to-text/realtime?echo_only=true&foo=bar");
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await ws.ConnectAsync(wsUri, cts.Token);

            Assert.AreEqual(UpstreamServerApiKey, harness.LastUpstreamHeaders["xi-api-key"]);
            Assert.AreEqual("custom-value", harness.LastUpstreamHeaders["X-Custom-Header"]);
            Assert.AreEqual("?echo_only=true&foo=bar", harness.LastUpstreamQueryString);

            // Fragmented text message (EndOfMessage = false, then true)
            var part1 = Encoding.UTF8.GetBytes("hello ");
            var part2 = Encoding.UTF8.GetBytes("world");
            await ws.SendAsync(part1, WebSocketMessageType.Text, false, cts.Token);
            await ws.SendAsync(part2, WebSocketMessageType.Text, true, cts.Token);

            var recvBuffer = new byte[1024];
            var r1 = await ws.ReceiveAsync(recvBuffer, cts.Token);
            Assert.AreEqual(WebSocketMessageType.Text, r1.MessageType);
            Assert.IsFalse(r1.EndOfMessage);
            Assert.AreEqual("hello ", Encoding.UTF8.GetString(recvBuffer, 0, r1.Count));

            var r2 = await ws.ReceiveAsync(recvBuffer, cts.Token);
            Assert.AreEqual(WebSocketMessageType.Text, r2.MessageType);
            Assert.IsTrue(r2.EndOfMessage);
            Assert.AreEqual("world", Encoding.UTF8.GetString(recvBuffer, 0, r2.Count));

            // Binary frame
            var binaryPayload = new byte[] { 0x01, 0x02, 0x03, 0xFE, 0xFF };
            await ws.SendAsync(binaryPayload, WebSocketMessageType.Binary, true, cts.Token);
            var r3 = await ws.ReceiveAsync(recvBuffer, cts.Token);
            Assert.AreEqual(WebSocketMessageType.Binary, r3.MessageType);
            Assert.IsTrue(r3.EndOfMessage);
            Assert.AreEqual(binaryPayload, recvBuffer[..r3.Count]);

            // Client-initiated graceful close
            await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "client-done", cts.Token);
            Assert.AreEqual(WebSocketState.Closed, ws.State);
            Assert.AreEqual(WebSocketCloseStatus.NormalClosure, harness.LastClientCloseStatus);
            Assert.AreEqual("client-done", harness.LastClientCloseDescription);
        }

        [Test]
        public async Task Test_09_WebSocket_UpstreamInitiatedClose_PropagatesStatus()
        {
            await using var harness = await ProxyWebSocketHarness.StartAsync();
            using var ws = new ClientWebSocket();
            ws.Options.SetRequestHeader("xi-api-key", TestUserToken);

            var wsUri = new Uri(harness.ProxyAddress.Replace("http://", "ws://") + "/v1/close-from-upstream");
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await ws.ConnectAsync(wsUri, cts.Token);

            var recvBuffer = new byte[1024];
            var msgResult = await ws.ReceiveAsync(recvBuffer, cts.Token);
            Assert.AreEqual(WebSocketMessageType.Text, msgResult.MessageType);
            Assert.AreEqual("hello-before-close", Encoding.UTF8.GetString(recvBuffer, 0, msgResult.Count));

            var closeResult = await ws.ReceiveAsync(recvBuffer, cts.Token);
            Assert.AreEqual(WebSocketMessageType.Close, closeResult.MessageType);
            Assert.AreEqual(WebSocketCloseStatus.PolicyViolation, closeResult.CloseStatus);
            Assert.AreEqual("upstream-policy-close", closeResult.CloseStatusDescription);

            await ws.CloseOutputAsync(WebSocketCloseStatus.PolicyViolation, "ack", cts.Token);
            Assert.AreEqual(WebSocketState.Closed, ws.State);
        }

        [Test]
        public async Task Test_10_WebSocket_UpstreamFailure_Returns502()
        {
            await using var harness = await ProxyWebSocketHarness.StartAsync();
            using var ws = new ClientWebSocket();
            ws.Options.CollectHttpResponseDetails = true;
            ws.Options.SetRequestHeader("xi-api-key", TestUserToken);

            var wsUri = new Uri(harness.ProxyAddress.Replace("http://", "ws://") + "/v1/fail-upstream");

            var ex = Assert.ThrowsAsync<WebSocketException>(async () =>
                await ws.ConnectAsync(wsUri, CancellationToken.None));

            Assert.IsNotNull(ex);
            Assert.AreEqual(HttpStatusCode.BadGateway, ws.HttpStatusCode);
            Assert.AreEqual(1, harness.UpstreamConnectionCount);
        }
    }
}