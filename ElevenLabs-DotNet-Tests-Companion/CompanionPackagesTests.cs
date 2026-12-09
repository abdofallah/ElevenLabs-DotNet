// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Agents;
using ElevenLabs.Agents.Models;
using ElevenLabs.AudioNative;
using ElevenLabs.ForcedAlignment;
using ElevenLabs.Music;
using ElevenLabs.Music.Models;
using ElevenLabs.Studio;
using ElevenLabs.Studio.Models;
using ElevenLabs.Workspace;
using ElevenLabs.Workspace.Models;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Tests.Companion
{
    [TestFixture]
    public sealed class CompanionPackagesTests
    {
        private sealed class ExternalCustomEndpoint : ElevenLabsBaseEndPoint
        {
            public ExternalCustomEndpoint(ElevenLabsClient client) : base(client) { }

            protected override string Root => "custom";

            public async Task<string> PutItemAsync(string id, object payload, CancellationToken cancellationToken = default)
            {
                var url = BuildUrl($"/{id}", new[]
                {
                    new KeyValuePair<string, string>("tag", "alpha beta"),
                    new KeyValuePair<string, string>("tag", "gamma")
                });
                using var content = CreateJsonContent(payload);
                using var response = await PutAsync(url, content, cancellationToken).ConfigureAwait(false);
                return await ReadAsStringAsync(response, content, cancellationToken).ConfigureAwait(false);
            }

            public string GetWsUrl(string id)
                => BuildWebsocketUri("/stream", new[] { new KeyValuePair<string, string>("id", id) });
        }

        [Test]
        public async Task CoreExtensibilityHooks_AllowExternalEndpointInheritanceAndPutAsync()
        {
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.JsonResponse("{\"ok\":true}")));
            using var httpClient = new HttpClient(handler);
            using var client = new ElevenLabsClient(new ElevenLabsAuthentication("test-key"), new ElevenLabsClientSettings("https://mock.elevenlabs.local"), httpClient);

            Assert.That(client.Client, Is.SameAs(httpClient));
            Assert.That(client.Settings.BaseRequestUrlFormat, Does.StartWith("https://mock.elevenlabs.local/"));
            Assert.That(ElevenLabsClient.JsonSerializationOptions, Is.Not.Null);
            Assert.That(client.GetDefaultWebSocketHeaders()["xi-api-key"], Is.EqualTo("test-key"));

            var custom = new ExternalCustomEndpoint(client);
            var raw = await custom.PutItemAsync("item-1", new { name = "demo" });

            Assert.That(raw, Is.EqualTo("{\"ok\":true}"));
            Assert.That(handler.Requests, Has.Count.EqualTo(1));
            Assert.That(handler.Requests[0].Method, Is.EqualTo(HttpMethod.Put));
            Assert.That(handler.Requests[0].RequestUri?.AbsoluteUri, Is.EqualTo("https://mock.elevenlabs.local/v1/custom/item-1?tag=alpha%20beta&tag=gamma"));
            Assert.That(custom.GetWsUrl("abc"), Does.Contain("/v1/custom/stream?id=abc"));
        }

        [Test]
        public async Task SingleElevenLabsClient_ExecutesTypedCallsAcrossAllSixPlatformDomains()
        {
            var handler = new MockHttpMessageHandler((req, _) =>
            {
                var path = req.RequestUri?.AbsolutePath ?? string.Empty;
                return path switch
                {
                    "/v1/convai/agents" => Task.FromResult(MockHttpMessageHandler.JsonResponse("""{"agents":[{"agent_id":"agent_123","name":"Support Bot"}],"has_more":false}""")),
                    "/v1/studio/projects" when req.Method == HttpMethod.Get => Task.FromResult(MockHttpMessageHandler.JsonResponse("""{"projects":[{"project_id":"proj_1","name":"Audiobook"}]}""")),
                    "/v1/music" => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new ByteArrayContent(new byte[] { 1, 2, 3, 4 })
                        {
                            Headers = { ContentType = new MediaTypeHeaderValue("audio/mpeg") }
                        }
                    }),
                    "/v1/workspace/groups" => Task.FromResult(MockHttpMessageHandler.JsonResponse("""{"grp_1":{"name":"Engineering","id":"grp_1","members":["u1"]}}""")),
                    "/v1/workspace/groups/grp_1/usage-limit" => Task.FromResult(MockHttpMessageHandler.JsonResponse("""{"status":"ok"}""")),
                    "/v1/workspaces/api-keys/disable" => Task.FromResult(MockHttpMessageHandler.JsonResponse("""{"disabled":true}""")),
                    "/v1/audio-native/proj_an/settings" => Task.FromResult(MockHttpMessageHandler.JsonResponse("""{"enabled":true,"snapshot_id":"snap_1","settings":{"title":"Article","image":"img.png","author":"Author","small":false,"text_color":"#000","background_color":"#fff","sessionization":1,"status":"ready"}}""")),
                    "/v1/forced-alignment" => Task.FromResult(MockHttpMessageHandler.JsonResponse("""{"characters":[{"text":"H","start":0.0,"end":0.1}],"words":[{"text":"Hi","start":0.0,"end":0.2,"loss":0.05}],"loss":0.05}""")),
                    _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound))
                };
            });

            using var httpClient = new HttpClient(handler);
            using var client = new ElevenLabsClient(new ElevenLabsAuthentication("test-key"), new ElevenLabsClientSettings("https://mock.elevenlabs.local"), httpClient);

            // 1. Agents (/v1/convai)
            var agents = await client.Agents().GetAgentsRouteAsync(pageSize: 10);
            Assert.That(agents.Agents, Has.Count.EqualTo(1));
            Assert.That(agents.Agents![0].AgentId, Is.EqualTo("agent_123"));

            // 2. Studio (/v1/studio)
            var projects = await client.Studio().GetProjectsAsync();
            Assert.That(projects.Projects, Has.Count.EqualTo(1));
            Assert.That(projects.Projects![0].ProjectId, Is.EqualTo("proj_1"));

            // 3. Music (/v1/music)
            var audioBytes = await client.Music().GenerateAsync(new BodyComposeMusicV1MusicPost { Prompt = "Lo-fi beat" });
            Assert.That(audioBytes, Is.EqualTo(new byte[] { 1, 2, 3, 4 }));

            // 4. Workspace (/v1/workspace and /v1/workspaces, including PUT)
            var groups = await client.Workspace().GetGroupsEndpointAsync();
            Assert.That(groups.ContainsKey("grp_1"), Is.True);

            var limitResp = await client.Workspace().UpdateWorkspaceGroupUsageLimitAsync("grp_1", new UpdateWorkspaceGroupUsageLimitRequestModel());
            Assert.That(limitResp, Is.Not.Null);

            var disableResp = await client.Workspace().DisableAsync("leaked-key");
            Assert.That(disableResp.GetProperty("disabled").GetBoolean(), Is.True);

            // 5. Audio Native (/v1/audio-native)
            var anSettings = await client.AudioNativeEndpoint.GetProjectSettingsAsync("proj_an");
            Assert.That(anSettings.Enabled, Is.True);
            Assert.That(anSettings.Settings.Title, Is.EqualTo("Article"));

            // 6. Forced Alignment (/v1/forced-alignment)
            await using var audioStream = new MemoryStream(new byte[] { 0xFF, 0xFB });
            var alignment = await client.ForcedAlignmentEndpoint.CreateForcedAlignmentAsync(new ForcedAlignmentRequest(audioStream, "Hi"));
            Assert.That(alignment.Words, Has.Count.EqualTo(1));
            Assert.That(alignment.Words[0].Text, Is.EqualTo("Hi"));
            Assert.That(alignment.Loss, Is.EqualTo(0.05).Within(0.0001));

            // Verify all 8 requests shared the same xi-api-key header
            Assert.That(handler.Requests, Has.Count.EqualTo(8));
            Assert.That(handler.Requests.All(r => r.Headers.TryGetValue("xi-api-key", out var vals) && vals.Contains("test-key")), Is.True);
        }

        [Test]
        public async Task MusicAdapters_ParseMultipartMixedAndServerSentEvents()
        {
            const string boundary = "elevenlabs_boundary_123";
            var multipartBody =
                $"--{boundary}\r\n" +
                "Content-Type: application/json\r\n\r\n" +
                "{\"song_id\":\"song_42\",\"bpm\":120}\r\n" +
                $"--{boundary}\r\n" +
                "Content-Type: audio/mpeg\r\n\r\n" +
                "AUDIOBYTES\r\n" +
                $"--{boundary}--\r\n";

            const string sseBody =
                "event: metadata\n" +
                "data: {\"song_id\":\"song_42\"}\n\n" +
                "event: audio_chunk\n" +
                "data: {\"chunk\":\"AAAA\"}\n\n" +
                "data: [DONE]\n\n";

            var handler = new MockHttpMessageHandler((req, _) =>
            {
                if (req.RequestUri?.AbsolutePath == "/v1/music/detailed")
                {
                    var resp = new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new ByteArrayContent(Encoding.UTF8.GetBytes(multipartBody))
                    };
                    resp.Content.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/mixed; boundary={boundary}");
                    return Task.FromResult(resp);
                }

                if (req.RequestUri?.AbsolutePath == "/v1/music/detailed/stream")
                {
                    var resp = new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(sseBody, Encoding.UTF8, "text/event-stream")
                    };
                    return Task.FromResult(resp);
                }

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            });

            using var httpClient = new HttpClient(handler);
            using var client = new ElevenLabsClient(new ElevenLabsAuthentication("test-key"), new ElevenLabsClientSettings("https://mock.elevenlabs.local"), httpClient);

            var detailed = await client.Music().ComposeDetailedMultipartAsync(new BodyComposeMusicWithADetailedResponseV1MusicDetailedPost { Prompt = "Jazz" });
            Assert.That(detailed.Metadata.HasValue, Is.True);
            Assert.That(detailed.Metadata!.Value.GetProperty("song_id").GetString(), Is.EqualTo("song_42"));
            Assert.That(detailed.AudioContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(Encoding.UTF8.GetString(detailed.AudioBytes), Is.EqualTo("AUDIOBYTES"));

            var events = new List<MusicStreamEvent>();
            await foreach (var evt in client.Music().ComposeDetailedEventStreamAsync(new BodyStreamComposedMusicWithADetailedResponseV1MusicDetailedStreamPost { Prompt = "Jazz" }))
            {
                events.Add(evt);
            }

            Assert.That(events, Has.Count.EqualTo(2));
            Assert.That(events[0].EventType, Is.EqualTo("metadata"));
            Assert.That(events[0].JsonData!.Value.GetProperty("song_id").GetString(), Is.EqualTo("song_42"));
            Assert.That(events[1].EventType, Is.EqualTo("audio_chunk"));
        }

        [Test]
        public async Task MultipartAndWebSocketAdapters_BuildExpectedPayloadsAndUris()
        {
            var handler = new MockHttpMessageHandler((req, _) =>
            {
                var path = req.RequestUri?.AbsolutePath ?? string.Empty;
                return path switch
                {
                    "/v1/convai/agents/agent_1/avatar" => Task.FromResult(MockHttpMessageHandler.JsonResponse("""{"agent_id":"agent_1","avatar_url":"https://cdn.example/a.png"}""")),
                    "/v1/studio/projects" => Task.FromResult(MockHttpMessageHandler.JsonResponse("""{"project":{"project_id":"p_99","name":"Doc"}}""")),
                    "/v1/audio-native" => Task.FromResult(MockHttpMessageHandler.JsonResponse("""{"project_id":"an_1","converting":true,"html_snippet":"<div></div>"}""")),
                    "/v1/audio-native/content" => Task.FromResult(MockHttpMessageHandler.JsonResponse("""{"project_id":"an_1","converting":false,"publishing":true,"html_snippet":"<div></div>"}""")),
                    "/v1/audio-native/an_1/content" => Task.FromResult(MockHttpMessageHandler.JsonResponse("""{"project_id":"an_1","converting":true,"publishing":false,"html_snippet":"<div></div>"}""")),
                    _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound))
                };
            });

            using var httpClient = new HttpClient(handler);
            using var client = new ElevenLabsClient(new ElevenLabsAuthentication("test-key"), new ElevenLabsClientSettings("https://mock.elevenlabs.local"), httpClient);

            await using var avatarStream = new MemoryStream(new byte[] { 1, 2, 3 });
            var avatarResp = await client.Agents().UploadAgentAvatarAsync("agent_1", avatarStream, "avatar.png");
            Assert.That(avatarResp.AgentId, Is.EqualTo("agent_1"));

            await using var docStream = new MemoryStream(Encoding.UTF8.GetBytes("Chapter 1"));
            var studioResp = await client.Studio().CreateProjectWithFileAsync("Doc", docStream, "chapter1.txt");
            Assert.That(studioResp.Project?.ProjectId, Is.EqualTo("p_99"));

            await using var htmlStream = new MemoryStream(Encoding.UTF8.GetBytes("<p>Hello</p>"));
            var anCreate = await client.AudioNativeEndpoint.CreateProjectAsync(new CreateAudioNativeProjectRequest("My Blog") { File = htmlStream });
            Assert.That(anCreate.ProjectId, Is.EqualTo("an_1"));

            var anUrl = await client.AudioNativeEndpoint.UpdateContentFromUrlAsync(new AudioNativeUpdateContentFromUrlRequest("https://example.com/post"));
            Assert.That(anUrl.Publishing, Is.True);

            await using var htmlStream2 = new MemoryStream(Encoding.UTF8.GetBytes("<p>Updated</p>"));
            var anEdit = await client.AudioNativeEndpoint.UpdateProjectContentAsync("an_1", new AudioNativeUpdateProjectContentRequest { File = htmlStream2, AutoConvert = true });
            Assert.That(anEdit.Converting, Is.True);

            // Conversational AI WebSocket URI & event parsing
            await using var session = client.Agents().CreateConversationalAiSession("agent_1");
            Assert.That(session.EndpointUri.AbsoluteUri, Is.EqualTo("wss://api.elevenlabs.io/v1/convai/conversation?agent_id=agent_1"));

            var parsed = ConversationalAiSession.ParseServerEvent("""{"type":"agent_response","agent_response_event":{"agent_response":"Hello!"}}""");
            Assert.That(parsed.Type, Is.EqualTo("agent_response"));
            Assert.That(parsed.Payload.GetProperty("agent_response_event").GetProperty("agent_response").GetString(), Is.EqualTo("Hello!"));
        }

        [Test]
        public void OpenApiManifest_CoversAll316ActiveOperationsAndExcludesDeprecated()
        {
            var repoRoot = FindRepoRoot();
            var manifestPath = Path.Combine(repoRoot, "specs", "openapi-manifest.json");
            Assert.That(File.Exists(manifestPath), Is.True, $"Manifest not found at {manifestPath}");

            using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
            var root = doc.RootElement;
            var companions = root.GetProperty("companionPackages");
            var coreMedia = root.GetProperty("coreMediaEndpoints");

            var agentsOps = companions.GetProperty("Agents").GetProperty("activeOperations").GetInt32();
            var studioOps = companions.GetProperty("Studio").GetProperty("activeOperations").GetInt32();
            var musicOps = companions.GetProperty("Music").GetProperty("activeOperations").GetInt32();
            var workspaceOps = companions.GetProperty("Workspace").GetProperty("activeOperations").GetInt32();
            var audioNativeOps = coreMedia.GetProperty("AudioNative").GetProperty("activeOperations").GetInt32();
            var forcedAlignOps = coreMedia.GetProperty("ForcedAlignment").GetProperty("activeOperations").GetInt32();

            Assert.That(agentsOps, Is.EqualTo(244));
            Assert.That(studioOps, Is.EqualTo(23));
            Assert.That(musicOps, Is.EqualTo(13));
            Assert.That(workspaceOps, Is.EqualTo(31));
            Assert.That(audioNativeOps, Is.EqualTo(4));
            Assert.That(forcedAlignOps, Is.EqualTo(1));
            Assert.That(agentsOps + studioOps + musicOps + workspaceOps + audioNativeOps + forcedAlignOps, Is.EqualTo(316));

            // Verify deprecated operations were excluded from Agents split spec paths
            using var agentsSpec = JsonDocument.Parse(File.ReadAllText(Path.Combine(repoRoot, "specs", "agents.openapi.json")));
            foreach (var pathProp in agentsSpec.RootElement.GetProperty("paths").EnumerateObject())
            {
                foreach (var opProp in pathProp.Value.EnumerateObject())
                {
                    if (opProp.Value.ValueKind == JsonValueKind.Object &&
                        opProp.Value.TryGetProperty("deprecated", out var depProp))
                    {
                        Assert.That(depProp.GetBoolean(), Is.False, $"Deprecated operation {opProp.Name.ToUpperInvariant()} {pathProp.Name} should be excluded.");
                    }
                }
            }

            // Verify generated endpoints expose at least the exact number of async methods
            AssertEndpointMethodCount(typeof(AgentsEndpoint), agentsOps);
            AssertEndpointMethodCount(typeof(StudioEndpoint), studioOps);
            AssertEndpointMethodCount(typeof(MusicEndpoint), musicOps);
            AssertEndpointMethodCount(typeof(WorkspaceEndpoint), workspaceOps);
        }

        private static void AssertEndpointMethodCount(Type endpointType, int minimumOperations)
        {
            var asyncMethods = endpointType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.Name.EndsWith("Async", StringComparison.Ordinal))
                .ToList();
            Assert.That(asyncMethods.Count, Is.GreaterThanOrEqualTo(minimumOperations),
                $"{endpointType.Name} should expose at least {minimumOperations} async operation methods.");
        }

        private static string FindRepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "ElevenLabs-DotNet.sln")))
                {
                    return dir.FullName;
                }

                dir = dir.Parent;
            }

            throw new DirectoryNotFoundException("Could not locate ElevenLabs-DotNet.sln.");
        }
    }
}
