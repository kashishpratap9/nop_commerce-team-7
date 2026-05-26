using FluentValidation.TestHelper;
using Nop.Plugin.Widgets.BannerManagement.Models;
using Nop.Plugin.Widgets.BannerManagement.Validators;
using Nop.Services.Localization;
using Nop.Tests;
using NUnit.Framework;

namespace Nop.Tests.Nop.Plugins.Tests.BannerManagement;

[TestFixture]
public class BannerModelValidatorTests : BaseNopTest
{
    private BannerModelValidator _validator;

    [SetUp]
    public void SetUp()
    {
        _validator = new BannerModelValidator(GetService<ILocalizationService>());
    }

    [Test]
    public void ShouldRequireCoreFields()
    {
        var model = new BannerModel();
        var result = _validator.TestValidate(model);

        result.ShouldHaveValidationErrorFor(x => x.Title);
        result.ShouldHaveValidationErrorFor(x => x.PictureId);
        result.ShouldHaveValidationErrorFor(x => x.ButtonText);
        result.ShouldHaveValidationErrorFor(x => x.RedirectUrl);
    }

    [Test]
    public void ShouldRejectInvalidDateRange()
    {
        var model = new BannerModel
        {
            Title = "Perfumes",
            PictureId = 1,
            ButtonText = "Shop",
            RedirectUrl = "perfumes",
            StartDateUtc = DateTime.UtcNow.AddDays(2),
            EndDateUtc = DateTime.UtcNow.AddDays(1)
        };

        _validator.TestValidate(model).ShouldHaveValidationErrorFor(x => x.EndDateUtc);
    }
}