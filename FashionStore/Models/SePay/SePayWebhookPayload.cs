using Newtonsoft.Json;

namespace FashionStore.Models.SePay
{
    /// <summary>
    /// Payload JSON từ SePay Webhook gửi về khi có biến động số dư
    /// </summary>
    public class SePayWebhookPayload
    {
        [JsonProperty("id")]
        public long Id { get; set; }

        [JsonProperty("gateway")]
        public string Gateway { get; set; }

        [JsonProperty("transactionDate")]
        public string TransactionDate { get; set; }

        [JsonProperty("accountNumber")]
        public string AccountNumber { get; set; }

        [JsonProperty("subAccount")]
        public string SubAccount { get; set; }

        [JsonProperty("code")]
        public string Code { get; set; }

        [JsonProperty("content")]
        public string Content { get; set; }

        [JsonProperty("transferType")]
        public string TransferType { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("transferAmount")]
        public decimal TransferAmount { get; set; }

        [JsonProperty("accumulated")]
        public decimal Accumulated { get; set; }

        [JsonProperty("referenceCode")]
        public string ReferenceCode { get; set; }
    }
}
