// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.SingleUseToken
{
    /// <summary>
    /// Access to the Single-Use Token API for minting short-lived tokens for browser and client-side integrations.
    /// </summary>
    public sealed class SingleUseTokenEndpoint : ElevenLabsBaseEndPoint
    {
        public SingleUseTokenEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "single-use-token";

        /// <summary>
        /// Generates a single-use token for a client-side session (<c>POST /v1/single-use-token/{token_type}</c>).
        /// </summary>
        /// <param name="tokenType">The <see cref="SingleUseTokenType"/> to mint.</param>
        /// <param name="maxSessionDurationSeconds">Optional maximum session duration in seconds (must be greater than 0).</param>
        /// <param name="cancellationToken">Optional <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="SingleUseTokenResponse"/> containing the single-use token.</returns>
        public async Task<SingleUseTokenResponse> CreateSingleUseTokenAsync(
            SingleUseTokenType tokenType,
            int? maxSessionDurationSeconds = null,
            CancellationToken cancellationToken = default)
        {
            if (maxSessionDurationSeconds.HasValue && maxSessionDurationSeconds.Value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxSessionDurationSeconds), "Maximum session duration must be greater than 0.");
            }

            Dictionary<string, string> parameters = null;

            if (maxSessionDurationSeconds.HasValue)
            {
                parameters = new Dictionary<string, string>
                {
                    { "max_session_duration_seconds", maxSessionDurationSeconds.Value.ToString() }
                };
            }

            using var response = await PostAsync(GetUrl($"/{tokenType.ToApiString()}", parameters), null, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<SingleUseTokenResponse>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }
    }
}
