using FluentAssertions;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Shopping_Cart_System.Domain;
using Shopping_Cart_System.Tests.Arbitraries;

namespace Shopping_Cart_System.Tests.Properties;

public class RepositoryProperties
{
    // Шаблон: P5 (Oracle / Оракул) — збереження кошика через CartService дає той самий стан репозиторію, що й прямий Save
    [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
    public Property SaveCart_produces_same_repository_state_as_direct_Save(Product[] products)
    {
        var qtyGen = ShopArbitraries.Quantity();

        return Prop.ForAll(qtyGen.ToArbitrary(), qty =>
        {
            bool applicable = qty > 0;
            bool ok = true;

            if (applicable)
            {
                var cartForService = new ShoppingCart();
                var cartForDirect = new ShoppingCart();

                foreach (var p in products)
                {
                    cartForService.Add(p, qty);
                    cartForDirect.Add(p, qty);
                }

                var repoFromService = new InMemoryCartRepository();
                var service = new CartService(repoFromService);
                service.SaveCart(cartForService);

                var repoDirect = new InMemoryCartRepository();
                repoDirect.Save(cartForDirect);

                repoFromService.All().Count.Should().Be(repoDirect.All().Count);
                repoFromService.All().Single().TotalPrice().Should().Be(repoDirect.All().Single().TotalPrice());
                repoFromService.All().Single().Items.Count.Should().Be(repoDirect.All().Single().Items.Count);
            }

            return ok.When(applicable);
        });
    }
}