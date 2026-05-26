using AwesomeAssertions;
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
            .ReturnsAsync((Func<IQueryable<Banner>, IQueryable<Banner>> func, Func<global::Nop.Core.Caching.ICacheKeyService, global::Nop.Core.Caching.CacheKey> _, bool __) =>
            {
                var query = banners.AsQueryable();
                return (func == null ? query : func(query)).ToList();
            });

        return new BannerService(repository.Object, NullLogger<BannerService>.Instance, Mock.Of<IPictureService>());
    }

    [Test]
    public async Task GetActiveBannersForHomePageAsync_ShouldReturnOnlyActiveHomePageBanners()
    {
        var now = DateTime.UtcNow;
        var service = CreateService(new List<Banner>
        {
            new() { Id = 1, Title = "Home Active", ShowOnHomePage = true, IsActive = true, DisplayOrder = 2, UpdatedOnUtc = now },
            new() { Id = 2, Title = "Home Inactive", ShowOnHomePage = true, IsActive = false, DisplayOrder = 1, UpdatedOnUtc = now },
            new() { Id = 3, Title = "Not Home", ShowOnHomePage = false, IsActive = true, DisplayOrder = 1, UpdatedOnUtc = now },
            new() { Id = 4, Title = "Home First", ShowOnHomePage = true, IsActive = true, DisplayOrder = 1, UpdatedOnUtc = now.AddMinutes(1) }
        });

        var result = await service.GetActiveBannersForHomePageAsync();

        result.Select(x => x.Id).Should().BeEquivalentTo(new[] { 4, 1 }, options => options.WithStrictOrdering());
    }

    [Test]
    public void IsBannerCurrentlyPublished_ShouldReturnTrueForActiveBanner()
    {
        var service = CreateService(new List<Banner>());

        service.IsBannerCurrentlyPublished(new Banner { IsActive = true }).Should().BeTrue();
        service.IsBannerCurrentlyPublished(new Banner { IsActive = false }).Should().BeFalse();
        service.IsBannerCurrentlyPublished(null).Should().BeFalse();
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