// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.PronunciationDictionaries;
using NUnit.Framework;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ElevenLabs.Tests
{
    internal class TestFixture_12_PronunciationDictionariesEndpoint
    {
        [Test]
        public async Task Test_01_GetPronunciationDictionaries()
        {
            const string json = """
            {
              "pronunciation_dictionaries": [
                {
                  "id": "dict-1",
                  "latest_version_id": "ver-1",
                  "latest_version_rules_num": 3,
                  "name": "Medical Terms",
                  "permission_on_resource": "admin",
                  "created_by": "user-1",
                  "creation_time_unix": 1735689600,
                  "archived_time_unix": null,
                  "description": "Custom terms"
                }
              ],
              "next_cursor": "cursor-2",
              "has_more": true
            }
            """;
            var handler = new MockHttpMessageHandler((_, _) => Task.FromResult(MockHttpMessageHandler.JsonResponse(json)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var result = await client.PronunciationDictionariesEndpoint.GetPronunciationDictionariesAsync(
                cursor: "cursor-1",
                pageSize: 20,
                sort: PronunciationDictionarySort.Name,
                sortDirection: PronunciationDictionarySortDirection.Ascending,
                includeArchived: false);

            Assert.IsTrue(result.HasMore);
            Assert.AreEqual("cursor-2", result.NextCursor);
            Assert.AreEqual(1, result.PronunciationDictionaries.Count);
            Assert.AreEqual("dict-1", result.PronunciationDictionaries[0].Id);
            Assert.AreEqual("ver-1", result.PronunciationDictionaries[0].LatestVersionId);

            // Verify implicit conversion to PronunciationDictionaryLocator for TTS
            PronunciationDictionaryLocator locator = result.PronunciationDictionaries[0];
            Assert.AreEqual("dict-1", locator.Id);
            Assert.AreEqual("ver-1", locator.Version);

            var captured = handler.LastRequest;
            Assert.AreEqual(HttpMethod.Get, captured.Method);
            Assert.AreEqual("/v1/pronunciation-dictionaries", captured.RequestUri.AbsolutePath);
            Assert.AreEqual("?cursor=cursor-1&page_size=20&sort=name&sort_direction=ascending&include_archived=false", captured.RequestUri.Query);
        }

        [Test]
        public async Task Test_02_GetPronunciationDictionary_WithPolymorphicRules()
        {
            const string json = """
            {
              "id": "dict-1",
              "latest_version_id": "ver-2",
              "latest_version_rules_num": 2,
              "name": "Tech Terms",
              "permission_on_resource": "editor",
              "created_by": "user-1",
              "creation_time_unix": 1735689600,
              "archived_time_unix": null,
              "rules": [
                {
                  "type": "alias",
                  "string_to_replace": "TTS",
                  "alias": "text to speech",
                  "case_sensitive": true,
                  "word_boundaries": true
                },
                {
                  "type": "phoneme",
                  "string_to_replace": "tomato",
                  "phoneme": "təˈmeɪtoʊ",
                  "alphabet": "ipa",
                  "case_sensitive": false,
                  "word_boundaries": true
                }
              ]
            }
            """;
            var handler = new MockHttpMessageHandler((_, _) => Task.FromResult(MockHttpMessageHandler.JsonResponse(json)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var dict = await client.PronunciationDictionariesEndpoint.GetPronunciationDictionaryAsync("dict-1");

            Assert.AreEqual(HttpMethod.Get, handler.LastRequest.Method);
            Assert.AreEqual("/v1/pronunciation-dictionaries/dict-1", handler.LastRequest.RequestUri.AbsolutePath);
            Assert.AreEqual("dict-1", dict.Id);
            Assert.AreEqual(2, dict.Rules.Count);

            var aliasRule = dict.Rules[0] as PronunciationDictionaryAliasRule;
            Assert.IsNotNull(aliasRule);
            Assert.AreEqual("TTS", aliasRule.StringToReplace);
            Assert.AreEqual("text to speech", aliasRule.Alias);
            Assert.AreEqual(true, aliasRule.CaseSensitive);

            var phonemeRule = dict.Rules[1] as PronunciationDictionaryPhonemeRule;
            Assert.IsNotNull(phonemeRule);
            Assert.AreEqual("tomato", phonemeRule.StringToReplace);
            Assert.AreEqual("təˈmeɪtoʊ", phonemeRule.Phoneme);
            Assert.AreEqual("ipa", phonemeRule.Alphabet);
            Assert.AreEqual(false, phonemeRule.CaseSensitive);

            PronunciationDictionaryLocator locator = dict;
            Assert.AreEqual("dict-1", locator.Id);
            Assert.AreEqual("ver-2", locator.Version);
        }

        [Test]
        public async Task Test_03_AddPronunciationDictionaryFromFile()
        {
            const string json = """
            {
              "id": "dict-file-1",
              "name": "My PLS Dict",
              "created_by": "user-1",
              "creation_time_unix": 1735689600,
              "version_id": "ver-1",
              "version_rules_num": 1,
              "permission_on_resource": "admin"
            }
            """;
            var handler = new MockHttpMessageHandler((_, _) => Task.FromResult(MockHttpMessageHandler.JsonResponse(json)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            const string plsXml = "<lexicon version=\"1.0\"></lexicon>";
            await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(plsXml));
            using var request = new AddPronunciationDictionaryFromFileRequest(
                name: "My PLS Dict",
                fileStream: stream,
                fileName: "lexicon.pls",
                description: "Uploaded lexicon",
                workspaceAccess: PronunciationDictionaryWorkspaceAccess.Editor);

            var created = await client.PronunciationDictionariesEndpoint.AddPronunciationDictionaryFromFileAsync(request);

            Assert.AreEqual("dict-file-1", created.Id);
            Assert.AreEqual("ver-1", created.VersionId);
            Assert.AreEqual(1, created.VersionRulesNum);

            var captured = handler.LastRequest;
            Assert.AreEqual(HttpMethod.Post, captured.Method);
            Assert.AreEqual("/v1/pronunciation-dictionaries/add-from-file", captured.RequestUri.AbsolutePath);
            Assert.AreEqual("My PLS Dict", captured.GetPart("name").StringValue);
            Assert.AreEqual("lexicon.pls", captured.GetPart("file").FileName);
            Assert.AreEqual("application/pls+xml", captured.GetPart("file").ContentType);
            Assert.AreEqual(plsXml, captured.GetPart("file").StringValue);
            Assert.AreEqual("editor", captured.GetPart("workspace_access").StringValue);
            Assert.AreEqual("Uploaded lexicon", captured.GetPart("description").StringValue);
        }

        [Test]
        public async Task Test_04_AddPronunciationDictionaryFromRules()
        {
            const string json = """
            {
              "id": "dict-rules-1",
              "name": "Rules Dict",
              "created_by": "user-1",
              "creation_time_unix": 1735689600,
              "version_id": "ver-1",
              "version_rules_num": 2,
              "permission_on_resource": "admin"
            }
            """;
            var handler = new MockHttpMessageHandler((_, _) => Task.FromResult(MockHttpMessageHandler.JsonResponse(json)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var rules = new PronunciationDictionaryRule[]
            {
                new PronunciationDictionaryAliasRule("UN", "United Nations", caseSensitive: true, wordBoundaries: true),
                new PronunciationDictionaryPhonemeRule("gif", "dʒɪf", "ipa", caseSensitive: false)
            };
            var request = new AddPronunciationDictionaryFromRulesRequest(
                "Rules Dict",
                rules,
                workspaceAccess: PronunciationDictionaryWorkspaceAccess.Viewer);

            var created = await client.PronunciationDictionariesEndpoint.AddPronunciationDictionaryFromRulesAsync(request);

            Assert.AreEqual("dict-rules-1", created.Id);
            Assert.AreEqual(HttpMethod.Post, handler.LastRequest.Method);
            Assert.AreEqual("/v1/pronunciation-dictionaries/add-from-rules", handler.LastRequest.RequestUri.AbsolutePath);

            using var body = JsonDocument.Parse(handler.LastRequest.BodyString);
            var root = body.RootElement;
            Assert.AreEqual("Rules Dict", root.GetProperty("name").GetString());
            Assert.AreEqual("viewer", root.GetProperty("workspace_access").GetString());
            var serializedRules = root.GetProperty("rules");
            Assert.AreEqual(2, serializedRules.GetArrayLength());
            Assert.AreEqual("alias", serializedRules[0].GetProperty("type").GetString());
            Assert.AreEqual("UN", serializedRules[0].GetProperty("string_to_replace").GetString());
            Assert.AreEqual("United Nations", serializedRules[0].GetProperty("alias").GetString());
            Assert.AreEqual("phoneme", serializedRules[1].GetProperty("type").GetString());
            Assert.AreEqual("gif", serializedRules[1].GetProperty("string_to_replace").GetString());
            Assert.AreEqual("dʒɪf", serializedRules[1].GetProperty("phoneme").GetString());
            Assert.AreEqual("ipa", serializedRules[1].GetProperty("alphabet").GetString());
        }

        [Test]
        public async Task Test_05_UpdatePronunciationDictionary()
        {
            const string json = """
            {
              "id": "dict-1",
              "latest_version_id": "ver-2",
              "latest_version_rules_num": 2,
              "name": "Renamed Dict",
              "permission_on_resource": "admin",
              "created_by": "user-1",
              "creation_time_unix": 1735689600,
              "archived_time_unix": 1735776000
            }
            """;
            var handler = new MockHttpMessageHandler((_, _) => Task.FromResult(MockHttpMessageHandler.JsonResponse(json)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var updated = await client.PronunciationDictionariesEndpoint.UpdatePronunciationDictionaryAsync(
                "dict-1",
                new UpdatePronunciationDictionaryRequest(name: "Renamed Dict", archived: true));

            Assert.AreEqual(HttpMethod.Patch, handler.LastRequest.Method);
            Assert.AreEqual("/v1/pronunciation-dictionaries/dict-1", handler.LastRequest.RequestUri.AbsolutePath);
            Assert.AreEqual("Renamed Dict", updated.Name);
            Assert.IsNotNull(updated.ArchivedTime);

            using var body = JsonDocument.Parse(handler.LastRequest.BodyString);
            Assert.AreEqual("Renamed Dict", body.RootElement.GetProperty("name").GetString());
            Assert.IsTrue(body.RootElement.GetProperty("archived").GetBoolean());
        }

        [Test]
        public async Task Test_06_DownloadPronunciationDictionaryVersion()
        {
            const string plsXml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?><lexicon version=\"1.0\"/>";
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(plsXml, Encoding.UTF8, "text/plain")
                }));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var content = await client.PronunciationDictionariesEndpoint.DownloadPronunciationDictionaryVersionAsync("dict-1", "ver-2");

            Assert.AreEqual(HttpMethod.Get, handler.LastRequest.Method);
            Assert.AreEqual("/v1/pronunciation-dictionaries/dict-1/ver-2/download", handler.LastRequest.RequestUri.AbsolutePath);
            Assert.AreEqual(plsXml, content);
        }

        [Test]
        public async Task Test_07_AddRemoveAndSetRules()
        {
            const string json = """{"id":"dict-1","version_id":"ver-3","version_rules_num":4}""";
            var handler = new MockHttpMessageHandler((_, _) => Task.FromResult(MockHttpMessageHandler.JsonResponse(json)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var added = await client.PronunciationDictionariesEndpoint.AddRulesAsync(
                "dict-1",
                new PronunciationDictionaryRule[] { new PronunciationDictionaryAliasRule("API", "A P I") });
            Assert.AreEqual("/v1/pronunciation-dictionaries/dict-1/add-rules", handler.LastRequest.RequestUri.AbsolutePath);
            Assert.AreEqual("ver-3", added.VersionId);
            using (var addBody = JsonDocument.Parse(handler.LastRequest.BodyString))
            {
                Assert.AreEqual("alias", addBody.RootElement.GetProperty("rules")[0].GetProperty("type").GetString());
            }

            var removed = await client.PronunciationDictionariesEndpoint.RemoveRulesAsync("dict-1", new[] { "API" });
            Assert.AreEqual("/v1/pronunciation-dictionaries/dict-1/remove-rules", handler.LastRequest.RequestUri.AbsolutePath);
            Assert.AreEqual(4, removed.VersionRulesNum);
            using (var removeBody = JsonDocument.Parse(handler.LastRequest.BodyString))
            {
                Assert.AreEqual("API", removeBody.RootElement.GetProperty("rule_strings")[0].GetString());
            }

            var replaced = await client.PronunciationDictionariesEndpoint.SetRulesAsync(
                "dict-1",
                new PronunciationDictionaryRule[] { new PronunciationDictionaryPhonemeRule("SQL", "ˈsiːkwəl", "ipa") });
            Assert.AreEqual("/v1/pronunciation-dictionaries/dict-1/set-rules", handler.LastRequest.RequestUri.AbsolutePath);
            PronunciationDictionaryLocator locator = replaced;
            Assert.AreEqual("dict-1", locator.Id);
            Assert.AreEqual("ver-3", locator.Version);
            using (var setBody = JsonDocument.Parse(handler.LastRequest.BodyString))
            {
                Assert.AreEqual("phoneme", setBody.RootElement.GetProperty("rules")[0].GetProperty("type").GetString());
            }
        }

        [Test]
        public void Test_08_ErrorHandling()
        {
            var handler = new MockHttpMessageHandler((_, _) =>
                Task.FromResult(MockHttpMessageHandler.JsonResponse("{\"detail\":\"not found\"}", HttpStatusCode.NotFound)));
            using var client = MockHttpMessageHandler.CreateClient(handler);

            var ex = Assert.ThrowsAsync<HttpRequestException>(() => client.PronunciationDictionariesEndpoint.GetPronunciationDictionaryAsync("missing"));
            Assert.AreEqual(HttpStatusCode.NotFound, ex.StatusCode);
            Assert.ThrowsAsync<ArgumentNullException>(() => client.PronunciationDictionariesEndpoint.GetPronunciationDictionaryAsync(""));
        }
    }
}
