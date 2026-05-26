using Microsoft.AspNetCore.Mvc;
using Moq;
using Nop.Plugin.Widgets.BannerManagement.Controllers;
using Nop.Plugin.Widgets.BannerManagement.Domain;
using Nop.Plugin.Widgets.BannerManagement.Models;
using Nop.Plugin.Widgets.BannerManagement.Services;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Messages;
using NUnit.Framework;

namespace Nop.Tests.Nop.Plugins.Tests.BannerManagement;

[TestFixture]
public class BannerManagementControllerTests
{
    [Test]
    public async Task Create_ShouldInsertBannerAndRedirectToList()
    {
        var service = new Mock<IBannerService>();
        var localization = new Mock<ILocalizationService>();
        localization.Setup(x => x.GetResourceAsync(It.IsAny<string>(), null, false, string.Empty, null))
            .ReturnsAsync(string.Empty);

        var controller = new BannerManagementController(
            service.Object,
            localization.Object,
            Mock.Of<INotificationService>(),
            Mock.Of<IPictureService>());

        var model = new BannerModel
        {
            Title = "Perfumes",
            Description = "Promo",
            PictureId = 5,
            ButtonText = "Shop now",
            RedirectUrl = "perfumes",
            LinkType = BannerLinkType.Category,
            PageName = BannerPageName.Home,
            DisplayOrder = 1,
            IsActive = true,
            StartDateUtc = DateTime.UtcNow,
            EndDateUtc = DateTime.UtcNow.AddDays(7)
        };

        var result = await controller.Create(model);

        service.Verify(x => x.InsertBannerAsync(It.Is<Banner>(banner =>
            banner.Title == model.Title
            && banner.Description == model.Description
            && banner.PictureId == model.PictureId
            && banner.ButtonText == model.ButtonText
            && banner.RedirectUrl == model.RedirectUrl
            && banner.LinkType == model.LinkType
            && banner.PageName == model.PageName
            && banner.StartDateUtc == model.StartDateUtc
            && banner.EndDateUtc == model.EndDateUtc)), Times.Once);
        result.Should().BeOfType<RedirectToActionResult>()
            .Which.ActionName.Should().Be(nameof(BannerManagementController.List));
    }

    [Test]
    public async Task Edit_ShouldUpdateBannerAndRedirectToList()
    {
        var banner = new Banner { Id = 3, Title = "Old", CreatedOnUtc = DateTime.UtcNow.AddDays(-1), UpdatedOnUtc = DateTime.UtcNow.AddDays(-1) };
        var service = new Mock<IBannerService>();
        service.Setup(x => x.GetBannerByIdAsync(3)).ReturnsAsync(banner);

        var localization = new Mock<ILocalizationService>();
        localization.Setup(x => x.GetResourceAsync(It.IsAny<string>(), null, false, string.Empty, null))
            .ReturnsAsync(string.Empty);

        var controller = new BannerManagementController(
            service.Object,
            localization.Object,
            Mock.Of<INotificationService>(),
            Mock.Of<IPictureService>());

        var model = new BannerModel
        {
            Id = 3,
            Title = "Updated",
            Description = "Updated description",
            PictureId = 7,
            ButtonText = "Explore",
            RedirectUrl = "updated-url",
            LinkType = BannerLinkType.CustomUrl,
            PageName = BannerPageName.Cart,
            DisplayOrder = 4,
            IsActive = true,
            StartDateUtc = DateTime.UtcNow,
            EndDateUtc = DateTime.UtcNow.AddDays(1)
        };

        var result = await controller.Edit(model);

        service.Verify(x => x.UpdateBannerAsync(It.Is<Banner>(updated =>
            updated.Id == model.Id
            && updated.Title == model.Title
            && updated.PageName == model.PageName
            && updated.DisplayOrder == model.DisplayOrder)), Times.Once);
        result.Should().BeOfType<RedirectToActionResult>()
            .Which.ActionName.Should().Be(nameof(BannerManagementController.List));
    }
}