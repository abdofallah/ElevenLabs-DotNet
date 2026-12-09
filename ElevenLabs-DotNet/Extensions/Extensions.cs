// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace ElevenLabs.Extensions
{
    public static class Extensions
    {
        public static int GetSampleRate(this OutputFormat format) => format switch
        {
            OutputFormat.Alaw_8000 or OutputFormat.PCM_8000 or OutputFormat.Ulaw_8000 or OutputFormat.WAV_8000 => 8000,
            OutputFormat.PCM_16000 or OutputFormat.WAV_16000 => 16000,
            OutputFormat.MP3_22050_32 or OutputFormat.PCM_22050 or OutputFormat.WAV_22050 => 22050,
            OutputFormat.MP3_24000_48 or OutputFormat.PCM_24000 or OutputFormat.WAV_24000 => 24000,
            OutputFormat.PCM_32000 or OutputFormat.WAV_32000 => 32000,
            OutputFormat.MP3_44100_32 or OutputFormat.MP3_44100_64 or OutputFormat.MP3_44100_96 or OutputFormat.MP3_44100_128 or OutputFormat.MP3_44100_192 or OutputFormat.PCM_44100 or OutputFormat.WAV_44100 => 44100,
            OutputFormat.Opus_48000_32 or OutputFormat.Opus_48000_64 or OutputFormat.Opus_48000_96 or OutputFormat.Opus_48000_128 or OutputFormat.Opus_48000_192 or OutputFormat.PCM_48000 or OutputFormat.WAV_48000 => 48000,
            _ => 44100
        };
    }
}
