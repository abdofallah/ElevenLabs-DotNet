// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;

namespace ElevenLabs.Workspace
{
    /// <summary>
    /// Extension methods attaching the ElevenLabs Workspace API to <see cref="ElevenLabsClient"/>.
    /// </summary>
    public static class WorkspaceClientExtensions
    {
        /// <summary>
        /// Creates a <see cref="WorkspaceEndpoint"/> bound to the provided <see cref="ElevenLabsClient"/>.
        /// </summary>
        public static WorkspaceEndpoint Workspace(this ElevenLabsClient client)
        {
            ArgumentNullException.ThrowIfNull(client);
            return new WorkspaceEndpoint(client);
        }
    }
}
