// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Runtime.Serialization;

namespace ElevenLabs.Dubbing
{
    /// <summary>
    /// Lifecycle status of a dubbing project.
    /// </summary>
    public enum DubbingProjectStatus
    {
        [EnumMember(Value = "queued")]
        Queued,
        [EnumMember(Value = "preparing")]
        Preparing,
        [EnumMember(Value = "processing")]
        Processing,
        [EnumMember(Value = "ready")]
        Ready,
        [EnumMember(Value = "failed")]
        Failed
    }

    /// <summary>
    /// Lifecycle status of a dubbing language target.
    /// </summary>
    public enum DubbingLanguageStatus
    {
        [EnumMember(Value = "queued")]
        Queued,
        [EnumMember(Value = "processing")]
        Processing,
        [EnumMember(Value = "completed")]
        Completed,
        [EnumMember(Value = "stale")]
        Stale,
        [EnumMember(Value = "failed")]
        Failed
    }

    /// <summary>
    /// Sort direction for listing dubbing projects by creation time.
    /// </summary>
    public enum DubbingSortDirection
    {
        [EnumMember(Value = "ASCENDING")]
        Ascending,
        [EnumMember(Value = "DESCENDING")]
        Descending
    }
}
