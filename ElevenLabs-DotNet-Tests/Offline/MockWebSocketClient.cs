// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Tests.Offline
{
    internal sealed class MockWebSocketClient : IWebSocketClient
    {
        private readonly ConcurrentQueue<string> sentTextMessages = new();
        private readonly ConcurrentQueue<byte[]> sentBinaryMessages = new();

        public MockWebSocketClient(
            Uri address,
            IReadOnlyDictionary<string, string> requestHeaders = null,
            IReadOnlyList<string> subProtocols = null)
        {
            Address = address;
            RequestHeaders = requestHeaders ?? new Dictionary<string, string>();
            SubProtocols = subProtocols ?? new List<string>();
        }

        public event Action OnOpen;

        public event Action<DataFrame> OnMessage;

        public event Action<Exception> OnError;

        public event Action<CloseStatusCode, string> OnClose;

        public Uri Address { get; }

        public IReadOnlyDictionary<string, string> RequestHeaders { get; }

        public IReadOnlyList<string> SubProtocols { get; }

        public State State { get; private set; } = State.Closed;

        public int ConnectCount { get; private set; }

        public int CloseCount { get; private set; }

        public bool IsDisposed { get; private set; }

        public IReadOnlyList<string> SentTextMessages => sentTextMessages.ToArray();

        public IReadOnlyList<byte[]> SentBinaryMessages => sentBinaryMessages.ToArray();

        public Action<MockWebSocketClient> OnConnectAction { get; set; }

        public Action<MockWebSocketClient, string> OnTextSentAction { get; set; }

        public void Connect()
        {
            _ = ConnectAsync();
        }

        public Task ConnectAsync(CancellationToken cancellationToken = default)
        {
            ConnectCount++;
            if (OnConnectAction != null)
            {
                OnConnectAction(this);
            }
            else
            {
                SimulateOpen();
            }

            return Task.CompletedTask;
        }

        public Task SendAsync(string text, CancellationToken cancellationToken = default)
        {
            if (State != State.Open)
            {
                throw new InvalidOperationException("WebSocket is not ready!");
            }

            sentTextMessages.Enqueue(text);
            OnTextSentAction?.Invoke(this, text);
            return Task.CompletedTask;
        }

        public Task SendAsync(ArraySegment<byte> data, CancellationToken cancellationToken = default)
        {
            if (State != State.Open)
            {
                throw new InvalidOperationException("WebSocket is not ready!");
            }

            sentBinaryMessages.Enqueue(data.ToArray());
            return Task.CompletedTask;
        }

        public void Close()
        {
            _ = CloseAsync();
        }

        public Task CloseAsync(CloseStatusCode code = CloseStatusCode.Normal, string reason = "", CancellationToken cancellationToken = default)
        {
            CloseCount++;
            if (State != State.Closed)
            {
                State = State.Closed;
                OnClose?.Invoke(code, reason);
            }

            return Task.CompletedTask;
        }

        public void SimulateOpen()
        {
            State = State.Open;
            OnOpen?.Invoke();
        }

        public void SimulateTextMessage(string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            OnMessage?.Invoke(new DataFrame(OpCode.Text, bytes));
        }

        public void SimulateError(Exception exception)
        {
            OnError?.Invoke(exception);
        }

        public void SimulateClose(CloseStatusCode code = CloseStatusCode.Normal, string reason = "")
        {
            State = State.Closed;
            OnClose?.Invoke(code, reason);
        }

        public void Dispose()
        {
            if (!IsDisposed)
            {
                State = State.Closed;
                IsDisposed = true;
            }
        }
    }
}
