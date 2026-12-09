// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Runtime.Serialization;

namespace ElevenLabs
{
    /// <summary>
    /// The format of input audio uploaded to Voice Changer or Audio Isolation endpoints.
    /// </summary>
    public enum AudioFileFormat
    {
        /// <summary>
        /// Standard encoded audio format (e.g., mp3, wav, ogg, etc.). Default.
        /// </summary>
        [EnumMember(Value = "other")]
        Other,

        /// <summary>
        /// 16-bit PCM at 16kHz, little-endian, single-channel, raw audio without container headers.
        /// </summary>
        [EnumMember(Value = "pcm_s16le_16")]
        PcmS16le16
    }

    internal static class AudioFileFormatExtensions
    {
        internal static string ToApiString(this AudioFileFormat format) => format switch
        {
            AudioFileFormat.PcmS16le16 => "pcm_s16le_16",
            _ => "other"
        };
    }
}
