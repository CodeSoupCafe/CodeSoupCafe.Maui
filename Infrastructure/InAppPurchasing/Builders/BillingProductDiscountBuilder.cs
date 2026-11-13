namespace CodeSoupCafe.Maui.Infrastructure.InAppPurchasing.Builders
{
  using CodeSoupCafe.Maui.Infrastructure.Extensions;
  using CodeSoupCafe.Maui.Infrastructure.InAppPurchasing.Models;
  using Plugin.InAppBilling;
  using System;
  using System.Globalization;

  public class BillingProductDiscountBuilder
  {
    public static BillingProductDiscount Build(InAppBillingProductDiscount inAppBillingProduct)
    {
      return Build(inAppBillingProduct.LocalizedPrice.ToString(),
         inAppBillingProduct.PaymentMode.ReplaceSpace(),
         inAppBillingProduct.Type.ReplaceSpace(),
         inAppBillingProduct.CurrencyCode,
         inAppBillingProduct.NumberOfPeriods,
         FormatSubscriptionPeriod(inAppBillingProduct.SubscriptionPeriod),
         null);
    }

    private static string? FormatSubscriptionPeriod(SubscriptionPeriod? period)
    {
      if (period == null)
        return null;

      return period.NumberOfUnits > 1 ? $"{period.NumberOfUnits} {period.Unit}s" : period.Unit.ToString();
    }

    public static BillingProductDiscount Build(
      string? discountPrice,
      string? discountMethod,
      string? discountType,
      string? discountCurrencyCode,
      int? discountNumberOfPeriods,
      string? discountSubscriptionPeriod,
      string? freeTrialPeriod)
    {
      return new BillingProductDiscount
      {
        DiscountPrice = discountPrice != null && !discountPrice.Contains(".") ? FormatPrice(discountPrice) : discountPrice,
        DiscountFreeTrial = freeTrialPeriod,
        DiscountMethod = discountMethod,
        DiscountType = discountType,
        DiscountCurrencyCode = discountCurrencyCode,
        DiscountNumberOfPeriods = discountNumberOfPeriods,
        DiscountSubscriptionPeriod = discountSubscriptionPeriod
      };
    }

    private static string? FormatPrice(string discountPrice)
    {
      NumberFormatInfo localFormat = (NumberFormatInfo)NumberFormatInfo.CurrentInfo.Clone();
      return int.Parse(discountPrice).ToString("c", localFormat);
    }
  }
}