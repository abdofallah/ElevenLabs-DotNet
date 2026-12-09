// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace ElevenLabs.User
{
    public sealed class Price
    {
        [JsonInclude]
        [JsonPropertyName("amount")]
        public string Amount { get; private set; }

        [JsonInclude]
        [JsonPropertyName("currency")]
        public string Currency { get; private set; }
    }
}
