// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.History
{
    /// <summary>
    /// Access to your history. Your history is a list of all your created audio including its metadata.
    /// </summary>
    public sealed class HistoryEndpoint : ElevenLabsBaseEndPoint
    {
        private sealed class HistoryDownloadRequest
        {
            public HistoryDownloadRequest(IReadOnlyList<string> historyItemIds, string outputFormat)
            {
                HistoryItemIds = historyItemIds;
                OutputFormat = string.IsNullOrWhiteSpace(outputFormat) ? null : outputFormat;
            }

            [JsonPropertyName("history_item_ids")]
            public IReadOnlyList<string> HistoryItemIds { get; }

            [JsonPropertyName("output_format")]
            public string OutputFormat { get; }
        }

        public HistoryEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "history";

        /// <summary>
        /// Get metadata about all your generated audio.
        /// </summary>
        /// <param name="pageSize">
        /// Optional, number of items to return. Cannot exceed 1000.<br/>
        /// Default: 100
        /// </param>
        /// <param name="startAfterId">Optional, the id of the item to start after.</param>
        /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
        /// <returns><see cref="HistoryInfo{HistoryItem}"/>.</returns>
        public Task<HistoryInfo<HistoryItem>> GetHistoryAsync(int? pageSize, string startAfterId, CancellationToken cancellationToken)
            => GetHistoryAsync(pageSize, startAfterId, voiceId: null, cancellationToken: cancellationToken);

        /// <summary>
        /// Get metadata about all your generated audio.
        /// </summary>
        /// <param name="pageSize">
        /// Optional, number of items to return. Cannot exceed 1000.<br/>
        /// Default: 100
        /// </param>
        /// <param name="startAfterId">Optional, the id of the item to start after.</param>
        /// <param name="voiceId">Optional, Voice ID to filter history items by.</param>
        /// <param name="modelId">Optional, Model ID to filter history items by.</param>
        /// <param name="dateBeforeUnix">Optional, Unix timestamp to filter history items before this date (exclusive).</param>
        /// <param name="dateAfterUnix">Optional, Unix timestamp to filter history items after this date (inclusive).</param>
        /// <param name="sortDirection">Optional, sort direction for the results ("asc" or "desc").</param>
        /// <param name="search">Optional, search term used for filtering.</param>
        /// <param name="source">Optional, source of the generated history item (e.g. "TTS", "STS", "Flows"). Cannot be combined with <paramref name="sources"/>.</param>
        /// <param name="sources">Optional, sources of the generated history items, matching any of them. Cannot be combined with <paramref name="source"/>.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="HistoryInfo{HistoryItem}"/>.</returns>
        public async Task<HistoryInfo<HistoryItem>> GetHistoryAsync(
            int? pageSize = null,
            string startAfterId = null,
            string voiceId = null,
            string modelId = null,
            long? dateBeforeUnix = null,
            long? dateAfterUnix = null,
            string sortDirection = null,
            string search = null,
            string source = null,
            IEnumerable<string> sources = null,
            CancellationToken cancellationToken = default)
        {
            var sourceList = sources?.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();

            if (!string.IsNullOrWhiteSpace(source) && sourceList is { Count: > 0 })
            {
                throw new ArgumentException("Cannot specify both 'source' and 'sources' parameters.", nameof(sources));
            }

            var parameters = new List<KeyValuePair<string, string>>();

            if (pageSize.HasValue)
            {
                parameters.Add(new KeyValuePair<string, string>("page_size", pageSize.Value.ToString(CultureInfo.InvariantCulture)));
            }

            if (!string.IsNullOrWhiteSpace(startAfterId))
            {
                parameters.Add(new KeyValuePair<string, string>("start_after_history_item_id", startAfterId));
            }

            if (!string.IsNullOrWhiteSpace(voiceId))
            {
                parameters.Add(new KeyValuePair<string, string>("voice_id", voiceId));
            }

            if (!string.IsNullOrWhiteSpace(modelId))
            {
                parameters.Add(new KeyValuePair<string, string>("model_id", modelId));
            }

            if (dateBeforeUnix.HasValue)
            {
                parameters.Add(new KeyValuePair<string, string>("date_before_unix", dateBeforeUnix.Value.ToString(CultureInfo.InvariantCulture)));
            }

            if (dateAfterUnix.HasValue)
            {
                parameters.Add(new KeyValuePair<string, string>("date_after_unix", dateAfterUnix.Value.ToString(CultureInfo.InvariantCulture)));
            }

            if (!string.IsNullOrWhiteSpace(sortDirection))
            {
                parameters.Add(new KeyValuePair<string, string>("sort_direction", sortDirection));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                parameters.Add(new KeyValuePair<string, string>("search", search));
            }

            if (!string.IsNullOrWhiteSpace(source))
            {
                parameters.Add(new KeyValuePair<string, string>("source", source));
            }

            if (sourceList is { Count: > 0 })
            {
                foreach (var sourceItem in sourceList)
                {
                    parameters.Add(new KeyValuePair<string, string>("sources", sourceItem));
                }
            }

            using var response = await GetAsync(GetUrl(string.Empty, parameters), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<HistoryInfo<HistoryItem>>(EnableDebug, cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Gets a history item by id.
        /// </summary>
        /// <param name="id"><see cref="HistoryItem.Id"/> or <see cref="VoiceClip.Id"/></param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="HistoryItem"/></returns>
        public async Task<HistoryItem> GetHistoryItemAsync(string id, CancellationToken cancellationToken = default)
        {
            using var response = await GetAsync(GetUrl($"/{id}"), cancellationToken);
            return await response.DeserializeAsync<HistoryItem>(EnableDebug, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Download audio of a history item.
        /// </summary>
        /// <param name="id"><see cref="HistoryItem.Id"/> or <see cref="VoiceClip.Id"/>.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="VoiceClip"/>.</returns>
        public async Task<VoiceClip> DownloadHistoryAudioAsync(string id, CancellationToken cancellationToken = default)
        {
            var historyItem = await GetHistoryItemAsync(id, cancellationToken).ConfigureAwait(false);
            return await DownloadHistoryAudioAsync(historyItem, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Download audio of a history item.
        /// </summary>
        /// <param name="historyItem"><see cref="HistoryItem"/>.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="VoiceClip"/>.</returns>
        public async Task<VoiceClip> DownloadHistoryAudioAsync(HistoryItem historyItem, CancellationToken cancellationToken = default)
        {
            var voice = await client.VoicesEndpoint.GetVoiceAsync(historyItem.VoiceId, cancellationToken: cancellationToken).ConfigureAwait(false);
            using var response = await GetAsync(GetUrl($"/{historyItem.Id}/audio"), cancellationToken).ConfigureAwait(false);
            await response.CheckResponseAsync(EnableDebug, cancellationToken);
            var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var memoryStream = new MemoryStream();
            byte[] clipData;

            try
            {
                await responseStream.CopyToAsync(memoryStream, cancellationToken).ConfigureAwait(false);
                clipData = memoryStream.ToArray();
            }
            finally
            {
                await responseStream.DisposeAsync().ConfigureAwait(false);
                await memoryStream.DisposeAsync().ConfigureAwait(false);
            }

            return new VoiceClip(historyItem.Id, historyItem.Text, voice, clipData);
        }

        /// <summary>
        /// Delete a history item by its id.
        /// </summary>
        /// <param name="id"><see cref="HistoryItem.Id"/> or <see cref="VoiceClip.Id"/>.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns>True, if history item was successfully deleted.</returns>
        public async Task<bool> DeleteHistoryItemAsync(string id, CancellationToken cancellationToken = default)
        {
            using var response = await DeleteAsync(GetUrl($"/{id}"), cancellationToken);
            await response.ReadAsStringAsync(EnableDebug, cancellationToken: cancellationToken);
            return response.IsSuccessStatusCode;
        }

        /// <summary>
        /// Download one or more history items.<br/>
        /// If no ids are specified, then the last 100 history items are downloaded.<br/>
        /// If one history item id is provided, we will return a single audio file.<br/>
        /// If more than one history item ids are provided multiple audio files will be downloaded.
        /// </summary>
        /// <param name="historyItemIds">Optional, One or more history item ids queued for download.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns>A list of voice clips downloaded by the request.</returns>
        public async Task<IReadOnlyList<VoiceClip>> DownloadHistoryItemsAsync(List<string> historyItemIds = null, CancellationToken cancellationToken = default)
        {
            historyItemIds ??= (await GetHistoryAsync(cancellationToken: cancellationToken)).HistoryItems.Select(item => item.Id).ToList();
            var clips = new ConcurrentBag<VoiceClip>();

            async Task DownloadItem(string id)
            {
                try
                {
                    var historyItem = await GetHistoryItemAsync(id, cancellationToken).ConfigureAwait(false);
                    var clip = await DownloadHistoryAudioAsync(historyItem, cancellationToken).ConfigureAwait(false);
                    clips.Add(clip);
                }
                catch (Exception e)
                {
                    Console.WriteLine(e);
                }
            }

            await Task.WhenAll(historyItemIds.Select(DownloadItem)).ConfigureAwait(false);
            return clips.ToList();
        }

        /// <summary>
        /// Downloads one or more history items in a single batch request via POST /v1/history/download.<br/>
        /// If one history item ID is provided, returns raw audio bytes.<br/>
        /// If multiple history item IDs are provided, returns raw ZIP archive bytes containing the audio files.
        /// </summary>
        /// <param name="historyItemIds">One or more history item IDs to download.</param>
        /// <param name="outputFormat">Optional, output format to transcode the audio files into (e.g. "wav").</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns>Raw audio or ZIP archive bytes.</returns>
        public async Task<byte[]> DownloadHistoryItemsBatchAsync(
            IEnumerable<string> historyItemIds,
            string outputFormat = null,
            CancellationToken cancellationToken = default)
        {
            var idList = historyItemIds?.Where(id => !string.IsNullOrWhiteSpace(id)).ToList();

            if (idList is not { Count: > 0 })
            {
                throw new ArgumentException("At least one history item ID must be provided.", nameof(historyItemIds));
            }

            var request = new HistoryDownloadRequest(idList, outputFormat);
            using var payload = JsonSerializer.Serialize(request, ElevenLabsClient.JsonSerializationOptions).ToJsonStringContent();
            using var response = await PostAsync(GetUrl("/download"), payload, cancellationToken).ConfigureAwait(false);
            await response.CheckResponseAsync(EnableDebug, payload, cancellationToken).ConfigureAwait(false);
            return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
