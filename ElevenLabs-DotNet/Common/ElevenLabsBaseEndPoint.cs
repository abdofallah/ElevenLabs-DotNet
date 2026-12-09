// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs
{
    public abstract class ElevenLabsBaseEndPoint
    {
        protected ElevenLabsBaseEndPoint(ElevenLabsClient client)
            => this.client = client ?? throw new ArgumentNullException(nameof(client));

        // ReSharper disable once InconsistentNaming
        protected readonly ElevenLabsClient client;

        protected HttpClient HttpClient => client.Client;

        protected JsonSerializerOptions JsonSerializationOptions => ElevenLabsClient.JsonSerializationOptions;

        private bool enableDebug;

        /// <summary>
        /// Enables or disables the logging of all http responses of header and body information for this endpoint.<br/>
        /// WARNING! Enabling this in your production build, could potentially leak sensitive information!
        /// </summary>
        public bool EnableDebug
        {
            get => enableDebug || client.EnableDebug;
            set => enableDebug = value;
        }

        /// <summary>
        /// The root endpoint address.
        /// </summary>
        protected abstract string Root { get; }

        protected virtual string ApiVersion => "v1";

        /// <summary>
        /// Custom headers for this endpoint
        /// </summary>
        protected virtual IReadOnlyDictionary<string, IEnumerable<string>> Headers => null;

        protected Task<HttpResponseMessage> GetAsync(string uri, CancellationToken cancellationToken)
            => SendAsync(new(HttpMethod.Get, uri), cancellationToken);

        protected Task<HttpResponseMessage> PostAsync(string uri, HttpContent content, CancellationToken cancellationToken)
        {
            var message = new HttpRequestMessage(HttpMethod.Post, uri);
            message.Content = content;
            return SendAsync(message, cancellationToken);
        }

        protected Task<HttpResponseMessage> PutAsync(string uri, HttpContent content, CancellationToken cancellationToken)
        {
            var message = new HttpRequestMessage(HttpMethod.Put, uri);
            message.Content = content;
            return SendAsync(message, cancellationToken);
        }

        protected Task<HttpResponseMessage> PatchAsync(string uri, HttpContent content, CancellationToken cancellationToken)
        {
            var message = new HttpRequestMessage(HttpMethod.Patch, uri);
            message.Content = content;
            return SendAsync(message, cancellationToken);
        }

        protected Task<HttpResponseMessage> DeleteAsync(string uri, CancellationToken cancellationToken)
            => SendAsync(new(HttpMethod.Delete, uri), cancellationToken);

        protected Task<HttpResponseMessage> DeleteAsync(string uri, HttpContent content, CancellationToken cancellationToken)
        {
            var message = new HttpRequestMessage(HttpMethod.Delete, uri);
            message.Content = content;
            return SendAsync(message, cancellationToken);
        }

        protected Task<Stream> GetStreamAsync(string uri, CancellationToken cancellationToken)
            => HttpClient.GetStreamAsync(uri, cancellationToken);

        protected Task<HttpResponseMessage> SendAsync(HttpRequestMessage message, CancellationToken cancellationToken)
            => SendAsync(message, HttpCompletionOption.ResponseContentRead, cancellationToken);

        protected Task<HttpResponseMessage> SendAsync(HttpRequestMessage message, HttpCompletionOption completionOption, CancellationToken cancellationToken)
        {
            if (Headers is { Count: not 0 })
            {
                foreach (var header in Headers)
                {
                    message.Headers.Add(header.Key, header.Value);
                }
            }

            return HttpClient.SendAsync(message, completionOption, cancellationToken);
        }

        protected Task<HttpResponseMessage> GetServerSentEventStreamAsync(string uri, CancellationToken cancellationToken)
            => ServerSentEventStreamAsync(new HttpRequestMessage(HttpMethod.Get, uri), cancellationToken);

        protected Task<HttpResponseMessage> PostServerSentEventStreamAsync(string uri, HttpContent content, CancellationToken cancellationToken)
        {
            var message = new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = content
            };
            return ServerSentEventStreamAsync(message, cancellationToken);
        }

        protected Task<HttpResponseMessage> ServerSentEventStreamAsync(HttpRequestMessage message, CancellationToken cancellationToken)
            => SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        protected StringContent CreateJsonContent<T>(T payload)
            => JsonSerializer.Serialize(payload, JsonSerializationOptions).ToJsonStringContent();

        protected Task CheckResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken, [CallerMemberName] string methodName = null)
            => response.CheckResponseAsync(EnableDebug, cancellationToken, methodName);

        protected Task CheckResponseAsync(HttpResponseMessage response, HttpContent requestContent, CancellationToken cancellationToken, [CallerMemberName] string methodName = null)
            => response.CheckResponseAsync(EnableDebug, requestContent, cancellationToken, methodName);

        protected Task<string> ReadAsStringAsync(HttpResponseMessage response, CancellationToken cancellationToken, [CallerMemberName] string methodName = null)
            => response.ReadAsStringAsync(EnableDebug, cancellationToken, methodName);

        protected Task<string> ReadAsStringAsync(HttpResponseMessage response, HttpContent requestContent, CancellationToken cancellationToken, [CallerMemberName] string methodName = null)
            => response.ReadAsStringAsync(EnableDebug, requestContent, cancellationToken, methodName);

        protected Task<T> DeserializeAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
            => response.DeserializeAsync<T>(EnableDebug, cancellationToken);

        protected Task<T> DeserializeAsync<T>(HttpResponseMessage response, HttpContent requestContent, CancellationToken cancellationToken)
            => response.DeserializeAsync<T>(EnableDebug, requestContent, cancellationToken);

        protected Task AppendFileToFormAsync(MultipartFormDataContent content, string name, Stream stream, string fileName, MediaTypeHeaderValue mediaType = null, CancellationToken cancellationToken = default)
            => content.AppendFileToFormAsync(name, stream, fileName, mediaType, cancellationToken);

        /// <summary>
        /// Gets the full formatted url for the API endpoint.
        /// </summary>
        /// <param name="endpoint">The endpoint url.</param>
        /// <param name="queryParameters">Optional, parameters to add to the endpoint.</param>
        protected string GetUrl(string endpoint = "", Dictionary<string, string> queryParameters = null)
            => GetEndpoint(client.Settings.BaseRequestUrlFormat, endpoint, queryParameters);

        /// <summary>
        /// Builds the full formatted url for the API endpoint with URL-encoded query parameters, supporting repeated keys.
        /// </summary>
        /// <param name="endpoint">The endpoint path relative to <see cref="Root"/>.</param>
        /// <param name="queryParameters">Optional, query parameters to append.</param>
        protected string BuildUrl(string endpoint = "", IEnumerable<KeyValuePair<string, string>> queryParameters = null)
            => BuildEndpoint(client.Settings.BaseRequestUrlFormat, endpoint, queryParameters);

        protected string GetWebsocketUri(string endpoint = "", Dictionary<string, string> queryParameters = null)
            => GetEndpoint(client.Settings.BaseWebSocketUrlFormat, endpoint, queryParameters);

        protected string BuildWebsocketUri(string endpoint = "", IEnumerable<KeyValuePair<string, string>> queryParameters = null)
            => BuildEndpoint(client.Settings.BaseWebSocketUrlFormat, endpoint, queryParameters);

        private string GetEndpoint(string baseUrlFormat, string endpoint = "", Dictionary<string, string> queryParameters = null)
        {
            var result = string.Format(baseUrlFormat, ApiVersion, $"{Root}{endpoint}");

            foreach (var defaultQueryParameter in client.Settings.DefaultQueryParameters)
            {
                queryParameters ??= new Dictionary<string, string>();
                queryParameters.Add(defaultQueryParameter.Key, defaultQueryParameter.Value);
            }

            if (queryParameters is { Count: not 0 })
            {
                result += $"?{string.Join('&', queryParameters.Select(parameter => $"{parameter.Key}={parameter.Value}"))}";
            }

            return result;
        }

        private string BuildEndpoint(string baseUrlFormat, string endpoint = "", IEnumerable<KeyValuePair<string, string>> queryParameters = null)
        {
            var result = string.Format(baseUrlFormat, ApiVersion, $"{Root}{endpoint}");
            var allParams = new List<KeyValuePair<string, string>>();

            if (queryParameters != null)
            {
                foreach (var parameter in queryParameters)
                {
                    if (!string.IsNullOrEmpty(parameter.Key) && parameter.Value != null)
                    {
                        allParams.Add(parameter);
                    }
                }
            }

            foreach (var defaultQueryParameter in client.Settings.DefaultQueryParameters)
            {
                allParams.Add(defaultQueryParameter);
            }

            if (allParams.Count > 0)
            {
                result += $"?{string.Join('&', allParams.Select(parameter => $"{Uri.EscapeDataString(parameter.Key)}={Uri.EscapeDataString(parameter.Value)}"))}";
            }

            return result;
        }
    }
}
