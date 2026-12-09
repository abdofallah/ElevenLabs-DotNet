// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Dubbing;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Tests
{
    internal class TestFixture_09_DubbingProjectsEndpoint
    {
        private sealed class RecordingHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder;

            public List<RecordedRequest> Requests { get; } = new();

            public RecordingHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
            {
                this.responder = responder;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string bodyString = null;
                List<RecordedPart> multipartParts = null;

                if (request.Content is MultipartFormDataContent multipart)
                {
                    multipartParts = new List<RecordedPart>();

                    foreach (var part in multipart)
                    {
                        var name = part.Headers.ContentDisposition?.Name?.Trim('"');
                        var fileName = part.Headers.ContentDisposition?.FileName?.Trim('"');
                        var contentType = part.Headers.ContentType?.MediaType;
                        var partType = part.GetType();
                        var bytes = await part.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
                        multipartParts.Add(new RecordedPart(name, fileName, contentType, partType, bytes));
                    }
                }
                else if (request.Content != null)
                {
                    bodyString = await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                }

                var headers = request.Headers.ToDictionary(h => h.Key, h => h.Value.ToArray(), StringComparer.OrdinalIgnoreCase);
                Requests.Add(new RecordedRequest(request.Method, request.RequestUri, headers, bodyString, multipartParts));

                return await responder(request, cancellationToken).ConfigureAwait(false);
            }
        }

        private sealed record RecordedPart(string Name, string FileName, string ContentType, Type ContentObjectType, byte[] Bytes)
        {
            public string Text => Encoding.UTF8.GetString(Bytes);
        }

        private sealed record RecordedRequest(
            HttpMethod Method,
            Uri RequestUri,
            Dictionary<string, string[]> Headers,
            string Body,
            List<RecordedPart> MultipartParts);

        private sealed class NonSeekableTrackingStream : Stream
        {
            private readonly byte[] data;
            private int position;

            public NonSeekableTrackingStream(byte[] data) => this.data = data;

            public bool WasDisposed { get; private set; }
            public int ReadCalls { get; private set; }

            public override bool CanRead => !WasDisposed;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException("Non-seekable stream does not support Length.");
            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                ReadCalls++;
                var remaining = data.Length - position;
                if (remaining <= 0)
                {
                    return 0;
                }

                var toCopy = Math.Min(count, remaining);
                Array.Copy(data, position, buffer, offset, toCopy);
                position += toCopy;
                return toCopy;
            }

            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            protected override void Dispose(bool disposing)
            {
                WasDisposed = true;
                base.Dispose(disposing);
            }
        }

        private static (ElevenLabsClient Client, RecordingHttpMessageHandler Handler) CreateMockClient(
            Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        {
            var handler = new RecordingHttpMessageHandler(responder);
            var httpClient = new HttpClient(handler);
            var auth = new ElevenLabsAuthentication("test-secret-api-key");
            var settings = new ElevenLabsClientSettings(domain: "api.elevenlabs.io");
            var client = new ElevenLabsClient(auth, settings, httpClient);
            return (client, handler);
        }

        private static HttpResponseMessage JsonResponse(string json, HttpStatusCode statusCode = HttpStatusCode.OK)
            => new(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

        [Test]
        public void Test_01_JsonSerializationAndDeserialization()
        {
            const string projectJson = """
            {
                "project_id": "proj_123",
                "status": "ready",
                "reference": "my-ref-01",
                "source_language": "en",
                "model_id": "dubbing_v2",
                "media": {
                    "filename": "sample.mp4",
                    "duration_s": 42.5,
                    "has_video": true,
                    "mime_type": "video/mp4"
                },
                "language_ids": ["lang_es", "lang_fr"],
                "webhook_ids": ["wh_1"],
                "revision": 3,
                "error": {
                    "code": "source_unreadable",
                    "message": "Could not decode",
                    "retryable": false
                },
                "warnings": [
                    {
                        "type": "voices_not_permitted",
                        "speaker_ids": ["spk_0"],
                        "message": "Replacement voice used"
                    }
                ],
                "created_at": "2026-01-10T12:00:00Z",
                "updated_at": "2026-01-10T12:05:00Z"
            }
            """;

            var project = JsonSerializer.Deserialize<DubbingProjectResponse>(projectJson, ElevenLabsClient.JsonSerializationOptions);
            Assert.NotNull(project);
            Assert.AreEqual("proj_123", project.ProjectId);
            Assert.AreEqual("proj_123", (string)project);
            Assert.AreEqual(DubbingProjectStatus.Ready, project.Status);
            Assert.AreEqual("my-ref-01", project.Reference);
            Assert.AreEqual("en", project.SourceLanguage);
            Assert.AreEqual("dubbing_v2", project.ModelId);
            Assert.NotNull(project.Media);
            Assert.AreEqual("sample.mp4", project.Media.Filename);
            Assert.AreEqual(42.5, project.Media.DurationSeconds);
            Assert.AreEqual(true, project.Media.HasVideo);
            Assert.AreEqual("video/mp4", project.Media.MimeType);
            CollectionAssert.AreEqual(new[] { "lang_es", "lang_fr" }, project.LanguageIds);
            CollectionAssert.AreEqual(new[] { "wh_1" }, project.WebhookIds);
            Assert.AreEqual(3, project.Revision);
            Assert.NotNull(project.Error);
            Assert.AreEqual("source_unreadable", project.Error.Code);
            Assert.AreEqual("Could not decode", project.Error.Message);
            Assert.IsFalse(project.Error.Retryable);
            Assert.AreEqual(1, project.Warnings.Count);
            Assert.AreEqual("voices_not_permitted", project.Warnings[0].Type);
            CollectionAssert.AreEqual(new[] { "spk_0" }, project.Warnings[0].SpeakerIds);
            Assert.AreEqual(new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero), project.CreatedAt);

            const string languageJson = """
            {
                "language_id": "lang_es",
                "project_id": "proj_123",
                "target_language": "es-MX",
                "status": "stale",
                "model_id": "dubbing_v2",
                "voice_settings": { "cloning_strength": 9 },
                "outputs": {
                    "lossless_audio": "https://storage.example.com/audio.flac?sig=abc",
                    "subtitles": "https://storage.example.com/subs.vtt?sig=def"
                },
                "revision": 4,
                "output_revision": 2,
                "error": null,
                "warnings": [],
                "created_at": "2026-01-10T12:01:00Z",
                "updated_at": "2026-01-10T12:06:00Z"
            }
            """;

            var language = JsonSerializer.Deserialize<DubbingLanguageResponse>(languageJson, ElevenLabsClient.JsonSerializationOptions);
            Assert.NotNull(language);
            Assert.AreEqual("lang_es", language.LanguageId);
            Assert.AreEqual("proj_123", language.ProjectId);
            Assert.AreEqual("es-MX", language.TargetLanguage);
            Assert.AreEqual(DubbingLanguageStatus.Stale, language.Status);
            Assert.AreEqual(9, language.VoiceSettings.CloningStrength);
            Assert.AreEqual("https://storage.example.com/audio.flac?sig=abc", language.Outputs.LosslessAudio);
            Assert.AreEqual("https://storage.example.com/subs.vtt?sig=def", language.Outputs.Subtitles);
            Assert.AreEqual(4, language.Revision);
            Assert.AreEqual(2, language.OutputRevision);
            Assert.IsTrue(language.IsStale);

            // Verify null translation is explicitly serialized to mark a segment for re-translation
            var nullTranslationReq = new DubbingTargetSegmentUpdateRequest(null);
            var nullTranslationJson = JsonSerializer.Serialize(nullTranslationReq, ElevenLabsClient.JsonSerializationOptions);
            Assert.AreEqual("""{"translation":null}""", nullTranslationJson);

            var textTranslationReq = new DubbingTargetSegmentUpdateRequest("Hola mundo");
            var textTranslationJson = JsonSerializer.Serialize(textTranslationReq, ElevenLabsClient.JsonSerializationOptions);
            Assert.AreEqual("""{"translation":"Hola mundo"}""", textTranslationJson);

            // Verify partial source segment update omits null fields
            var partialSourceReq = new DubbingSegmentUpdateRequest(text: "Updated text");
            var partialSourceJson = JsonSerializer.Serialize(partialSourceReq, ElevenLabsClient.JsonSerializationOptions);
            Assert.AreEqual("""{"text":"Updated text"}""", partialSourceJson);
        }

        [Test]
        public async Task Test_02_CreateProject_StreamsFileWithoutBuffering()
        {
            var payloadBytes = Encoding.UTF8.GetBytes("fake-ogg-media-payload-bytes");
            var nonSeekableStream = new NonSeekableTrackingStream(payloadBytes);

            var (client, handler) = CreateMockClient((_, _) => Task.FromResult(JsonResponse("""
            {
                "project_id": "proj_stream_1",
                "status": "queued",
                "reference": "ref-stream",
                "source_language": "en",
                "model_id": "dubbing_v2",
                "language_ids": ["lang_1"],
                "webhook_ids": ["wh_a", "wh_b"],
                "revision": 0,
                "created_at": "2026-01-10T12:00:00Z",
                "updated_at": "2026-01-10T12:00:00Z"
            }
            """, HttpStatusCode.Created)));

            using var request = new CreateDubbingProjectRequest(
                fileStream: nonSeekableStream,
                fileName: "clip.ogg",
                leaveOpen: true,
                reference: "ref-stream",
                sourceLanguage: "en",
                modelId: "dubbing_v2",
                keyterms: new[] { "ElevenLabs", "Dubbing" },
                webhookIds: new[] { "wh_a", "wh_b" },
                targetLanguage: "es",
                transcriptJson: """{"segments":[]}""");

            var project = await client.DubbingProjectsEndpoint.CreateProjectAsync(request);

            Assert.AreEqual("proj_stream_1", project.ProjectId);
            Assert.AreEqual(DubbingProjectStatus.Queued, project.Status);
            Assert.IsFalse(nonSeekableStream.WasDisposed, "Stream with leaveOpen=true must remain open.");
            Assert.Greater(nonSeekableStream.ReadCalls, 0);

            Assert.AreEqual(1, handler.Requests.Count);
            var req = handler.Requests[0];
            Assert.AreEqual(HttpMethod.Post, req.Method);
            Assert.AreEqual("/v1/dubbing/project", req.RequestUri.AbsolutePath);

            var filePart = req.MultipartParts.Single(p => p.Name == "file");
            Assert.AreEqual(typeof(StreamContent), filePart.ContentObjectType, "File upload must use StreamContent directly instead of buffering into ByteArrayContent.");
            Assert.AreEqual("clip.ogg", filePart.FileName);
            Assert.AreEqual("audio/ogg", filePart.ContentType);
            CollectionAssert.AreEqual(payloadBytes, filePart.Bytes);

            Assert.AreEqual("ref-stream", req.MultipartParts.Single(p => p.Name == "reference").Text);
            Assert.AreEqual("en", req.MultipartParts.Single(p => p.Name == "source_language").Text);
            Assert.AreEqual("dubbing_v2", req.MultipartParts.Single(p => p.Name == "model_id").Text);
            Assert.AreEqual("es", req.MultipartParts.Single(p => p.Name == "target_language").Text);
            CollectionAssert.AreEqual(new[] { "ElevenLabs", "Dubbing" }, req.MultipartParts.Where(p => p.Name == "keyterms").Select(p => p.Text).ToArray());
            CollectionAssert.AreEqual(new[] { "wh_a", "wh_b" }, req.MultipartParts.Where(p => p.Name == "webhook_ids").Select(p => p.Text).ToArray());

            var transcriptPart = req.MultipartParts.Single(p => p.Name == "transcript");
            Assert.AreEqual("transcript.json", transcriptPart.FileName);
            Assert.AreEqual("application/json", transcriptPart.ContentType);
            Assert.AreEqual("""{"segments":[]}""", transcriptPart.Text);

            nonSeekableStream.Dispose();
        }

        [Test]
        public async Task Test_03_SignedUrlDownloads_NeverSendApiKeyHeader()
        {
            var audioBytes = new byte[] { 0x66, 0x4C, 0x61, 0x43, 0x01, 0x02, 0x03, 0x04 };
            const string vttContent = "WEBVTT\n\n00:00:00.000 --> 00:00:02.000\nHola mundo\n";

            var signedHandler = new RecordingHttpMessageHandler((req, _) =>
            {
                if (req.RequestUri.AbsolutePath.EndsWith(".flac", StringComparison.Ordinal))
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new ByteArrayContent(audioBytes)
                    });
                }

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(vttContent, Encoding.UTF8, "text/vtt")
                });
            });

            var (client, apiHandler) = CreateMockClient((_, _) => Task.FromResult(JsonResponse("{}")));
            client.DubbingProjectsEndpoint.SignedUrlHttpClient = new HttpClient(signedHandler);

            var outputs = JsonSerializer.Deserialize<DubbingLanguageOutputs>("""
            {
                "lossless_audio": "https://cdn.example.com/signed/output.flac?token=xyz",
                "subtitles": "https://cdn.example.com/signed/output.vtt?token=xyz"
            }
            """, ElevenLabsClient.JsonSerializationOptions);

            // 1. Streamed chunks
            using var streamedMs = new MemoryStream();
            await foreach (var chunk in client.DubbingProjectsEndpoint.DownloadLosslessAudioAsync(outputs, bufferSize: 3))
            {
                await streamedMs.WriteAsync(chunk);
            }
            CollectionAssert.AreEqual(audioBytes, streamedMs.ToArray());

            // 2. Direct stream copy
            using var directMs = new MemoryStream();
            await client.DubbingProjectsEndpoint.DownloadLosslessAudioToStreamAsync(outputs, directMs);
            CollectionAssert.AreEqual(audioBytes, directMs.ToArray());

            // 3. Subtitles string
            var subtitles = await client.DubbingProjectsEndpoint.DownloadSubtitlesAsync(outputs);
            Assert.AreEqual(vttContent, subtitles);

            // Verify API client was never used and ZERO xi-api-key or User-Agent headers were sent
            Assert.AreEqual(0, apiHandler.Requests.Count);
            Assert.AreEqual(3, signedHandler.Requests.Count);
            foreach (var req in signedHandler.Requests)
            {
                Assert.IsFalse(req.Headers.ContainsKey("xi-api-key"), "Signed URL requests must never send xi-api-key.");
                Assert.IsFalse(req.Headers.ContainsKey("User-Agent"), "Signed URL requests must not attach custom ElevenLabs User-Agent header.");
            }
        }

        [Test]
        public async Task Test_04_PollingHelpers_ProgressFailureTimeoutAndCancellation()
        {
            var projectPollCount = 0;
            var languagePollCount = 0;

            var (client, _) = CreateMockClient((req, _) =>
            {
                var path = req.RequestUri.AbsolutePath;

                if (path == "/v1/dubbing/project/proj_ok")
                {
                    projectPollCount++;
                    var status = projectPollCount switch
                    {
                        1 => "queued",
                        2 => "preparing",
                        _ => "ready"
                    };
                    return Task.FromResult(JsonResponse($$"""{"project_id":"proj_ok","status":"{{status}}","revision":0,"created_at":"2026-01-10T12:00:00Z","updated_at":"2026-01-10T12:00:00Z"}"""));
                }

                if (path == "/v1/dubbing/project/proj_fail")
                {
                    return Task.FromResult(JsonResponse("""{"project_id":"proj_fail","status":"failed","revision":0,"error":{"code":"bad_media","message":"Corrupted file","retryable":false},"created_at":"2026-01-10T12:00:00Z","updated_at":"2026-01-10T12:00:00Z"}"""));
                }

                if (path == "/v1/dubbing/project/proj_timeout")
                {
                    return Task.FromResult(JsonResponse("""{"project_id":"proj_timeout","status":"preparing","revision":0,"created_at":"2026-01-10T12:00:00Z","updated_at":"2026-01-10T12:00:00Z"}"""));
                }

                if (path == "/v1/dubbing/project/proj_ok/language/lang_ok")
                {
                    languagePollCount++;
                    var status = languagePollCount switch
                    {
                        1 => "queued",
                        2 => "processing",
                        _ => "completed"
                    };
                    return Task.FromResult(JsonResponse($$"""{"language_id":"lang_ok","project_id":"proj_ok","target_language":"es","status":"{{status}}","revision":1,"output_revision":1,"created_at":"2026-01-10T12:00:00Z","updated_at":"2026-01-10T12:00:00Z"}"""));
                }

                if (path == "/v1/dubbing/project/proj_ok/language/lang_stale")
                {
                    return Task.FromResult(JsonResponse("""{"language_id":"lang_stale","project_id":"proj_ok","target_language":"es","status":"stale","revision":2,"output_revision":1,"created_at":"2026-01-10T12:00:00Z","updated_at":"2026-01-10T12:00:00Z"}"""));
                }

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            });

            var projectStatuses = new List<DubbingProjectStatus>();
            var syncProjectProgress = new SynchronousProgress<DubbingProjectResponse>(p => projectStatuses.Add(p.Status));
            var readyProject = await client.DubbingProjectsEndpoint.WaitForProjectReadyAsync(
                "proj_ok",
                pollingInterval: TimeSpan.FromMilliseconds(1),
                maxRetries: 5,
                progress: syncProjectProgress);

            Assert.AreEqual(DubbingProjectStatus.Ready, readyProject.Status);
            CollectionAssert.AreEqual(new[] { DubbingProjectStatus.Queued, DubbingProjectStatus.Preparing, DubbingProjectStatus.Ready }, projectStatuses);

            var failEx = Assert.ThrowsAsync<InvalidOperationException>(() =>
                client.DubbingProjectsEndpoint.WaitForProjectReadyAsync("proj_fail", TimeSpan.FromMilliseconds(1), 3));
            StringAssert.Contains("bad_media", failEx.Message);
            StringAssert.Contains("Corrupted file", failEx.Message);

            Assert.ThrowsAsync<TimeoutException>(() =>
                client.DubbingProjectsEndpoint.WaitForProjectReadyAsync("proj_timeout", TimeSpan.FromMilliseconds(1), 2));

            using var cts = new CancellationTokenSource();
            cts.Cancel();
            Assert.ThrowsAsync<TaskCanceledException>(() =>
                client.DubbingProjectsEndpoint.WaitForProjectReadyAsync("proj_timeout", TimeSpan.FromSeconds(10), 5, cancellationToken: cts.Token));

            var languageStatuses = new List<DubbingLanguageStatus>();
            var syncLangProgress = new SynchronousProgress<DubbingLanguageResponse>(l => languageStatuses.Add(l.Status));
            var completedLang = await client.DubbingProjectsEndpoint.WaitForLanguageCompletedAsync(
                "proj_ok",
                "lang_ok",
                pollingInterval: TimeSpan.FromMilliseconds(1),
                maxRetries: 5,
                progress: syncLangProgress);

            Assert.AreEqual(DubbingLanguageStatus.Completed, completedLang.Status);
            CollectionAssert.AreEqual(new[] { DubbingLanguageStatus.Queued, DubbingLanguageStatus.Processing, DubbingLanguageStatus.Completed }, languageStatuses);

            var staleEx = Assert.ThrowsAsync<InvalidOperationException>(() =>
                client.DubbingProjectsEndpoint.WaitForLanguageCompletedAsync("proj_ok", "lang_stale", TimeSpan.FromMilliseconds(1), 3));
            StringAssert.Contains("stale", staleEx.Message);
        }

        [Test]
        public async Task Test_05_All17ActiveOperations_EndToEndWorkflow()
        {
            var (client, handler) = CreateMockClient((req, _) =>
            {
                var key = $"{req.Method.Method} {req.RequestUri.AbsolutePath}";
                return Task.FromResult(key switch
                {
                    "POST /v1/dubbing/project" => JsonResponse("""{"project_id":"proj_1","status":"queued","reference":"e2e","source_language":"en","model_id":"dubbing_v2","language_ids":[],"webhook_ids":[],"revision":0,"created_at":"2026-01-10T12:00:00Z","updated_at":"2026-01-10T12:00:00Z"}""", HttpStatusCode.Created),
                    "GET /v1/dubbing/project" => JsonResponse("""{"projects":[{"project_id":"proj_1","status":"ready","revision":0,"created_at":"2026-01-10T12:00:00Z","updated_at":"2026-01-10T12:00:00Z"}],"next_cursor":"cur_2"}"""),
                    "GET /v1/dubbing/project/proj_1" => JsonResponse("""{"project_id":"proj_1","status":"ready","revision":0,"language_ids":["lang_1"],"created_at":"2026-01-10T12:00:00Z","updated_at":"2026-01-10T12:00:00Z"}"""),
                    "DELETE /v1/dubbing/project/proj_1" => new HttpResponseMessage(HttpStatusCode.NoContent),
                    "POST /v1/dubbing/project/proj_1/language" => JsonResponse("""{"language_id":"lang_1","project_id":"proj_1","target_language":"fr","status":"queued","voice_settings":{"cloning_strength":8},"revision":0,"created_at":"2026-01-10T12:00:00Z","updated_at":"2026-01-10T12:00:00Z"}""", HttpStatusCode.Created),
                    "GET /v1/dubbing/project/proj_1/language" => JsonResponse("""{"languages":[{"language_id":"lang_1","project_id":"proj_1","target_language":"fr","status":"completed","revision":0,"output_revision":0,"created_at":"2026-01-10T12:00:00Z","updated_at":"2026-01-10T12:00:00Z"}],"next_cursor":null}"""),
                    "GET /v1/dubbing/project/proj_1/language/lang_1" => JsonResponse("""{"language_id":"lang_1","project_id":"proj_1","target_language":"fr","status":"completed","outputs":{"lossless_audio":"https://cdn.example.com/a.flac","subtitles":"https://cdn.example.com/s.vtt"},"revision":0,"output_revision":0,"created_at":"2026-01-10T12:00:00Z","updated_at":"2026-01-10T12:00:00Z"}"""),
                    "DELETE /v1/dubbing/project/proj_1/language/lang_1" => new HttpResponseMessage(HttpStatusCode.NoContent),
                    "GET /v1/dubbing/project/proj_1/transcript" => JsonResponse("""{"language":"en","segments":[{"id":"seg_1","text":"Hello","speaker_id":"spk_0","start_s":0.0,"end_s":1.2}],"revision":0}"""),
                    "POST /v1/dubbing/project/proj_1/transcript/segment" => JsonResponse("""{"segment":{"id":"seg_2","text":"World","speaker_id":"spk_0","start_s":1.5,"end_s":2.5},"revision":1}""", HttpStatusCode.Created),
                    "PATCH /v1/dubbing/project/proj_1/transcript/segment/seg_1" => JsonResponse("""{"segment":{"id":"seg_1","text":"Hello there","speaker_id":"spk_0","start_s":0.0,"end_s":1.3},"revision":2}"""),
                    "PATCH /v1/dubbing/project/proj_1/transcript/segments" => JsonResponse("""{"segments":[{"id":"seg_1","text":"Hi","speaker_id":"spk_0","start_s":0.0,"end_s":1.0}],"revision":3}"""),
                    "DELETE /v1/dubbing/project/proj_1/transcript/segment/seg_2" => JsonResponse("""{"revision":4}"""),
                    "GET /v1/dubbing/project/proj_1/language/lang_1/transcript" => JsonResponse("""{"source_language":"en","target_language":"fr","segments":[{"id":"seg_1","speaker_id":"spk_0","start_s":0.0,"end_s":1.0,"source_text":"Hi","translation":"Salut"}],"revision":4}"""),
                    "PATCH /v1/dubbing/project/proj_1/language/lang_1/transcript/segment/seg_1" => JsonResponse("""{"segment":{"id":"seg_1","speaker_id":"spk_0","start_s":0.0,"end_s":1.0,"source_text":"Hi","translation":"Bonjour"},"revision":5}"""),
                    "PATCH /v1/dubbing/project/proj_1/language/lang_1/transcript/segments" => JsonResponse("""{"segments":[{"id":"seg_1","speaker_id":"spk_0","start_s":0.0,"end_s":1.0,"source_text":"Hi","translation":null}],"revision":6}"""),
                    "POST /v1/dubbing/project/proj_1/language/lang_1/transcript/regenerate" => JsonResponse("""{"regenerated_segment_ids":["seg_1"],"regenerated_seconds":1.0,"charged_seconds":0.0,"free_regeneration_seconds_remaining":41.5}""", HttpStatusCode.Accepted),
                    _ => new HttpResponseMessage(HttpStatusCode.NotFound)
                });
            });

            var ep = client.DubbingProjectsEndpoint;

            // 1. POST /v1/dubbing/project (URL source)
            using var createReq = new CreateDubbingProjectRequest(new Uri("https://example.com/video.mp4"), reference: "e2e", sourceLanguage: "en", modelId: "dubbing_v2");
            var created = await ep.CreateProjectAsync(createReq);
            Assert.AreEqual("proj_1", created.ProjectId);

            // 2. GET /v1/dubbing/project
            var listProjects = await ep.ListProjectsAsync(new DubbingProjectListQuery(cursor: "c+1/=", pageSize: 10, status: DubbingProjectStatus.Ready, sortDirection: DubbingSortDirection.Ascending));
            Assert.AreEqual(1, listProjects.Projects.Count);
            Assert.AreEqual("cur_2", listProjects.NextCursor);
            StringAssert.Contains("cursor=c%2B1%2F%3D", handler.Requests.Last().RequestUri.Query);
            StringAssert.Contains("page_size=10", handler.Requests.Last().RequestUri.Query);
            StringAssert.Contains("status=ready", handler.Requests.Last().RequestUri.Query);
            StringAssert.Contains("sort_direction=ASCENDING", handler.Requests.Last().RequestUri.Query);

            // 3. GET /v1/dubbing/project/{project_id}
            var fetched = await ep.GetProjectAsync("proj_1");
            Assert.AreEqual(DubbingProjectStatus.Ready, fetched.Status);

            // 4. POST /v1/dubbing/project/{project_id}/language
            var createdLang = await ep.CreateLanguageTargetAsync("proj_1", new CreateDubbingLanguageRequest("fr", new DubbingVoiceSettings(8)));
            Assert.AreEqual("lang_1", createdLang.LanguageId);
            StringAssert.Contains("\"cloning_strength\":8", handler.Requests.Last().Body);

            // 5. GET /v1/dubbing/project/{project_id}/language
            var listLangs = await ep.ListLanguageTargetsAsync("proj_1", new DubbingLanguageListQuery(pageSize: 5, status: DubbingLanguageStatus.Completed));
            Assert.AreEqual(1, listLangs.Languages.Count);
            StringAssert.Contains("status=completed", handler.Requests.Last().RequestUri.Query);

            // 6. GET /v1/dubbing/project/{project_id}/language/{language_id}
            var fetchedLang = await ep.GetLanguageTargetAsync("proj_1", "lang_1");
            Assert.AreEqual(DubbingLanguageStatus.Completed, fetchedLang.Status);
            Assert.IsFalse(fetchedLang.IsStale);

            // 7. GET /v1/dubbing/project/{project_id}/transcript
            var srcTranscript = await ep.GetSourceTranscriptAsync("proj_1");
            Assert.AreEqual(1, srcTranscript.Segments.Count);

            // 8. POST /v1/dubbing/project/{project_id}/transcript/segment
            var addedSeg = await ep.AddSourceTranscriptSegmentAsync("proj_1", new DubbingSegmentCreateRequest("World", "spk_0", 1.5, 2.5));
            Assert.AreEqual("seg_2", addedSeg.Segment.Id);
            Assert.AreEqual(1, addedSeg.Revision);

            // 9. PATCH /v1/dubbing/project/{project_id}/transcript/segment/{segment_id}
            var updatedSeg = await ep.UpdateSourceTranscriptSegmentAsync("proj_1", "seg_1", new DubbingSegmentUpdateRequest(text: "Hello there", endSeconds: 1.3));
            Assert.AreEqual("Hello there", updatedSeg.Segment.Text);
            Assert.AreEqual(2, updatedSeg.Revision);

            // 10. PATCH /v1/dubbing/project/{project_id}/transcript/segments
            var bulkSrc = await ep.UpdateSourceTranscriptSegmentsAsync("proj_1", new DubbingBulkSegmentUpdateRequest(new Dictionary<string, DubbingSegmentUpdateRequest>
            {
                ["seg_1"] = new DubbingSegmentUpdateRequest(text: "Hi")
            }));
            Assert.AreEqual(3, bulkSrc.Revision);

            // 11. DELETE /v1/dubbing/project/{project_id}/transcript/segment/{segment_id}
            var deletedSeg = await ep.DeleteSourceTranscriptSegmentAsync("proj_1", "seg_2");
            Assert.AreEqual(4, deletedSeg.Revision);

            // 12. GET /v1/dubbing/project/{project_id}/language/{language_id}/transcript
            var targetTranscript = await ep.GetTargetTranscriptAsync("proj_1", "lang_1");
            Assert.AreEqual("fr", targetTranscript.TargetLanguage);

            // 13. PATCH /v1/dubbing/project/{project_id}/language/{language_id}/transcript/segment/{segment_id}
            var updatedTargetSeg = await ep.UpdateTargetTranscriptSegmentAsync("proj_1", "lang_1", "seg_1", new DubbingTargetSegmentUpdateRequest("Bonjour"));
            Assert.AreEqual("Bonjour", updatedTargetSeg.Segment.Translation);
            Assert.AreEqual(5, updatedTargetSeg.Revision);

            // 14. PATCH /v1/dubbing/project/{project_id}/language/{language_id}/transcript/segments
            var bulkTarget = await ep.UpdateTargetTranscriptSegmentsAsync("proj_1", "lang_1", new DubbingBulkTargetSegmentUpdateRequest(new Dictionary<string, DubbingTargetSegmentUpdateRequest>
            {
                ["seg_1"] = new DubbingTargetSegmentUpdateRequest(null)
            }));
            Assert.AreEqual(6, bulkTarget.Revision);
            StringAssert.Contains("\"translation\":null", handler.Requests.Last().Body);

            // 15. POST /v1/dubbing/project/{project_id}/language/{language_id}/transcript/regenerate
            var regen = await ep.RegenerateLanguageTargetAsync("proj_1", "lang_1");
            CollectionAssert.AreEqual(new[] { "seg_1" }, regen.RegeneratedSegmentIds);
            Assert.AreEqual(1.0, regen.RegeneratedSeconds);
            Assert.AreEqual(0.0, regen.ChargedSeconds);
            Assert.AreEqual(41.5, regen.FreeRegenerationSecondsRemaining);

            // 16. DELETE /v1/dubbing/project/{project_id}/language/{language_id}
            Assert.IsTrue(await ep.DeleteLanguageTargetAsync("proj_1", "lang_1"));

            // 17. DELETE /v1/dubbing/project/{project_id}
            Assert.IsTrue(await ep.DeleteProjectAsync("proj_1"));

            // Confirm all 17 distinct operations were invoked
            Assert.AreEqual(17, handler.Requests.Count);
        }

        [Test]
        public void Test_06_LegacyDubbingTypes_AreMarkedObsolete()
        {
#pragma warning disable CS0618
            var obsoleteTypes = new[]
            {
                typeof(DubbingEndpoint),
                typeof(DubbingRequest),
                typeof(DubbingResponse),
                typeof(DubbingProjectMetadata),
                typeof(DubbingFormat)
            };

            var clientProperty = typeof(ElevenLabsClient).GetProperty(nameof(ElevenLabsClient.DubbingEndpoint));
#pragma warning restore CS0618

            foreach (var type in obsoleteTypes)
            {
                var attr = type.GetCustomAttribute<ObsoleteAttribute>();
                Assert.NotNull(attr, $"{type.Name} should be marked [Obsolete].");
                StringAssert.Contains("DubbingProjectsEndpoint", attr.Message, $"{type.Name} obsolete message should point to DubbingProjectsEndpoint.");
            }

            Assert.NotNull(clientProperty);
            var propAttr = clientProperty.GetCustomAttribute<ObsoleteAttribute>();
            Assert.NotNull(propAttr, "ElevenLabsClient.DubbingEndpoint property should be marked [Obsolete].");
            StringAssert.Contains("DubbingProjectsEndpoint", propAttr.Message);

            var newClientProperty = typeof(ElevenLabsClient).GetProperty(nameof(ElevenLabsClient.DubbingProjectsEndpoint));
            Assert.NotNull(newClientProperty);
            Assert.IsNull(newClientProperty.GetCustomAttribute<ObsoleteAttribute>());
        }

        private sealed class SynchronousProgress<T> : IProgress<T>
        {
            private readonly Action<T> handler;
            public SynchronousProgress(Action<T> handler) => this.handler = handler;
            public void Report(T value) => handler(value);
        }
    }
}
