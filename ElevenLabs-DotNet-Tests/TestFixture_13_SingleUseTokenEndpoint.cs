// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.SingleUseToken;
using NUnit.Framework;
using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace ElevenLabs.Tests
{
    internal class TestFixture_13_SingleUseTokenEndpoint
    {
        [TestCase(SingleUseTokenType.RealtimeScribe, "realtime_scribe", null, "")]
        [TestCase(SingleUseTokenType.BatchScribe, "batch_scribe", 300, "?max_session_duration_seconds=300")]
        [TestCase(SingleUseTokenType.TtsWebsocket, "tts_websocket", 600, "?max_session_duration_seconds=600")]
        public async Task Test_01_CreateSingleUseToken(SingleUseTokenType tokenType, string expectedSegment, int? maxDuration, string expectedQuery)
        {
            const string json = """{"token":"sut_abc123xyz"}""";
            var handler = new MockHttpMessageHandler((_, _) => Task.FromResult(MockHttpMessageHandler.JsonResponse(json)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var response = await client.SingleUseTokenEndpoint.CreateSingleUseTokenAsync(tokenType, maxDuration);

            Assert.IsNotNull(response);
            Assert.AreEqual("sut_abc123xyz", response.Token);
            string tokenString = response;
            Assert.AreEqual("sut_abc123xyz", tokenString);

            var captured = handler.LastRequest;
            Assert.AreEqual(HttpMethod.Post, captured.Method);
            Assert.AreEqual($"/v1/single-use-token/{expectedSegment}", captured.RequestUri.AbsolutePath);
            Assert.AreEqual(expectedQuery, captured.RequestUri.Query);
            Assert.AreEqual("test-api-key", captured.Headers["xi-api-key"][0]);
        }

        [Test]
        public void Test_02_ValidationAndErrorHandling()
        {
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.JsonResponse("{\"detail\":\"unauthorized\"}", HttpStatusCode.Unauthorized)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                client.SingleUseTokenEndpoint.CreateSingleUseTokenAsync(SingleUseTokenType.RealtimeScribe, maxSessionDurationSeconds: 0));
            Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                client.SingleUseTokenEndpoint.CreateSingleUseTokenAsync(SingleUseTokenType.RealtimeScribe, maxSessionDurationSeconds: -5));

            var ex = Assert.ThrowsAsync<HttpRequestException>(() =>
                client.SingleUseTokenEndpoint.CreateSingleUseTokenAsync(SingleUseTokenType.TtsWebsocket));
            Assert.AreEqual(HttpStatusCode.Unauthorized, ex.StatusCode);
        }

        [Test]
        public void Test_03_ClientExposesAllFiveEndpointsAndPropagatesEnableDebug()
        {
            var handler = new MockHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            Assert.IsNotNull(client.VoiceChangerEndpoint);
            Assert.IsNotNull(client.AudioIsolationEndpoint);
            Assert.IsNotNull(client.TextToDialogueEndpoint);
            Assert.IsNotNull(client.PronunciationDictionariesEndpoint);
            Assert.IsNotNull(client.SingleUseTokenEndpoint);

            Assert.IsFalse(client.VoiceChangerEndpoint.EnableDebug);
            Assert.IsFalse(client.AudioIsolationEndpoint.EnableDebug);
            Assert.IsFalse(client.TextToDialogueEndpoint.EnableDebug);
            Assert.IsFalse(client.PronunciationDictionariesEndpoint.EnableDebug);
            Assert.IsFalse(client.SingleUseTokenEndpoint.EnableDebug);

            client.EnableDebug = true;

            Assert.IsTrue(client.VoiceChangerEndpoint.EnableDebug);
            Assert.IsTrue(client.AudioIsolationEndpoint.EnableDebug);
            Assert.IsTrue(client.TextToDialogueEndpoint.EnableDebug);
            Assert.IsTrue(client.PronunciationDictionariesEndpoint.EnableDebug);
            Assert.IsTrue(client.SingleUseTokenEndpoint.EnableDebug);
        }
    }
}
