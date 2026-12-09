// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace ElevenLabs.Models
{
    public sealed class ModelRates
    {
        [JsonInclude]
        [JsonPropertyName("character_cost_multiplier")]
        public double CharacterCostMultiplier { get; private set; }

        [JsonInclude]
        [JsonPropertyName("cost_discount_multiplier")]
        public double CostDiscountMultiplier { get; private set; } = 1.0;
    }
}
