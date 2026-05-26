using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Nop.Data;
using Nop.Plugin.Widgets.BannerManagement.Domain;
using Nop.Plugin.Widgets.BannerManagement.Services;
using Nop.Services.Media;
using NUnit.Framework;

namespace Nop.Tests.Nop.Plugins.Tests.BannerManagement;

[TestFixture]
public class BannerServiceTests
{
    private static BannerService CreateService(IList<Banner> banners)
    {
        var repository = new Mock<IRepository<Banner>>();
        repository.Setup(x => x.GetAllAsync(It.IsAny<Func<IQueryable<Banner>, IQueryable<Banner>>>(), null, true))
            .ReturnsAsync((Func<IQueryable<Banner>, IQueryable<Banner>> func, Func<Nop.Core.Caching.ICacheKeyService, Nop.Core.Caching.CacheKey> _, bool __) =>
            {
                var query = banners.AsQueryable();
                return (func == null ? query : func(query)).ToList();
            });

        return new BannerService(repository.Object, NullLogger<BannerService>.Instance, Mock.Of<IPictureService>());
    }

    [Test]
    public async Task GetActiveBannersByPageAsync_ShouldFilterByPageStatusAndDateWindow()
    {
        var now = DateTime.UtcNow;
        var service = CreateService(new List<Banner>
        {
            new() { Id = 1, Title = "Shown", PageName = BannerPageName.Home, IsActive = true, DisplayOrder = 2, UpdatedOnUtc = now },
            new() { Id = 2, Title = "Wrong page", PageName = BannerPageName.Product, IsActive = true, DisplayOrder = 1, UpdatedOnUtc = now },
            new() { Id = 3, Title = "Inactive", PageName = BannerPageName.Home, IsActive = false, DisplayOrder = 1, UpdatedOnUtc = now },
            new() { Id = 4, Title = "Future", PageName = BannerPageName.Home, IsActive = true, StartDateUtc = now.AddHours(1), DisplayOrder = 1, UpdatedOnUtc = now },
            new() { Id = 5, Title = "Expired", PageName = BannerPageName.Home, IsActive = true, EndDateUtc = now.AddHours(-1), DisplayOrder = 1, UpdatedOnUtc = now },
            new() { Id = 6, Title = "First", PageName = BannerPageName.Home, IsActive = true, DisplayOrder = 1, UpdatedOnUtc = now.AddMinutes(1) }
        });

        var result = await service.GetActiveBannersByPageAsync(BannerPageName.Home);

        result.Select(x => x.Id).Should().BeEquivalentTo(new[] { 6, 1 }, options => options.WithStrictOrdering());
    }

    [Test]
    public void IsBannerCurrentlyPublished_ShouldRespectDateBoundaries()
    {
        var service = CreateService(new List<Banner>());
        var now = DateTime.UtcNow;

        service.IsBannerCurrentlyPublished(new Banner { IsActive = true, StartDateUtc = now.AddMinutes(-1), EndDateUtc = now.AddMinutes(1) }, now)
            .Should().BeTrue();
        service.IsBannerCurrentlyPublished(new Banner { IsActive = true, StartDateUtc = now.AddMinutes(1) }, now)
            .Should().BeFalse();
        service.IsBannerCurrentlyPublished(new Banner { IsActive = true, EndDateUtc = now.AddMinutes(-1) }, now)
            .Should().BeFalse();
    }

    [TestCase("https://example.com/promo", "https://example.com/promo")]
    [TestCase("/perfumes", "/perfumes")]
    [TestCase("perfumes", "/perfumes")]
    public void ResolveRedirectUrl_ShouldNormalizeSupportedLinkValues(string input, string expected)
    {
        var service = CreateService(new List<Banner>());

        service.ResolveRedirectUrl(new Banner { RedirectUrl = input }).Should().Be(expected);
    }
}