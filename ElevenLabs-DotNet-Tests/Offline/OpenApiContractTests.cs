// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Dubbing;
using ElevenLabs.SoundGeneration;
using ElevenLabs.SpeechToText;
using ElevenLabs.TextToSpeech;
using ElevenLabs.VoiceGeneration;
using ElevenLabs.Voices;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ElevenLabs.Tests.Offline
{
    internal sealed class OpenApiSpecValidator
    {
        private readonly Dictionary<string, HashSet<string>> paths;

        public string OpenApiVersion { get; }

        public int PathCount => paths.Count;

        private OpenApiSpecValidator(string openApiVersion, Dictionary<string, HashSet<string>> paths)
        {
            OpenApiVersion = openApiVersion;
            this.paths = paths;
        }

        public static OpenApiSpecValidator LoadFromFile(string path)
        {
            using var stream = File.OpenRead(path);
            using var doc = JsonDocument.Parse(stream);
            var root = doc.RootElement;

            var version = root.TryGetProperty("openapi", out var versionProp) ? versionProp.GetString() : string.Empty;
            var pathsMap = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

            if (root.TryGetProperty("paths", out var pathsProp))
            {
                foreach (var pathEntry in pathsProp.EnumerateObject())
                {
                    var verbs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var methodEntry in pathEntry.Value.EnumerateObject())
                    {
                        if (IsHttpVerb(methodEntry.Name))
                        {
                            verbs.Add(methodEntry.Name.ToUpperInvariant());
                        }
                    }

                    pathsMap[pathEntry.Name] = verbs;
                }
            }

            return new OpenApiSpecValidator(version, pathsMap);
        }

        public bool Matches(HttpMethod method, string concretePath, out string matchedTemplate)
        {
            var normalizedMethod = method.Method.ToUpperInvariant();
            var concreteSegments = SplitSegments(concretePath);

            // Prefer exact literal matches first
            if (paths.TryGetValue(concretePath, out var exactVerbs) && exactVerbs.Contains(normalizedMethod))
            {
                matchedTemplate = concretePath;
                return true;
            }

            foreach (var (template, verbs) in paths)
            {
                if (!verbs.Contains(normalizedMethod))
                {
                    continue;
                }

                var templateSegments = SplitSegments(template);
                if (templateSegments.Length != concreteSegments.Length)
                {
                    continue;
                }

                var allMatch = true;
                for (var i = 0; i < templateSegments.Length; i++)
                {
                    var templateSeg = templateSegments[i];
                    var concreteSeg = concreteSegments[i];

                    if (templateSeg.Length >= 2 && templateSeg[0] == '{' && templateSeg[^1] == '}')
                    {
                        if (string.IsNullOrEmpty(concreteSeg))
                        {
                            allMatch = false;
                            break;
                        }

                        continue;
                    }

                    if (!string.Equals(templateSeg, concreteSeg, StringComparison.Ordinal))
                    {
                        allMatch = false;
                        break;
                    }
                }

                if (allMatch)
                {
                    matchedTemplate = template;
                    return true;
                }
            }

            matchedTemplate = null;
            return false;
        }

        private static string[] SplitSegments(string path)
            => path.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);

        private static bool IsHttpVerb(string name)
            => name.Equals("get", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("post", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("put", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("patch", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("delete", StringComparison.OrdinalIgnoreCase);
    }

    internal sealed class OpenApiContractTests : OfflineTestBase
    {
        private const string VoiceId = "pNInz6obpgDQGcFmaJgB";
        private const string SampleId = "sample_001";
        private const string HistoryItemId = "hist_001";
        private const string DubbingId = "dub_001";

        // Upstream ElevenLabs retired /v1/voice-generation/* in favor of /v1/text-to-voice/* in OpenAPI 3.1.0,
        // while VoiceGenerationEndpoint remains part of the SDK's preserved public API surface.
        private static readonly HashSet<(string Method, string Path)> RetiredLegacySdkRoutes =
        [
            ("GET", "/v1/voice-generation/generate-voice/parameters"),
            ("POST", "/v1/voice-generation/generate-voice"),
            ("POST", "/v1/voice-generation/create-voice")
        ];

        private static OpenApiSpecValidator LoadSnapshot()
        {
            var snapshotPath = Path.Combine(TestContext.CurrentContext.TestDirectory, "Contracts", "elevenlabs-openapi.json");
            Assert.IsTrue(File.Exists(snapshotPath), $"OpenAPI snapshot not found at {snapshotPath}");
            var validator = OpenApiSpecValidator.LoadFromFile(snapshotPath);
            Assert.AreEqual("3.1.0", validator.OpenApiVersion);
            Assert.Greater(validator.PathCount, 0);
            return validator;
        }

        [Test]
        public async Task AllSdkHttpEndpoints_CapturedRoutes_MatchOfficialOpenApiSpec()
        {
            var validator = LoadSnapshot();
            RegisterAllEndpointStubs();

            var voice = new Voice(VoiceId, "Adam") { Settings = new VoiceSettings(0.5f, 0.75f) };
            var sample = new Sample();

            // 1. UserEndpoint
            await Client.UserEndpoint.GetUserInfoAsync();
            await Client.UserEndpoint.GetSubscriptionInfoAsync();

            // 2. ModelsEndpoint
            await Client.ModelsEndpoint.GetModelsAsync();

            // 3. VoicesEndpoint
            await Client.VoicesEndpoint.GetAllVoicesAsync(downloadSettings: true);
            await Client.VoicesEndpoint.GetDefaultVoiceSettingsAsync();
            await Client.VoicesEndpoint.GetVoiceSettingsAsync(VoiceId);
            await Client.VoicesEndpoint.GetVoiceAsync(VoiceId, withSettings: true);
            await Client.VoicesEndpoint.EditVoiceSettingsAsync(VoiceId, new VoiceSettings(0.5f, 0.75f));
            await Client.VoicesEndpoint.AddVoiceAsync(new VoiceRequest("Contract Voice", new byte[] { 1, 2, 3 }));
            var tempFile = Path.Combine(Path.GetTempPath(), $"openapi_voice_{Guid.NewGuid():N}.ogg");
            try
            {
                await File.WriteAllBytesAsync(tempFile, [1, 2, 3]);
                await Client.VoicesEndpoint.EditVoiceAsync(voice, [tempFile]);
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
            var fetchedVoice = await Client.VoicesEndpoint.GetVoiceAsync(VoiceId);
            await Client.VoicesEndpoint.DownloadVoiceSampleAudioAsync(fetchedVoice, fetchedVoice.Samples[0]);
            await Client.VoicesEndpoint.DeleteVoiceSampleAsync(VoiceId, SampleId);
            await Client.VoicesEndpoint.DeleteVoiceAsync(VoiceId);

            // 4. VoicesV2Endpoint
            await Client.VoicesV2Endpoint.GetVoicesAsync(new VoiceQuery(pageSize: 5));

            // 5. SharedVoicesEndpoint
            await Client.SharedVoicesEndpoint.GetSharedVoicesAsync(new SharedVoiceQuery { Accent = "american" });

            // 6. HistoryEndpoint
            await Client.HistoryEndpoint.GetHistoryAsync(pageSize: 10);
            await Client.HistoryEndpoint.GetHistoryItemAsync(HistoryItemId);
            await Client.HistoryEndpoint.DownloadHistoryAudioAsync(HistoryItemId);
            await Client.HistoryEndpoint.DeleteHistoryItemAsync(HistoryItemId);

            // 7. TextToSpeechEndpoint (all 4 HTTP route variants)
            await Client.TextToSpeechEndpoint.TextToSpeechAsync(new TextToSpeechRequest(voice, "Hello"));
            await Client.TextToSpeechEndpoint.TextToSpeechAsync(new TextToSpeechRequest(voice, "Hello"), _ => Task.CompletedTask);
            await Client.TextToSpeechEndpoint.TextToSpeechAsync(new TextToSpeechRequest(voice, "Hello", withTimestamps: true));
            await Client.TextToSpeechEndpoint.TextToSpeechAsync(new TextToSpeechRequest(voice, "Hello", withTimestamps: true), _ => Task.CompletedTask);

            // 8. SpeechToTextEndpoint
            await using (var audio = new MemoryStream(Encoding.UTF8.GetBytes("audio")))
            {
                await Client.SpeechToTextEndpoint.ConvertAsync(new SpeechToTextRequest(audio));
            }

            // 9. VoiceGenerationEndpoint
            var options = await Client.VoiceGenerationEndpoint.GetVoiceGenerationOptionsAsync();
            var (genId, _) = await Client.VoiceGenerationEndpoint.GenerateVoicePreviewAsync(
                new GeneratedVoicePreviewRequest(new string('x', 120), options.Genders[0], options.Accents[0], options.Ages[0]));
            await Client.VoiceGenerationEndpoint.CreateVoiceAsync(new CreateVoiceRequest("Gen", "Desc", genId));

            // 10. SoundGenerationEndpoint
            await Client.SoundGenerationEndpoint.GenerateSoundAsync(new SoundGenerationRequest("Boom"));

            // 11. DubbingEndpoint
            await Client.DubbingEndpoint.DubAsync(
                new DubbingRequest(new Uri("https://example.com/a.mp4"), "es", "en"),
                maxRetries: 2,
                pollingInterval: TimeSpan.FromMilliseconds(1));
            await Client.DubbingEndpoint.GetDubbingProjectMetadataAsync(DubbingId);
            await Client.DubbingEndpoint.GetTranscriptForDubAsync(DubbingId, "en");
            await foreach (var _ in Client.DubbingEndpoint.GetDubbedFileAsync(DubbingId, "en"))
            {
            }
            await Client.DubbingEndpoint.DeleteDubbingProjectAsync(DubbingId);

            var uniqueCapturedRoutes = MockHandler.Requests
                .Select(r => (r.Method, Path: r.AbsolutePath))
                .Distinct()
                .ToList();

            Assert.GreaterOrEqual(uniqueCapturedRoutes.Count, 28, "Expected at least 28 distinct SDK HTTP routes to be exercised.");

            var unmatchedRoutes = new List<string>();
            foreach (var (method, path) in uniqueCapturedRoutes)
            {
                if (RetiredLegacySdkRoutes.Contains((method.Method.ToUpperInvariant(), path)))
                {
                    continue;
                }

                if (!validator.Matches(method, path, out _))
                {
                    unmatchedRoutes.Add($"{method.Method} {path}");
                }
            }

            Assert.IsEmpty(unmatchedRoutes, $"SDK emitted HTTP routes not present in OpenAPI 3.1.0 spec:{Environment.NewLine}{string.Join(Environment.NewLine, unmatchedRoutes)}");
        }

        [Test]
        public void OpenApiValidator_RejectsUnknownMalformedRoutesAndWrongVerbs()
        {
            var validator = LoadSnapshot();

            Assert.IsFalse(validator.Matches(HttpMethod.Post, "/v1/speech-to-textspeech-to-text", out _),
                "Doubled speech-to-text path must fail OpenAPI contract check.");
            Assert.IsFalse(validator.Matches(HttpMethod.Post, $"/v1/text-to-speech{VoiceId}", out _),
                "Missing slash in text-to-speech path must fail OpenAPI contract check.");
            Assert.IsFalse(validator.Matches(HttpMethod.Get, "/v1/does-not-exist", out _),
                "Unknown path must fail OpenAPI contract check.");
            Assert.IsFalse(validator.Matches(HttpMethod.Delete, "/v1/models", out _),
                "Unsupported HTTP verb on valid path must fail OpenAPI contract check.");
        }

        private void RegisterAllEndpointStubs()
        {
            var voiceJson = $$"""
                {
                  "voice_id": "{{VoiceId}}",
                  "name": "Adam",
                  "samples": [{ "sample_id": "{{SampleId}}", "file_name": "s.mp3", "mime_type": "audio/mpeg", "size_bytes": 4, "hash": "h" }],
                  "settings": { "stability": 0.5, "similarity_boost": 0.75 }
                }
                """;
            var audioBytes = new byte[] { 1, 2, 3, 4 };
            var ttsHeaders = new Dictionary<string, string> { { "history-item-id", HistoryItemId } };
            var ttsLine = $"{{\"audio_base64\":\"{Convert.ToBase64String(audioBytes)}\",\"alignment\":{{\"characters\":[\"a\"],\"character_start_times_seconds\":[0.0],\"character_end_times_seconds\":[0.1]}}}}";

            MockHandler.OnJson(HttpMethod.Get, "/v1/user", """{"subscription":{"tier":"creator"}}""");
            MockHandler.OnJson(HttpMethod.Get, "/v1/user/subscription", """{"tier":"creator"}""");
            MockHandler.OnJson(HttpMethod.Get, "/v1/models", """[{"model_id":"eleven_multilingual_v2","name":"Multilingual v2","languages":[]}]""");
            MockHandler.OnJson(HttpMethod.Get, "/v1/voices", $"{{\"voices\":[{voiceJson}]}}");
            MockHandler.OnJson(HttpMethod.Get, "/v1/voices/settings/default", """{"stability":0.5,"similarity_boost":0.75}""");
            MockHandler.OnJson(HttpMethod.Get, $"/v1/voices/{VoiceId}/settings", """{"stability":0.5,"similarity_boost":0.75}""");
            MockHandler.OnJson(HttpMethod.Get, $"/v1/voices/{VoiceId}", voiceJson);
            MockHandler.OnJson(HttpMethod.Post, $"/v1/voices/{VoiceId}/settings/edit", """{"status":"ok"}""");
            MockHandler.OnJson(HttpMethod.Post, "/v1/voices/add", $"{{\"voice_id\":\"{VoiceId}\"}}");
            MockHandler.OnJson(HttpMethod.Post, $"/v1/voices/{VoiceId}/edit", """{"status":"ok"}""");
            MockHandler.OnBinary(HttpMethod.Get, $"/v1/voices/{VoiceId}/samples/{SampleId}/audio", audioBytes);
            MockHandler.OnJson(HttpMethod.Delete, $"/v1/voices/{VoiceId}/samples/{SampleId}", """{"status":"ok"}""");
            MockHandler.OnJson(HttpMethod.Delete, $"/v1/voices/{VoiceId}", """{"status":"ok"}""");
            MockHandler.OnJson(HttpMethod.Get, "/v2/voices", $"{{\"voices\":[{voiceJson}],\"has_more\":false,\"total_count\":1}}");
            MockHandler.OnJson(HttpMethod.Get, "/v1/shared-voices", """{"voices":[],"has_more":false}""");
            MockHandler.OnJson(HttpMethod.Get, "/v1/history", $$"""{"history":[{"history_item_id":"{{HistoryItemId}}","voice_id":"{{VoiceId}}","text":"Hi","date_unix":1700000000}],"has_more":false}""");
            MockHandler.OnJson(HttpMethod.Get, $"/v1/history/{HistoryItemId}", $$"""{"history_item_id":"{{HistoryItemId}}","voice_id":"{{VoiceId}}","text":"Hi","date_unix":1700000000}""");
            MockHandler.OnBinary(HttpMethod.Get, $"/v1/history/{HistoryItemId}/audio", audioBytes);
            MockHandler.OnJson(HttpMethod.Delete, $"/v1/history/{HistoryItemId}", """{"status":"ok"}""");
            MockHandler.OnBinary(HttpMethod.Post, $"/v1/text-to-speech/{VoiceId}", audioBytes, headers: ttsHeaders);
            MockHandler.OnBinary(HttpMethod.Post, $"/v1/text-to-speech/{VoiceId}/stream", audioBytes, headers: ttsHeaders);
            MockHandler.OnJson(HttpMethod.Post, $"/v1/text-to-speech/{VoiceId}/with-timestamps", ttsLine, headers: ttsHeaders);
            MockHandler.OnSse(HttpMethod.Post, $"/v1/text-to-speech/{VoiceId}/stream/with-timestamps", $"data: {ttsLine}\ndata: [DONE]\n", headers: ttsHeaders);
            MockHandler.OnJson(HttpMethod.Post, "/v1/speech-to-text", """{"text":"hi","language_code":"en","language_probability":0.99,"words":[]}""");
            MockHandler.OnJson(HttpMethod.Get, "/v1/voice-generation/generate-voice/parameters", """{"genders":[{"name":"F","code":"female"}],"accents":[{"name":"US","code":"american"}],"ages":[{"name":"Y","code":"young"}],"minimum_characters":100,"maximum_characters":1000,"minimum_accent_strength":0.3,"maximum_accent_strength":2.0}""");
            MockHandler.OnBinary(HttpMethod.Post, "/v1/voice-generation/generate-voice", audioBytes, headers: new Dictionary<string, string> { { "generated_voice_id", "gen_1" } });
            MockHandler.OnJson(HttpMethod.Post, "/v1/voice-generation/create-voice", voiceJson);
            MockHandler.OnBinary(HttpMethod.Post, "/v1/sound-generation", audioBytes);
            MockHandler.OnJson(HttpMethod.Post, "/v1/dubbing", $$"""{"dubbing_id":"{{DubbingId}}","expected_duration_sec":0.01}""");
            MockHandler.OnJson(HttpMethod.Get, $"/v1/dubbing/{DubbingId}", $$"""{"dubbing_id":"{{DubbingId}}","name":"d","status":"dubbed","target_languages":["en"]}""");
            MockHandler.OnText(HttpMethod.Get, $"/v1/dubbing/{DubbingId}/transcript/en", "1\n00:00:00,000 --> 00:00:01,000\nHi\n");
            MockHandler.OnBinary(HttpMethod.Get, $"/v1/dubbing/{DubbingId}/audio/en", audioBytes);
            MockHandler.OnJson(HttpMethod.Delete, $"/v1/dubbing/{DubbingId}", """{"status":"ok"}""");
        }
    }
}
