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
    public class CartProperties
    {
        private static ShoppingCart BuildCart(Product[] products, int qty)
        {
            var cart = new ShoppingCart();
            foreach (var p in products)
            {
                cart.Add(p, qty);
            }
            return cart;
        }
        // Шаблон: P2 (Invariant) — загальна сума кошика завжди >= 0 і дорівнює сумі (Price * Quantity) усіх позицій
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void TotalPrice_is_always_non_negative_and_equals_items_sum(Product[] products)
        {
            int qty = ShopArbitraries.Quantity().Sample(1, 1).First();
            var cart = BuildCart(products, qty);

            decimal expectedTotal = cart.Items.Sum(i => i.Product.Price * i.Quantity);

            cart.TotalPrice().Should().BeGreaterThanOrEqualTo(0m);
            cart.TotalPrice().Should().Be(expectedTotal);
        }

        // Шаблон: P1 (Round-trip) — додавання нового товару та його видалення повертає суму й склад кошика
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public Property Add_then_remove_restore_cart_state_when(Product[] initialProducts, Product candidate)
        {
            var qtyGen = ShopArbitraries.Quantity();
            return Prop.ForAll(qtyGen.ToArbitrary(), qty =>
            {
                var cart = BuildCart(initialProducts, qty);
                var freshCandidate = candidate with { Id = $"TEMP_{candidate.Id}" };
                bool applicable = qty > 0;
                bool ok = true;

                if (applicable)
                {
                    decimal beforeTotal = cart.TotalPrice();
                    int beforeCount = cart.Items.Count;

                    cart.Add(freshCandidate, qty);
                    cart.Remove(freshCandidate.Id);

                    ok = cart.TotalPrice() == beforeTotal && cart.Items.Count == beforeCount;
                }

                return ok.When(applicable);
            });
        }

        // Шаблон: P4 (Different paths) — два додавання одного товару по qty дають ту саму кількість, що одне додавання 2 * qty
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Adding_same_product_twice_equals_single_add_of_double_quantity(Product product)
        {
            int qty = ShopArbitraries.Quantity().Sample(1, 1).First();

            var cartTwoAdds = new ShoppingCart();
            cartTwoAdds.Add(product, qty);
            cartTwoAdds.Add(product, qty);

            var cartOneAdd = new ShoppingCart();
            cartOneAdd.Add(product, qty * 2);

            int qtyTwoAdds = cartTwoAdds.Items.Single(i => i.Product.Id == product.Id).Quantity;
            int qtyOneAdd = cartOneAdd.Items.Single(i => i.Product.Id == product.Id).Quantity;

            qtyTwoAdds.Should().Be(qtyOneAdd);
            cartTwoAdds.TotalPrice().Should().Be(cartOneAdd.TotalPrice());

        }

        // Шаблон: P6 (Metamorphic) — додавання нового товару з ціною > 0 та qty > 0 збільшує загальну суму кошика
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public Property Adding_priced_product_increases_total_when(Product[] initialProducts, int baseQty, Product extra)
        {
            var qtyGen = ShopArbitraries.Quantity();
            return Prop.ForAll(qtyGen.ToArbitrary(), extraQty =>
            {
                var cart = BuildCart(initialProducts, 1);
                var distinctExtra = extra with { Id = $"NEW_{extra.Id}" };
                bool applicable = extra.Price > 0m && extraQty > 0;
                bool ok = true;

                if (applicable)
                {
                    decimal beforeTotal = cart.TotalPrice();
                    cart.Add(distinctExtra, extraQty);
                    ok = cart.TotalPrice() > beforeTotal;
                }

                return ok.When(applicable);
            });
        }

        // Шаблон: Перевірка винятку — спроба видалити відсутній у кошику товар кидає InvalidOperationException
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Remove_missing_product_throws_InvalidOperationException(Product[] initialProducts, Product missing)
        {
            var cart = BuildCart(initialProducts, 1);
            string missingId = $"MISSING_{missing.Id}";

            Action act = () => cart.Remove(missingId);

            act.Should().Throw<InvalidOperationException>();
        }
    }
}
