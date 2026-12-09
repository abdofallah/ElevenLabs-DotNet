// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace ElevenLabs.SingleUseToken
{
    /// <summary>
    /// Supported single-use token types for client-side WebSocket and Scribe integrations.
    /// </summary>
    public enum SingleUseTokenType
    {
        [EnumMember(Value = "realtime_scribe")]
        RealtimeScribe,

        [EnumMember(Value = "batch_scribe")]
        BatchScribe,

        [EnumMember(Value = "tts_websocket")]
        TtsWebsocket
    }

    internal static class SingleUseTokenTypeExtensions
    {
        internal static string ToApiString(this SingleUseTokenType tokenType) => tokenType switch
        {
            SingleUseTokenType.RealtimeScribe => "realtime_scribe",
            SingleUseTokenType.BatchScribe => "batch_scribe",
            SingleUseTokenType.TtsWebsocket => "tts_websocket",
            _ => throw new ArgumentOutOfRangeException(nameof(tokenType), tokenType, "Unsupported single-use token type.")
        };
    }

    /// <summary>
    /// Response containing a minted single-use token.
    /// </summary>
    public sealed class SingleUseTokenResponse
    {
        [JsonInclude]
        [JsonPropertyName("token")]
        public string Token { get; private set; }

        public static implicit operator string(SingleUseTokenResponse response) => response?.Token;

        public override string ToString() => Token;
    }
}
