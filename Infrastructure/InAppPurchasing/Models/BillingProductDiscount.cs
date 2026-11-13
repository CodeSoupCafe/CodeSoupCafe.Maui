namespace CodeSoupCafe.Maui.Infrastructure.InAppPurchasing.Models
{
  public class BillingProductDiscount : NotifyPropertyChanged
  {
    private string? discountMethod;
    private string? discountType;
    private string? discountPrice;
    private string? discountFreeTrial;
    private string? discountCurrencyCode;
    private string? discountSubscriptionPeriod;
    private int? discountNumberOfPeriods;

    public string? DiscountPrice
    {
      get => discountPrice;
      set => SetProperty(ref discountPrice, value);
    }

    public string? DiscountFreeTrial
    {
      get => discountFreeTrial;
      set => SetProperty(ref discountFreeTrial, value);
    }
    
    public string? DiscountMethod
    {
      get => discountMethod;
      set => SetProperty(ref discountMethod, value);
    }

    public string? DiscountCurrencyCode
    {
      get => discountCurrencyCode;
      set => SetProperty(ref discountCurrencyCode, value);
    }

    public string? DiscountType
    {
      get => discountType;
      set => SetProperty(ref discountType, value);
    }

    public string? DiscountSubscriptionPeriod
    {
      get => discountSubscriptionPeriod;
      set => SetProperty(ref discountSubscriptionPeriod, value);
    }

    public int? DiscountNumberOfPeriods
    {
      get => discountNumberOfPeriods;
      set => SetProperty(ref discountNumberOfPeriods, value);
    }
  }
}
