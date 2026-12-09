// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.User
{
    /// <summary>
    /// Access to your user account information.
    /// </summary>
    public sealed class UserEndpoint : ElevenLabsBaseEndPoint
    {
        public UserEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "user";

        /// <summary>
        /// Gets information about your user account.
        /// </summary>
        /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
        public Task<UserInfo> GetUserInfoAsync(CancellationToken cancellationToken)
            => GetUserInfoAsync(includePicture: null, cancellationToken);

        /// <summary>
        /// Gets information about your user account.
        /// </summary>
        /// <param name="includePicture">Optional, whether to include the photo from the user's sign-in provider.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        public async Task<UserInfo> GetUserInfoAsync(bool? includePicture = null, CancellationToken cancellationToken = default)
        {
            Dictionary<string, string> parameters = null;

            if (includePicture.HasValue)
            {
                parameters = new Dictionary<string, string>
                {
                    { "include_picture", includePicture.Value ? "true" : "false" }
                };
            }

            using var response = await GetAsync(GetUrl(queryParameters: parameters), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<UserInfo>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Gets your subscription info.
        /// </summary>
        public async Task<SubscriptionInfo> GetSubscriptionInfoAsync(CancellationToken cancellationToken = default)
        {
            using var response = await GetAsync(GetUrl("/subscription"), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<SubscriptionInfo>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }
    }
}
