namespace FashionStore.Models.SePay
{
    public class SePayWebhookResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public bool AlreadyProcessed { get; set; }
        public int? OrderId { get; set; }
    }
}
