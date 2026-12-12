namespace FashionStore.Models.ViewModels
{
    public class SePayPaymentViewModel
    {
        public int OrderId { get; set; }
        public string OrderCode { get; set; }
        public decimal Amount { get; set; }
        public string BankCode { get; set; }
        public string AccountNumber { get; set; }
        public string AccountName { get; set; }
        public string TransferContent { get; set; }
        public string QrCodeUrl { get; set; }
        public bool IsConfigured { get; set; }
        public string ConfigWarning { get; set; }
    }
}
