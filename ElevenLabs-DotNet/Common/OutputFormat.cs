// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace ElevenLabs
{
    public enum OutputFormat
    {
        /// <summary>
        /// mp3 with 22.05kHz sample rate at 32kbps.
        /// </summary>
        MP3_22050_32,
        /// <summary>
        /// mp3 with 24kHz sample rate at 48kbps.
        /// </summary>
        MP3_24000_48,
        /// <summary>
        /// mp3 with 44.1kHz sample rate at 32kbps.
        /// </summary>
        MP3_44100_32,
        /// <summary>
        /// mp3 with 44.1kHz sample rate at 64kbps.
        /// </summary>
        MP3_44100_64,
        /// <summary>
        /// mp3 with 44.1kHz sample rate at 96kbps.
        /// </summary>
        MP3_44100_96,
        /// <summary>
        /// mp3 with 44.1kHz sample rate at 128kbps.
        /// </summary>
        /// <remarks>
        /// Default output format.
        /// </remarks>
        MP3_44100_128,
        /// <summary>
        /// mp3 with 44.1kHz sample rate at 192kbps.<br/>
        /// </summary>
        /// <remarks>
        /// Requires you to be subscribed to Creator tier or above.
        /// </remarks>
        MP3_44100_192,
        /// <summary>
        /// PCM format (S16LE) with 8kHz sample rate.
        /// </summary>
        PCM_8000,
        /// <summary>
        /// PCM format (S16LE) with 16kHz sample rate.
        /// </summary>
        PCM_16000,
        /// <summary>
        /// PCM format (S16LE) with 22.05kHz sample rate.
        /// </summary>
        PCM_22050,
        /// <summary>
        /// PCM format (S16LE) with 24kHz sample rate.
        /// </summary>
        PCM_24000,
        /// <summary>
        /// PCM format (S16LE) with 32kHz sample rate.
        /// </summary>
        PCM_32000,
        /// <summary>
        /// PCM format (S16LE) with 44.1kHz sample rate.
        /// </summary>
        /// <remarks>
        /// Requires you to be subscribed to Independent Publisher tier or above.
        /// </remarks>
        PCM_44100,
        /// <summary>
        /// PCM format (S16LE) with 48kHz sample rate.
        /// </summary>
        /// <remarks>
        /// Requires you to be subscribed to Independent Publisher tier or above.
        /// </remarks>
        PCM_48000,
        /// <summary>
        /// μ-law format (sometimes written mu-law, often approximated as u-law) with 8kHz sample rate.
        /// </summary>
        /// <remarks>
        /// Note that this format is commonly used for Twilio audio inputs.
        /// </remarks>
        Ulaw_8000,
        /// <summary>
        /// A-law format with 8kHz sample rate.
        /// </summary>
        Alaw_8000,
        /// <summary>
        /// Opus format with 48kHz sample rate at 32kbps.
        /// </summary>
        Opus_48000_32,
        /// <summary>
        /// Opus format with 48kHz sample rate at 64kbps.
        /// </summary>
        Opus_48000_64,
        /// <summary>
        /// Opus format with 48kHz sample rate at 96kbps.
        /// </summary>
        Opus_48000_96,
        /// <summary>
        /// Opus format with 48kHz sample rate at 128kbps.
        /// </summary>
        Opus_48000_128,
        /// <summary>
        /// Opus format with 48kHz sample rate at 192kbps.
        /// </summary>
        Opus_48000_192,
        /// <summary>
        /// WAV format with 8kHz sample rate.
        /// </summary>
        WAV_8000,
        /// <summary>
        /// WAV format with 16kHz sample rate.
        /// </summary>
        WAV_16000,
        /// <summary>
        /// WAV format with 22.05kHz sample rate.
        /// </summary>
        WAV_22050,
        /// <summary>
        /// WAV format with 24kHz sample rate.
        /// </summary>
        WAV_24000,
        /// <summary>
        /// WAV format with 32kHz sample rate.
        /// </summary>
        WAV_32000,
        /// <summary>
        /// WAV format with 44.1kHz sample rate.
        /// </summary>
        /// <remarks>
        /// Requires you to be subscribed to Pro tier or above.
        /// </remarks>
        WAV_44100,
        /// <summary>
        /// WAV format with 48kHz sample rate.
        /// </summary>
        /// <remarks>
        /// Requires you to be subscribed to Pro tier or above.
        /// </remarks>
        WAV_48000
    }
}
