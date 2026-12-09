// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;

namespace ElevenLabs.Music
{
    /// <summary>
    /// Extension methods attaching the ElevenLabs Music API to <see cref="ElevenLabsClient"/>.
    /// </summary>
    public static class MusicClientExtensions
    {
        /// <summary>
        /// Creates a <see cref="MusicEndpoint"/> bound to the provided <see cref="ElevenLabsClient"/>.
        /// </summary>
        public static MusicEndpoint Music(this ElevenLabsClient client)
        {
            ArgumentNullException.ThrowIfNull(client);
            return new MusicEndpoint(client);
        }
    }
}
