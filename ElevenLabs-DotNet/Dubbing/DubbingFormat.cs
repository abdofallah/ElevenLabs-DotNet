// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Runtime.Serialization;

namespace ElevenLabs.Dubbing
{
    [Obsolete("Use DubbingProjectsEndpoint signed subtitle outputs instead.")]
    public enum DubbingFormat
    {
        [EnumMember(Value = "srt")]
        Srt,
        [EnumMember(Value = "webvtt")]
        WebVtt
    }
}
