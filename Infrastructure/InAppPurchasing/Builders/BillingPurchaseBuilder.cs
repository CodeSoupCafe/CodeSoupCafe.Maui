namespace CodeSoupCafe.Maui.Infrastructure.InAppPurchasing.Builders
{
  using CodeSoupCafe.Maui.Infrastructure.InAppPurchasing.Models;
  using CodeSoupCafe.Maui.Infrastructure.InAppPurchasing.Types;
  using Plugin.InAppBilling;
  using System;

  public class BillingPurchaseBuilder
  {
    public static BillingPurchase Build(InAppBillingPurchase inAppBillingPurchase, bool isNonConsumable = false)
    {
      return new BillingPurchase
      {
        AutoRenewing = inAppBillingPurchase.AutoRenewing,
        ProductId = inAppBillingPurchase.ProductId,
        ConsumptionState = Enum.TryParse(inAppBillingPurchase.ConsumptionState.ToString(), out BillingPurchaseConsumptionState consumptionState) ? consumptionState : BillingPurchaseConsumptionState.NoYetConsumed,
        Id = inAppBillingPurchase.Id,
        IsAcknowledged = inAppBillingPurchase.IsAcknowledged ?? false,
        Payload = inAppBillingPurchase.Payload,
        PurchaseToken = inAppBillingPurchase.PurchaseToken,
        Quantity = inAppBillingPurchase.Quantity,
        State = Enum.TryParse(inAppBillingPurchase.State.ToString(), out BillingPurchaseState purchaseState) ? purchaseState : BillingPurchaseState.Unspecified,
        TransactionDateUtc = inAppBillingPurchase.TransactionDateUtc,
        IsNonConsumable = isNonConsumable
      };
    }
  }
}