namespace CodeSoupCafe.Maui.Infrastructure.InAppPurchasing.Builders
{
  using CodeSoupCafe.Maui.Infrastructure.Extensions;
  using CodeSoupCafe.Maui.Infrastructure.InAppPurchasing.Models;
  using Plugin.InAppBilling;
  using System.Linq;
  using System.Text.RegularExpressions;

  public class BillingProductBuilder
  {
    public static BillingProduct Build(InAppBillingProduct inAppBillingProduct, bool? isSubscription)
    {
      var newBillingProduct = new BillingProduct
      {
        CurrencyCode = inAppBillingProduct.CurrencyCode,
        Description = inAppBillingProduct.Description,
        LocalizedPrice = inAppBillingProduct.LocalizedPrice,
        MicrosPrice = inAppBillingProduct.MicrosPrice,
        Name = inAppBillingProduct.Name ?? Regex.Replace(inAppBillingProduct.ProductId.Replace("_", " "), "(\b[a-z])", x => x.Value.ToUpper()),
        ProductId = inAppBillingProduct.ProductId,
        IsSubscription = isSubscription,
      };

      if (inAppBillingProduct.AppleExtras is InAppBillingProductAppleExtras appleExtras)
      {
        newBillingProduct.SubscriptionPeriod = appleExtras.SubscriptionPeriod.ToString();

        if (appleExtras.IntroductoryOffer is InAppBillingProductDiscount discountDetails)
        {
          newBillingProduct.HasIntroductoryPrice = true;
          newBillingProduct.IntroductaryOffer = BillingProductDiscountBuilder.Build(discountDetails);
        }
        else if (appleExtras.Discounts.FirstOrDefault() is InAppBillingProductDiscount discountDetailsExtra)
        {
          newBillingProduct.HasIntroductoryPrice = true;
          newBillingProduct.IntroductaryOffer = BillingProductDiscountBuilder.Build(discountDetailsExtra);
        }
      }
      else if (inAppBillingProduct.AndroidExtras is InAppBillingProductAndroidExtras androidExtras
        && androidExtras.SubscriptionOfferDetails?.FirstOrDefault() is SubscriptionOfferDetail offerDetail
        && offerDetail.PricingPhases?.Count > 0)
      {
        // Billing Library 5+ models subscriptions as offers with pricing phases:
        // the base recurring price is the last phase; free-trial/introductory phases precede it.
        var basePhase = offerDetail.PricingPhases[offerDetail.PricingPhases.Count - 1];
        newBillingProduct.SubscriptionPeriod = basePhase.BillingPeriod;

        var trialPhase = offerDetail.PricingPhases.FirstOrDefault(p => p.PriceAmountMicros == 0);
        var introPhase = offerDetail.PricingPhases.FirstOrDefault(p => p.PriceAmountMicros > 0 && !ReferenceEquals(p, basePhase));

        if (introPhase != null || trialPhase != null)
        {
          newBillingProduct.HasIntroductoryPrice = true;
          newBillingProduct.IntroductaryOffer = BillingProductDiscountBuilder.Build(
            introPhase?.FormattedPrice,
            null,
            ProductDiscountType.Introductory.ReplaceSpace(),
            introPhase?.PriceCurrencyCode,
            introPhase?.BillingCycleCount,
            introPhase?.BillingPeriod,
            trialPhase?.BillingPeriod);
        }
      }
      else if (inAppBillingProduct.WindowsExtras is InAppBillingProductWindowsExtras windowsExtras)
      {
      }

      return newBillingProduct;
    }
  }
}