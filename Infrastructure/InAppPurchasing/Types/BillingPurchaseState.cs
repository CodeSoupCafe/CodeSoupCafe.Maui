namespace CodeSoupCafe.Maui.Infrastructure.InAppPurchasing.Types
{
  public enum BillingPurchaseState
  {
    Unspecified = 0,
    Purchased = 1,
    Pending = 2,
    Failed = 3,
    Cancelled = 4,
    NotAknowledged = 5,
    Restored = 6,
    Refunded = 7,
    Purchasing = 8,
    FreeTrial = 9,
    PaymentPending = 10,
    AlreadyOwned = 11,
    InsufficentQuantity = 12
  }
}