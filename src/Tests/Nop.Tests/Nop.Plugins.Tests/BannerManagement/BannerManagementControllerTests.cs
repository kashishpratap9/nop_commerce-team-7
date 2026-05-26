using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Nop.Plugin.Widgets.BannerManagement.Controllers;
using Nop.Plugin.Widgets.BannerManagement.Domain;
using Nop.Plugin.Widgets.BannerManagement.Models;
using Nop.Plugin.Widgets.BannerManagement.Services;
using Nop.Services.Catalog;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Seo;
using NUnit.Framework;

namespace Nop.Tests.Nop.Plugins.Tests.BannerManagement;

[TestFixture]
public class BannerManagementControllerTests
{
    [Test]
    public async Task Create_ShouldInsertBannerAndRedirectToList()
    {
        var service = new Mock<IBannerService>();
        service.Setup(x => x.ResolveRedirectUrl(It.IsAny<Banner>())).Returns("/perfumes");
        var controller = new BannerManagementController(
            service.Object,
            Mock.Of<ICategoryService>(),
            Mock.Of<ILocalizationService>(),
            Mock.Of<INotificationService>(),
            Mock.Of<IPictureService>(),
            Mock.Of<IProductService>(),
            Mock.Of<IUrlRecordService>());

        var model = new BannerModel
        {
            Title = "Perfumes",
            Description = "Promo",
            PictureId = 5,
            ButtonText = "Shop now",
            RedirectUrl = "perfumes",
            DisplayOrder = 1,
            IsActive = true
        };

        var result = await controller.Create(model);

        service.Verify(x => x.InsertBannerAsync(It.Is<Banner>(banner =>
            banner.Title == model.Title
            && banner.Description == model.Description
            && banner.PictureId == model.PictureId
            && banner.ButtonText == model.ButtonText
            && banner.RedirectUrl == "/perfumes")), Times.Once);
        result.Should().BeOfType<RedirectToActionResult>()
            .Which.ActionName.Should().Be(nameof(BannerManagementController.List));
    }

    [Test]
    public async Task Edit_ShouldUpdateBannerAndRedirectToList()
    {
        var banner = new Banner { Id = 3, Title = "Old", CreatedOnUtc = DateTime.UtcNow.AddDays(-1), UpdatedOnUtc = DateTime.UtcNow.AddDays(-1) };
        var service = new Mock<IBannerService>();
        service.Setup(x => x.GetBannerByIdAsync(3)).ReturnsAsync(banner);

        var controller = new BannerManagementController(
            service.Object,
            Mock.Of<ICategoryService>(),
            Mock.Of<ILocalizationService>(),
            Mock.Of<INotificationService>(),
            Mock.Of<IPictureService>(),
            Mock.Of<IProductService>(),
            Mock.Of<IUrlRecordService>());

        var model = new BannerModel
        {
            Id = 3,
            Title = "Updated",
            Description = "Updated description",
            PictureId = 7,
            ButtonText = "Explore",
            RedirectUrl = "updated-url",
            DisplayOrder = 4,
            IsActive = true
        };

        var result = await controller.Edit(model);

        service.Verify(x => x.UpdateBannerAsync(It.Is<Banner>(updated =>
            updated.Id == model.Id
            && updated.Title == model.Title
            && updated.DisplayOrder == model.DisplayOrder)), Times.Once);
        result.Should().BeOfType<RedirectToActionResult>()
            .Which.ActionName.Should().Be(nameof(BannerManagementController.List));
    }
}