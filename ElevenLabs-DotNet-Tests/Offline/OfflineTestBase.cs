// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Net.Http;

namespace ElevenLabs.Tests.Offline
{
    internal abstract class OfflineTestBase
    {
        protected const string TestApiKey = "xi-offline-test-api-key";

        protected MockHttpMessageHandler MockHandler { get; private set; }

        protected HttpClient HttpClient { get; private set; }

        protected ElevenLabsClient Client { get; private set; }

        [SetUp]
        public void BaseSetUp()
        {
            MockHandler = new MockHttpMessageHandler();
            HttpClient = new HttpClient(MockHandler);
            Client = new ElevenLabsClient(
                new ElevenLabsAuthentication(TestApiKey),
                new ElevenLabsClientSettings(),
                HttpClient);
        }

        [TearDown]
        public void BaseTearDown()
        {
            Client?.Dispose();
            HttpClient?.Dispose();
            MockHandler?.Dispose();
        }

        protected List<MockWebSocketClient> ConfigureWebSocketMock(Action<MockWebSocketClient> configureSocket)
        {
            var createdSockets = new List<MockWebSocketClient>();
            Client.WebSocketFactory = (uri, headers, subProtocols) =>
            {
                var socket = new MockWebSocketClient(uri, headers, subProtocols);
                configureSocket?.Invoke(socket);
                createdSockets.Add(socket);
                return socket;
            };
            return createdSockets;
        }
    }
}
