using NUnit.Framework;
using MirLustr;
using System;

namespace MirLustr.Tests
{
    [TestFixture]
    public class CartItemTests
    {
        [Test]
        public void TotalPrice_ShouldReturnCorrectTotal_WhenPriceAndQuantityAreValid()
        {
            // Arrange
            var product = new Product { Price = 1000m };
            var cartItem = new CartItem { Product = product, Quantity = 5 };

            // Act
            var result = cartItem.TotalPrice;

            // Assert
            Assert.That(result, Is.EqualTo(5000m));
        }
    }

    [TestFixture]
    public class ProductTests
    {
        [Test]
        public void Profit_ShouldReturnCorrectProfit_WhenPriceAndPurchasePriceAreValid()
        {
            // Arrange
            var product = new Product { Price = 1000m, PurchasePrice = 700m };

            // Act
            var result = product.Profit;

            // Assert
            Assert.That(result, Is.EqualTo(300m));
        }

        [Test]
        public void ProfitPercent_ShouldReturnCorrectPercentage_WhenPurchasePriceExists()
        {
            // Arrange
            var product = new Product { Price = 1000m, PurchasePrice = 800m };

            // Act
            var result = product.ProfitPercent;

            // Assert
            Assert.That(result, Is.EqualTo(25m));
        }

        [Test]
        public void ProfitPercent_ShouldReturnZero_WhenPurchasePriceIsNull()
        {
            // Arrange
            var product = new Product { Price = 1000m, PurchasePrice = null };

            // Act
            var result = product.ProfitPercent;

            // Assert
            Assert.That(result, Is.EqualTo(0m));
        }
    }
}