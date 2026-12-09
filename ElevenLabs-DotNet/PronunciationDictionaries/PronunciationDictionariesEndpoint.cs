// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.PronunciationDictionaries
{
    /// <summary>
    /// Access to the Pronunciation Dictionaries API for creating, updating, archiving, downloading, and managing rules.
    /// </summary>
    public sealed class PronunciationDictionariesEndpoint : ElevenLabsBaseEndPoint
    {
        public PronunciationDictionariesEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "pronunciation-dictionaries";

        /// <summary>
        /// Gets a paginated list of pronunciation dictionary metadata (<c>GET /v1/pronunciation-dictionaries</c>).
        /// </summary>
        public async Task<PronunciationDictionariesResponse> GetPronunciationDictionariesAsync(
            string cursor = null,
            int? pageSize = null,
            PronunciationDictionarySort? sort = null,
            PronunciationDictionarySortDirection? sortDirection = null,
            bool? includeArchived = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new Dictionary<string, string>();

            if (!string.IsNullOrWhiteSpace(cursor))
            {
                parameters.Add("cursor", Uri.EscapeDataString(cursor));
            }

            if (pageSize.HasValue)
            {
                parameters.Add("page_size", pageSize.Value.ToString());
            }

            if (sort.HasValue)
            {
                parameters.Add("sort", sort.Value.ToApiString());
            }

            if (sortDirection.HasValue)
            {
                parameters.Add("sort_direction", sortDirection.Value.ToApiString());
            }

            if (includeArchived.HasValue)
            {
                parameters.Add("include_archived", includeArchived.Value.ToString().ToLowerInvariant());
            }

            using var response = await GetAsync(GetUrl(queryParameters: parameters), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<PronunciationDictionariesResponse>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Gets metadata and rules for a pronunciation dictionary (<c>GET /v1/pronunciation-dictionaries/{pronunciation_dictionary_id}</c>).
        /// </summary>
        public async Task<PronunciationDictionaryWithRules> GetPronunciationDictionaryAsync(
            string pronunciationDictionaryId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(pronunciationDictionaryId))
            {
                throw new ArgumentNullException(nameof(pronunciationDictionaryId));
            }

            using var response = await GetAsync(GetUrl($"/{Uri.EscapeDataString(pronunciationDictionaryId)}"), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<PronunciationDictionaryWithRules>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Creates a new pronunciation dictionary from an optional PLS lexicon file (<c>POST /v1/pronunciation-dictionaries/add-from-file</c>).
        /// </summary>
        public async Task<AddPronunciationDictionaryResponse> AddPronunciationDictionaryFromFileAsync(
            AddPronunciationDictionaryFromFileRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(request.Name), "name");

            if (request.FileStream != null)
            {
                await content.AppendFileToFormAsync(
                    "file",
                    request.FileStream,
                    request.FileName,
                    new MediaTypeHeaderValue("application/pls+xml"),
                    cancellationToken).ConfigureAwait(false);
            }

            if (!string.IsNullOrWhiteSpace(request.Description))
            {
                content.Add(new StringContent(request.Description), "description");
            }

            if (request.WorkspaceAccess.HasValue)
            {
                content.Add(new StringContent(request.WorkspaceAccess.Value.ToApiString()), "workspace_access");
            }

            using var response = await PostAsync(GetUrl("/add-from-file"), content, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<AddPronunciationDictionaryResponse>(EnableDebug, content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Creates a new pronunciation dictionary from a list of alias and phoneme rules (<c>POST /v1/pronunciation-dictionaries/add-from-rules</c>).
        /// </summary>
        public async Task<AddPronunciationDictionaryResponse> AddPronunciationDictionaryFromRulesAsync(
            AddPronunciationDictionaryFromRulesRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            using var payload = JsonSerializer.Serialize(request, ElevenLabsClient.JsonSerializationOptions).ToJsonStringContent();
            using var response = await PostAsync(GetUrl("/add-from-rules"), payload, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<AddPronunciationDictionaryResponse>(EnableDebug, payload, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Updates the name or archived state of a pronunciation dictionary (<c>PATCH /v1/pronunciation-dictionaries/{pronunciation_dictionary_id}</c>).
        /// </summary>
        public async Task<PronunciationDictionary> UpdatePronunciationDictionaryAsync(
            string pronunciationDictionaryId,
            UpdatePronunciationDictionaryRequest request,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(pronunciationDictionaryId))
            {
                throw new ArgumentNullException(nameof(pronunciationDictionaryId));
            }

            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            using var payload = JsonSerializer.Serialize(request, ElevenLabsClient.JsonSerializationOptions).ToJsonStringContent();
            using var response = await PatchAsync(GetUrl($"/{Uri.EscapeDataString(pronunciationDictionaryId)}"), payload, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<PronunciationDictionary>(EnableDebug, payload, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Downloads a specific version of a pronunciation dictionary as PLS XML text (<c>GET /v1/pronunciation-dictionaries/{dictionary_id}/{version_id}/download</c>).
        /// </summary>
        public async Task<string> DownloadPronunciationDictionaryVersionAsync(
            string dictionaryId,
            string versionId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(dictionaryId))
            {
                throw new ArgumentNullException(nameof(dictionaryId));
            }

            if (string.IsNullOrWhiteSpace(versionId))
            {
                throw new ArgumentNullException(nameof(versionId));
            }

            using var response = await GetAsync(GetUrl($"/{Uri.EscapeDataString(dictionaryId)}/{Uri.EscapeDataString(versionId)}/download"), cancellationToken).ConfigureAwait(false);
            return await response.ReadAsStringAsync(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Adds rules to a pronunciation dictionary (<c>POST /v1/pronunciation-dictionaries/{pronunciation_dictionary_id}/add-rules</c>).
        /// </summary>
        public async Task<PronunciationDictionaryRulesResponse> AddRulesAsync(
            string pronunciationDictionaryId,
            IEnumerable<PronunciationDictionaryRule> rules,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(pronunciationDictionaryId))
            {
                throw new ArgumentNullException(nameof(pronunciationDictionaryId));
            }

            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            var requestBody = new PronunciationDictionaryRulesRequest(rules.ToList());
            using var payload = JsonSerializer.Serialize(requestBody, ElevenLabsClient.JsonSerializationOptions).ToJsonStringContent();
            using var response = await PostAsync(GetUrl($"/{Uri.EscapeDataString(pronunciationDictionaryId)}/add-rules"), payload, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<PronunciationDictionaryRulesResponse>(EnableDebug, payload, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Removes rules matching the specified strings from a pronunciation dictionary (<c>POST /v1/pronunciation-dictionaries/{pronunciation_dictionary_id}/remove-rules</c>).
        /// </summary>
        public async Task<PronunciationDictionaryRulesResponse> RemoveRulesAsync(
            string pronunciationDictionaryId,
            IEnumerable<string> ruleStrings,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(pronunciationDictionaryId))
            {
                throw new ArgumentNullException(nameof(pronunciationDictionaryId));
            }

            if (ruleStrings == null)
            {
                throw new ArgumentNullException(nameof(ruleStrings));
            }

            var requestBody = new RemovePronunciationDictionaryRulesRequest(ruleStrings.ToList());
            using var payload = JsonSerializer.Serialize(requestBody, ElevenLabsClient.JsonSerializationOptions).ToJsonStringContent();
            using var response = await PostAsync(GetUrl($"/{Uri.EscapeDataString(pronunciationDictionaryId)}/remove-rules"), payload, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<PronunciationDictionaryRulesResponse>(EnableDebug, payload, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Replaces all rules on a pronunciation dictionary (<c>POST /v1/pronunciation-dictionaries/{pronunciation_dictionary_id}/set-rules</c>).
        /// </summary>
        public async Task<PronunciationDictionaryRulesResponse> SetRulesAsync(
            string pronunciationDictionaryId,
            IEnumerable<PronunciationDictionaryRule> rules,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(pronunciationDictionaryId))
            {
                throw new ArgumentNullException(nameof(pronunciationDictionaryId));
            }

            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            var requestBody = new PronunciationDictionaryRulesRequest(rules.ToList());
            using var payload = JsonSerializer.Serialize(requestBody, ElevenLabsClient.JsonSerializationOptions).ToJsonStringContent();
            using var response = await PostAsync(GetUrl($"/{Uri.EscapeDataString(pronunciationDictionaryId)}/set-rules"), payload, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<PronunciationDictionaryRulesResponse>(EnableDebug, payload, cancellationToken).ConfigureAwait(false);
        }
    }
}
