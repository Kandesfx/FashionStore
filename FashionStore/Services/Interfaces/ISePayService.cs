using FashionStore.Models.SePay;
using FashionStore.Models.ViewModels;

namespace FashionStore.Services.Interfaces
{
    public interface ISePayService
    {
        SePayPaymentViewModel CreatePaymentViewModel(int orderId, decimal amount);
        bool ValidateWebhookApiKey(string authorizationHeader);
        int? ExtractOrderId(SePayWebhookPayload payload);
        SePayWebhookResult ProcessWebhook(SePayWebhookPayload payload);
    }
}
