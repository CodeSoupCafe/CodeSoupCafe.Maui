namespace CodeSoupCafe.Maui.Infrastructure.InAppPurchasing.Models
{
  using CodeSoupCafe.Maui.Infrastructure.InAppPurchasing.Types;
  using System;

  [Serializable]
  public class BillingPurchase
  {
    public bool? AutoRenewing { get; set; }
    public BillingPurchaseConsumptionState? ConsumptionState { get; set; }
    public string? Id { get; set; }
    public string? Payload { get; set; }
    public string? ProductId { get; set; }
    public string? PurchaseToken { get; set; }
    public bool? IsPurchased => State == BillingPurchaseState.Purchased
      || State == BillingPurchaseState.Restored;
    //&& IsNonConsumable;
    public BillingPurchaseState? State { get; set; }
    public DateTime? TransactionDateUtc { get; set; }
    public int? Quantity { get; set; }
    public bool IsAcknowledged { get; set; }
    public bool IsNonConsumable { get; set; }
  }
}