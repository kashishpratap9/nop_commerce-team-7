using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Moq;
using Nop.Plugin.Widgets.BannerManagement.Components;
using Nop.Plugin.Widgets.BannerManagement.Domain;
using Nop.Plugin.Widgets.BannerManagement.Services;
using Nop.Services.Media;
using Nop.Web.Framework.Infrastructure;
using NUnit.Framework;

namespace Nop.Tests.Nop.Plugins.Tests.BannerManagement;

[TestFixture]
public class BannerViewComponentTests
{
    [Test]
    public async Task InvokeAsync_ShouldReturnContentWhenZoneIsNotMapped()
    {
        var service = new Mock<IBannerService>();
        service.Setup(x => x.GetActiveBannersForCartPageAsync()).ReturnsAsync(new List<Banner>());
        var component = new BannerViewComponent(service.Object, Mock.Of<IPictureService>());

        var result = await component.InvokeAsync(PublicWidgetZones.OrderSummaryContentBefore, null);

        result.Should().BeOfType<ContentViewComponentResult>();
    }

    [Test]
    public async Task InvokeAsync_ShouldReturnViewForHomepageTopZone()
    {
        var service = new Mock<IBannerService>();
        service.Setup(x => x.GetActiveBannersForHomePageAsync()).ReturnsAsync(new List<Banner>
        {
            new() { Id = 1, Title = "Home", PictureId = 10, ButtonText = "Shop", RedirectUrl = "perfumes", DisplayOrder = 1 }
        });
        service.Setup(x => x.ResolveRedirectUrl(It.IsAny<Banner>())).Returns("/perfumes");

        var pictures = new Mock<IPictureService>();
        pictures.Setup(x => x.GetPictureUrlAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<string>(), It.IsAny<global::Nop.Core.Domain.Media.PictureType>())).ReturnsAsync("/img.webp");

        var component = new BannerViewComponent(service.Object, pictures.Object);

        var result = await component.InvokeAsync(PublicWidgetZones.HomepageTop, null);

        result.Should().BeOfType<ViewViewComponentResult>();
    }
}