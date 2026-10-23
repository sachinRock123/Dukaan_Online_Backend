using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace Application.DTO.Payment
{
    public class RazorpayPaymentLinkRequest
    {
        [JsonProperty("amount")]
        public double Amount { get; set; }

        [JsonProperty("currency")]
        public string Currency { get; set; } = string.Empty;

        [JsonProperty("accept_partial")]
        public bool AcceptPartial { get; set; }

        [JsonProperty("expire_by")]
        public int ExpireBy { get; set; }

        [JsonProperty("reference_id")]
        public string ReferenceId { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string Description { get; set; } = string.Empty;

        [JsonProperty("customer")]
        public CustomerDetail Customer { get; set; } = new();

        [JsonProperty("notify")]
        public Notification Notify { get; set; } = new();

        [JsonProperty("reminder_enable")]
        public bool ReminderEnable { get; set; }

        [JsonProperty("callback_url")]
        public string CallbackUrl { get; set; } = string.Empty;

        [JsonProperty("callback_method")]
        public string CallbackMethod { get; set; } = string.Empty;
    }

    public class CustomerDetail
    {
        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("contact")]
        public string Contact { get; set; } = string.Empty;

        [JsonProperty("email")]
        public string Email { get; set; } = string.Empty;
    }

    public class Notification
    {
        [JsonProperty("sms")]
        public bool Sms { get; set; }

        [JsonProperty("email")]
        public bool Email { get; set; }
    }
}
