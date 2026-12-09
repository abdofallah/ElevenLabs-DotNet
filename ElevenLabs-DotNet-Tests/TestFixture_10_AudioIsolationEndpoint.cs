// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.AudioIsolation;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace ElevenLabs.Tests
{
    internal class TestFixture_10_AudioIsolationEndpoint
    {
        [Test]
        public async Task Test_01_IsolateAudio_StandardRequest()
        {
            var isolatedBytes = new byte[] { 21, 22, 23, 24 };
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.BinaryResponse(isolatedBytes, historyItemId: "iso-001")));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var noisyBytes = new byte[] { 99, 98, 97 };
            await using var inputStream = new MemoryStream(noisyBytes);
            using var request = new AudioIsolationRequest(
                inputStream,
                fileName: "noisy.wav",
                fileFormat: AudioFileFormat.Other,
                previewBase64: "cHJldmlldw==");

            var clip = await client.AudioIsolationEndpoint.IsolateAudioAsync(request);

            Assert.IsNotNull(clip);
            Assert.AreEqual("iso-001", clip.Id);
            CollectionAssert.AreEqual(isolatedBytes, clip.ClipData.ToArray());

            var captured = handler.LastRequest;
            Assert.AreEqual(HttpMethod.Post, captured.Method);
            Assert.AreEqual("/v1/audio-isolation", captured.RequestUri.AbsolutePath);
            Assert.AreEqual("noisy.wav", captured.GetPart("audio").FileName);
            CollectionAssert.AreEqual(noisyBytes, captured.GetPart("audio").Bytes);
            Assert.AreEqual("other", captured.GetPart("file_format").StringValue);
            Assert.AreEqual("cHJldmlldw==", captured.GetPart("preview_b64").StringValue);
        }

        [Test]
        public async Task Test_02_IsolateAudio_StreamingRequest()
        {
            var chunk1 = new byte[] { 11, 12 };
            var chunk2 = new byte[] { 13, 14, 15 };
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.ChunkedBinaryResponse(new[] { chunk1, chunk2 })));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var received = new List<byte[]>();
            await using var inputStream = new MemoryStream(new byte[] { 1, 2 });
            using var request = new AudioIsolationRequest(
                inputStream,
                fileName: "raw.pcm",
                fileFormat: AudioFileFormat.PcmS16le16,
                previewBase64: "should-not-be-sent-on-stream");

            var clip = await client.AudioIsolationEndpoint.StreamIsolateAudioAsync(
                request,
                partial =>
                {
                    received.Add(partial.ClipData.ToArray());
                    return Task.CompletedTask;
                });

            Assert.AreEqual("/v1/audio-isolation/stream", handler.LastRequest.RequestUri.AbsolutePath);
            Assert.AreEqual("pcm_s16le_16", handler.LastRequest.GetPart("file_format").StringValue);
            Assert.IsNull(handler.LastRequest.GetPart("preview_b64"));
            Assert.AreEqual(2, received.Count);
            CollectionAssert.AreEqual(new byte[] { 11, 12, 13, 14, 15 }, clip.ClipData.ToArray());
        }

        [Test]
        public async Task Test_03_GetHistory()
        {
            const string json = """
            {
              "items": [
                {
                  "id": "iso-item-1",
                  "title": "Podcast Clip",
                  "created_at_unix": 1735689600,
                  "format": "mp3",
                  "duration_seconds": 12.5,
                  "download_url": "https://cdn.example.com/iso-item-1.mp3",
                  "icon_url": null,
                  "source_video_url": null,
                  "supports_video": false,
                  "processing": false,
                  "video_processing_failed": false,
                  "preview_b64": "YWJj"
                }
              ],
              "has_more": true
            }
            """;
            var handler = new MockHttpMessageHandler((_, _) => Task.FromResult(MockHttpMessageHandler.JsonResponse(json)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var history = await client.AudioIsolationEndpoint.GetHistoryAsync(pageSize: 25, page: 2, search: "podcast clip");

            Assert.IsNotNull(history);
            Assert.IsTrue(history.HasMore);
            Assert.AreEqual(1, history.Items.Count);
            Assert.AreEqual("iso-item-1", history.Items[0].Id);
            Assert.AreEqual("Podcast Clip", history.Items[0].Title);
            Assert.AreEqual(12.5, history.Items[0].DurationSeconds);
            Assert.AreEqual(new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc), history.Items[0].CreatedAt);

            var captured = handler.LastRequest;
            Assert.AreEqual(HttpMethod.Get, captured.Method);
            Assert.AreEqual("/v1/audio-isolation/history", captured.RequestUri.AbsolutePath);
            Assert.AreEqual("?page_size=25&page=2&search=podcast%20clip", captured.RequestUri.Query);
        }

        [Test]
        public async Task Test_04_DeleteHistoryItem()
        {
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var deleted = await client.AudioIsolationEndpoint.DeleteHistoryItemAsync("iso-item-1");

            Assert.IsTrue(deleted);
            Assert.AreEqual(HttpMethod.Delete, handler.LastRequest.Method);
            Assert.AreEqual("/v1/audio-isolation/history/iso-item-1", handler.LastRequest.RequestUri.AbsolutePath);
        }

        [Test]
        public void Test_05_ErrorHandling()
        {
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.JsonResponse("{\"detail\":\"not found\"}", HttpStatusCode.NotFound)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var ex = Assert.ThrowsAsync<HttpRequestException>(() => client.AudioIsolationEndpoint.DeleteHistoryItemAsync("missing-id"));
            Assert.AreEqual(HttpStatusCode.NotFound, ex.StatusCode);
            Assert.ThrowsAsync<ArgumentNullException>(() => client.AudioIsolationEndpoint.DeleteHistoryItemAsync(""));
            Assert.ThrowsAsync<ArgumentNullException>(() => client.AudioIsolationEndpoint.IsolateAudioAsync(null));
        }
    }
}
