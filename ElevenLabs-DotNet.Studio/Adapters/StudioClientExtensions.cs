// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;

namespace ElevenLabs.Studio
{
    /// <summary>
    /// Extension methods attaching the ElevenLabs Studio API to <see cref="ElevenLabsClient"/>.
    /// </summary>
    public static class StudioClientExtensions
    {
        /// <summary>
        /// Creates a <see cref="StudioEndpoint"/> bound to the provided <see cref="ElevenLabsClient"/>.
        /// </summary>
        public static StudioEndpoint Studio(this ElevenLabsClient client)
        {
            ArgumentNullException.ThrowIfNull(client);
            return new StudioEndpoint(client);
        }
    }
}
