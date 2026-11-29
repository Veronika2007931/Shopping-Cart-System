using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FsCheck.Xunit;
using Shopping_Cart_System.Domain;
using Shopping_Cart_System.Tests.Arbitraries;
using Xunit;
using FluentAssertions;
using FsCheck;
using FsCheck.Fluent;


namespace Shopping_Cart_System.Tests.Properties
{


    public class ItemProperties
    {
        // Шаблон: P1 (Round-trip) — збільшення на amount > 0 і зменшення на той самий amount повертає початкову кількість
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public Property Increase_then_decrease_restores_quantity_when(CartItem item)
        {
            var amountGen = ShopArbitraries.Quantity();
            var prop = Prop.ForAll(amountGen.ToArbitrary(), amount =>
            {
                bool applicable = amount > 0;
                bool ok = true;

                if (applicable)
                {
                    var copy = new CartItem(item.Product, item.Quantity);
                    int initialQty = copy.Quantity;

                    copy.Increase(amount);
                    copy.Decrease(amount);

                    ok = copy.Quantity == initialQty;
                }

                return ok.When(applicable);
            });

            return prop;
        }

        // Шаблон: P2 (Invariant) — валідний CartItem завжди зберігає додатну кількість >= 1
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Decrease_keeps_quantity_positive_when(CartItem item)
        {
            item.Quantity.Should().BeGreaterThan(0);
        }

        // Шаблон: Перевірка винятку — конструктор CartItem при quantity <= 0  кидає ArgumentException
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Constructor_with_non_positive_quantity_throws_ArgumentException(Product product)
        {
            var invalidQtyGen = ShopArbitraries.NonPositiveQuantityGen();
            var valuesToCheck = invalidQtyGen.Sample(1, 20).Append(0).Distinct();

            foreach (int invalidQty in valuesToCheck)
            {
                Action act = () => _ = new CartItem(product, invalidQty);
                act.Should().Throw<ArgumentException>();
            }
        }

        // Шаблон: Перевірка винятку — Decrease на величину >= поточної кількості кидає InvalidOperationException
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Decrease_below_one_throws_InvalidOperationException(CartItem item)
        {
            int excessiveDecrease = item.Quantity;

            Action act = () => item.Decrease(excessiveDecrease);

            act.Should().Throw<InvalidOperationException>();

        }
    }

}
