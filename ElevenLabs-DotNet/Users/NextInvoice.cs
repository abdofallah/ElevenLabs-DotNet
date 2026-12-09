// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.User
{
    public sealed class NextInvoice
    {
        [JsonInclude]
        [JsonPropertyName("amount_due_cents")]
        public double AmountDueCents { get; private set; }

        [JsonInclude]
        [JsonPropertyName("subtotal_cents")]
        public int? SubtotalCents { get; private set; }

        [JsonInclude]
        [JsonPropertyName("tax_cents")]
        public int? TaxCents { get; private set; }

        [JsonInclude]
        [JsonPropertyName("discount_percent_off")]
        public double? DiscountPercentOff { get; private set; }

        [JsonInclude]
        [JsonPropertyName("discount_amount_off")]
        public double? DiscountAmountOff { get; private set; }

        [JsonInclude]
        [JsonPropertyName("discounts")]
        public IReadOnlyList<InvoiceDiscount> Discounts { get; private set; }

        [JsonInclude]
        [JsonPropertyName("next_payment_attempt_unix")]
        public int NextPaymentAttemptUnix { get; private set; }

        [JsonIgnore]
        public DateTime NextPaymentAttempt => DateTimeOffset.FromUnixTimeSeconds(NextPaymentAttemptUnix).DateTime;

        [JsonInclude]
        [JsonPropertyName("payment_intent_status")]
        public string PaymentIntentStatus { get; private set; }

        [JsonInclude]
        [JsonPropertyName("payment_intent_statusses")]
        public IReadOnlyList<string> PaymentIntentStatuses { get; private set; }
    }
}
