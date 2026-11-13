using CodeSoupCafe.Maui.Infrastructure.Views;
using System.Collections.Generic;

namespace CodeSoupCafe.Maui.Infrastructure.InAppPurchasing.Models
{
  public class BillingProduct : NotifyPropertyChanged
  {
    private string? currencyCode;
    private string? description;
    private string? descriptionExtra;
    private bool hasIntroductoryPrice;
    private string? localizedPrice;
    private long microsIntroductoryPrice;
    private long microsPrice;
    private string? name;
    private string? productId;
    private string? subscriptionPeriod;
    private bool isPurchased;
    private BillingProductDiscount? introductaryOffer;
    private List<BillingProductDiscount>? productDiscounts;
    private bool? isSubscription;

    public BillingProductDiscount? IntroductaryOffer
    {
      get => introductaryOffer;
      set => SetProperty(ref introductaryOffer, value);
    }

    public List<BillingProductDiscount>? ProductDiscounts
    {
      get => productDiscounts;
      set => SetProperty(ref productDiscounts, value);
    }

    public string? CurrencyCode
    {
      get => currencyCode;
      set => SetProperty(ref currencyCode, value);
    }

    public string? Description
    {
      get => description;
      set => SetProperty(ref description, value);
    }

    public string? DescriptionExtra
    {
      get => descriptionExtra;
      set => SetProperty(ref descriptionExtra, value);
    }

    public bool HasIntroductoryPrice
    {
      get => hasIntroductoryPrice;
      set => SetProperty(ref hasIntroductoryPrice, value);
    }

    public string? LocalizedPrice
    {
      get => localizedPrice;
      set => SetProperty(ref localizedPrice, value);
    }

    public long MicrosIntroductoryPrice
    {
      get => microsIntroductoryPrice;
      set => SetProperty(ref microsIntroductoryPrice, value);
    }

    public long MicrosPrice
    {
      get => microsPrice;
      set => SetProperty(ref microsPrice, value);
    }

    public string? Name
    {
      get => name;
      set => SetProperty(ref name, value);
    }

    public string? ProductId
    {
      get => productId;
      set => SetProperty(ref productId, value);
    }

    public string? SubscriptionPeriod
    {
      get => subscriptionPeriod;
      set => SetProperty(ref subscriptionPeriod, value);
    }

    public bool IsPurchased
    {
      get => isPurchased;
      set => SetProperty(ref isPurchased, value);
    }

    public bool? IsSubscription
    {
      get => isSubscription;
      set => SetProperty(ref isSubscription, value);
    }

  }
}