// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;

namespace ElevenLabs
{
    public sealed class ElevenLabsClientSettings
    {
        internal const string WS = "ws://";
        internal const string WSS = "wss://";
        internal const string Http = "http://";
        internal const string Https = "https://";
        internal const string ElevenLabsDomain = "api.elevenlabs.io";

        /// <summary>
        /// Creates a new instance of <see cref="ElevenLabsClientSettings"/> for use with ElevenLabs API.
        /// </summary>
        public ElevenLabsClientSettings()
        {
            BaseRequestUrlFormat = $"{Https}{ElevenLabsDomain}/{{0}}/{{1}}";
            BaseWebSocketUrlFormat = $"{WSS}{ElevenLabsDomain}/{{0}}/{{1}}";
        }

        /// <summary>
        /// Creates a new instance of <see cref="ElevenLabsClientSettings"/> for use with ElevenLabs API.
        /// </summary>
        /// <param name="domain">Base api domain.</param>
        public ElevenLabsClientSettings(string domain)
        {
            if (string.IsNullOrWhiteSpace(domain))
            {
                domain = ElevenLabsDomain;
            }

            if (!domain.Contains('.') &&
                !domain.Contains(':'))
            {
                throw new ArgumentException($"You're attempting to pass a \"resourceName\" parameter to \"{nameof(domain)}\". Please specify \"resourceName:\" for this parameter in constructor.");
            }

            var protocol = Https;
            var wsProtocol = WSS;

            if (domain.StartsWith(Http, StringComparison.OrdinalIgnoreCase))
            {
                protocol = Http;
                wsProtocol = WS;
                domain = domain[Http.Length..];
            }
            else if (domain.StartsWith(Https, StringComparison.OrdinalIgnoreCase))
            {
                protocol = Https;
                wsProtocol = WSS;
                domain = domain[Https.Length..];
            }
            else if (domain.StartsWith(WS, StringComparison.OrdinalIgnoreCase))
            {
                protocol = Http;
                wsProtocol = WS;
                domain = domain[WS.Length..];
            }
            else if (domain.StartsWith(WSS, StringComparison.OrdinalIgnoreCase))
            {
                protocol = Https;
                wsProtocol = WSS;
                domain = domain[WSS.Length..];
            }

            domain = domain.TrimEnd('/');
            Domain = $"{protocol}{domain}";
            BaseRequestUrlFormat = $"{Domain}/{{0}}/{{1}}";
            BaseWebSocketUrlFormat = $"{wsProtocol}{domain}/{{0}}/{{1}}";
        }

        public string Domain { get; }

        internal string BaseRequestUrlFormat { get; }

        internal string BaseWebSocketUrlFormat { get; }

        // ReSharper disable once CollectionNeverUpdated.Local reserved for future use.
        private readonly Dictionary<string, string> defaultQueryParameters = new();

        internal IReadOnlyDictionary<string, string> DefaultQueryParameters => defaultQueryParameters;

        public static ElevenLabsClientSettings Default { get; } = new();
    }
}
