using FluentAssertions;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Style_Thread.Architecture.Tests
{
    public class BusinessLogicUnitTests
    {
        [Theory]
        [InlineData(1000.0, 20.0, -1.0, 200.0, 800.0)]       // 20% off 1000 = 200 discount, 800 final
        [InlineData(1000.0, 50.0, 250.0, 250.0, 750.0)]      // 50% off 1000 capped at 250 = 250 discount
        [InlineData(500.0, 10.0, 100.0, 50.0, 450.0)]        // 10% off 500 = 50 (below cap 100)
        public void Coupon_Percentage_Discount_Should_Calculate_Correctly_With_Optional_Max_Cap(
            double subtotalD, double discountValueD, double maxDiscountD, double expectedDiscountD, double expectedFinalTotalD)
        {
            var subtotal = (decimal)subtotalD;
            var discountValue = (decimal)discountValueD;
            decimal? maxDiscountAmount = maxDiscountD >= 0 ? (decimal)maxDiscountD : null;
            var expectedDiscount = (decimal)expectedDiscountD;
            var expectedFinalTotal = (decimal)expectedFinalTotalD;

            var calculatedDiscount = Math.Round(subtotal * (discountValue / 100m), 2);
            if (maxDiscountAmount.HasValue && calculatedDiscount > maxDiscountAmount.Value)
            {
                calculatedDiscount = maxDiscountAmount.Value;
            }

            var finalTotal = Math.Max(0, subtotal - calculatedDiscount);

            calculatedDiscount.Should().Be(expectedDiscount);
            finalTotal.Should().Be(expectedFinalTotal);
        }

        [Fact]
        public void Coupon_Fixed_Discount_Should_Not_Exceed_Order_Subtotal()
        {
            var subtotal = 150m;
            var fixedDiscount = 200m;

            var calculatedDiscount = Math.Min(fixedDiscount, subtotal);
            var finalTotal = Math.Max(0, subtotal - calculatedDiscount);

            calculatedDiscount.Should().Be(150m);
            finalTotal.Should().Be(0m);
        }

        [Theory]
        [InlineData(5, true)]    // 5 days ago -> eligible (<= 15 days)
        [InlineData(14, true)]   // 14 days ago -> eligible (<= 15 days)
        [InlineData(15, true)]   // Exactly 15 days -> eligible
        [InlineData(16, false)]  // 16 days ago -> expired (> 15 days)
        [InlineData(30, false)]  // 30 days ago -> expired (> 15 days)
        public void Return_Window_Should_Enforce_15_Day_Policy(int daysSinceDelivery, bool expectedEligible)
        {
            var now = DateTime.UtcNow;
            var deliveryDate = now.AddDays(-daysSinceDelivery);
            var daysElapsed = (now - deliveryDate).TotalDays;
            var isEligible = daysElapsed <= 15.0;

            isEligible.Should().Be(expectedEligible);
        }

        [Fact]
        public void Product_Average_Rating_Should_Round_To_One_Decimal_Place()
        {
            var ratings = new List<int> { 5, 4, 3, 5, 4 };
            var average = Math.Round(ratings.Average(r => (double)r), 1);

            average.Should().Be(4.2);
        }
    }
}
