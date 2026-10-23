using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace Application.DTO.Payment
{
    public class RazorpayPaymentLinkResponse
    {
        [JsonProperty("accept_partial")]
        public bool AcceptPartial { get; set; }

        [JsonProperty("amount")]
        public double Amount { get; set; }

        [JsonProperty("amount_paid")]
        public double AmountPaid { get; set; }

        [JsonProperty("callback_method")]
        public string CallbackMethod { get; set; } = string.Empty;

        [JsonProperty("callback_url")]
        public string CallbackUrl { get; set; } = string.Empty;

        [JsonProperty("cancelled_at")]
        public int CancelledAt { get; set; }

        [JsonProperty("created_at")]
        public int CreatedAt { get; set; }

        [JsonProperty("currency")]
        public string Currency { get; set; } = string.Empty;

        [JsonProperty("customer")]
        public CustomerDetail Customer { get; set; } = new();

        [JsonProperty("description")]
        public string Description { get; set; } = string.Empty;

        [JsonProperty("expire_by")]
        public int ExpireBy { get; set; }

        [JsonProperty("expired_at")]
        public int ExpiredAt { get; set; }

        [JsonProperty("first_min_partial_amount")]
        public double FirstMinPartialAmount { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("notes")]
        public object? Notes { get; set; }

        [JsonProperty("notify")]
        public Notification Notify { get; set; } = new();

        [JsonProperty("order_id")]
        public string OrderId { get; set; } = string.Empty;

        [JsonProperty("reference_id")]
        public string ReferenceId { get; set; } = string.Empty;

        [JsonProperty("reminder_enable")]
        public bool ReminderEnable { get; set; }

        [JsonProperty("reminders")]
        public List<object> Reminders { get; set; } = new();

        [JsonProperty("short_url")]
        public string ShortUrl { get; set; } = string.Empty;

        [JsonProperty("status")]
        public string Status { get; set; } = string.Empty;

        [JsonProperty("updated_at")]
        public int UpdatedAt { get; set; }

        [JsonProperty("upi_link")]
        public bool UpiLink { get; set; }

        [JsonProperty("user_id")]
        public string UserId { get; set; } = string.Empty;

        [JsonProperty("whatsapp_link")]
        public bool WhatsappLink { get; set; }
    }
}
