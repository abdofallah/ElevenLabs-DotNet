// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace ElevenLabs.User
{
    public sealed class InvoiceDiscount
    {
        [JsonInclude]
        [JsonPropertyName("discount_percent_off")]
        public double? DiscountPercentOff { get; private set; }

        [JsonInclude]
        [JsonPropertyName("discount_amount_off")]
        public double? DiscountAmountOff { get; private set; }
    }
}
