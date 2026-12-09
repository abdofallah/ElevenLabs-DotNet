// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;

namespace ElevenLabs.Agents
{
    /// <summary>
    /// Extension methods attaching the ElevenLabs Conversational AI &amp; Agents API to <see cref="ElevenLabsClient"/>.
    /// </summary>
    public static class AgentsClientExtensions
    {
        /// <summary>
        /// Creates an <see cref="AgentsEndpoint"/> bound to the provided <see cref="ElevenLabsClient"/>.
        /// </summary>
        public static AgentsEndpoint Agents(this ElevenLabsClient client)
        {
            ArgumentNullException.ThrowIfNull(client);
            return new AgentsEndpoint(client);
        }
    }
}
