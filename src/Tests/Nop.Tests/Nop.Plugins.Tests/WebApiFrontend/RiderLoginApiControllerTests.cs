using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Nop.Core.Domain.Customers;
using Nop.Plugin.Misc.WebApi.Frontend.Controllers;
using Nop.Services.Authentication;
using Nop.Services.Customers;
using NUnit.Framework;

namespace Nop.Tests.Nop.Plugins.Tests.WebApiFrontend;

/// <summary>
/// Unit tests for <see cref="RiderLoginApiController"/>.
///
/// Acceptance criteria coverage:
///   - Rider logs in with standard nopCommerce email/password.
///   - User must be Active.
///   - User must have "Rider" role.
///   - Non-rider gets access denied.
///   - Existing auth/session service is reused (SignInAsync called).
/// </summary>
[TestFixture]
public class RiderLoginApiControllerTests
{
    #region Fields

    private Mock<ICustomerService> _customerServiceMock;
    private Mock<ICustomerRegistrationService> _customerRegistrationServiceMock;
    private Mock<IAuthenticationService> _authenticationServiceMock;
    private Mock<ILogger<RiderLoginApiController>> _loggerMock;

    private RiderLoginApiController _controller;

    #endregion

    #region Setup

    [SetUp]
    public void SetUp()
    {
        _customerServiceMock = new Mock<ICustomerService>();
        _customerRegistrationServiceMock = new Mock<ICustomerRegistrationService>();
        _authenticationServiceMock = new Mock<IAuthenticationService>();
        _loggerMock = new Mock<ILogger<RiderLoginApiController>>();

        _controller = new RiderLoginApiController(
            _customerServiceMock.Object,
            _customerRegistrationServiceMock.Object,
            _authenticationServiceMock.Object,
            _loggerMock.Object);
    }

    #endregion

    #region Helpers

    private static T GetValue<T>(object anonymousObject, string propertyName)
    {
        var property = anonymousObject.GetType().GetProperty(propertyName)
            ?? throw new InvalidOperationException($"Property '{propertyName}' not found.");
        return (T)property.GetValue(anonymousObject);
    }

    #endregion

    #region Tests

    [Test]
    public async Task Login_WhenDtoIsMissingFields_ShouldReturnValidationError()
    {
        // Arrange
        var dto = new RiderLoginApiController.RiderLoginRequestDto
        {
            Email = "",
            Password = ""
        };

        // Act
        var result = await _controller.Login(dto) as OkObjectResult;

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(GetValue<bool>(result!.Value, "ok"), Is.False);
        Assert.That(GetValue<string>(result.Value, "error"), Is.EqualTo("Email and password are required."));
    }

    [Test]
    public async Task Login_WhenCredentialsAreInvalid_ShouldReturnInvalidCredentialsError()
    {
        // Arrange
        _customerRegistrationServiceMock
            .Setup(x => x.ValidateCustomerAsync("rider@example.com", "wrongpass"))
            .ReturnsAsync(CustomerLoginResults.WrongPassword);

        var dto = new RiderLoginApiController.RiderLoginRequestDto
        {
            Email = "rider@example.com",
            Password = "wrongpass"
        };

        // Act
        var result = await _controller.Login(dto) as OkObjectResult;

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(GetValue<bool>(result!.Value, "ok"), Is.False);
        Assert.That(GetValue<string>(result.Value, "error"), Is.EqualTo("Invalid email or password."));
    }

    [Test]
    public async Task Login_WhenUserIsNotActive_ShouldReturnInactiveError()
    {
        // Arrange
        _customerRegistrationServiceMock
            .Setup(x => x.ValidateCustomerAsync("rider@example.com", "pass123"))
            .ReturnsAsync(CustomerLoginResults.Successful);

        _customerServiceMock
            .Setup(x => x.GetCustomerByEmailAsync("rider@example.com"))
            .ReturnsAsync(new Customer { Id = 1, Active = false });

        var dto = new RiderLoginApiController.RiderLoginRequestDto
        {
            Email = "rider@example.com",
            Password = "pass123"
        };

        // Act
        var result = await _controller.Login(dto) as OkObjectResult;

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(GetValue<bool>(result!.Value, "ok"), Is.False);
        Assert.That(GetValue<string>(result.Value, "error"), Is.EqualTo("Account is not active. Please contact support."));
    }

    [Test]
    public async Task Login_WhenUserIsNotInRiderRole_ShouldReturnAccessDenied()
    {
        // Arrange
        var customer = new Customer { Id = 2, Active = true };

        _customerRegistrationServiceMock
            .Setup(x => x.ValidateCustomerAsync("staff@example.com", "pass123"))
            .ReturnsAsync(CustomerLoginResults.Successful);

        _customerServiceMock
            .Setup(x => x.GetCustomerByEmailAsync("staff@example.com"))
            .ReturnsAsync(customer);

        _customerServiceMock
            .Setup(x => x.IsInCustomerRoleAsync(customer, "Rider", true))
            .ReturnsAsync(false);

        var dto = new RiderLoginApiController.RiderLoginRequestDto
        {
            Email = "staff@example.com",
            Password = "pass123"
        };

        // Act
        var result = await _controller.Login(dto) as OkObjectResult;

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(GetValue<bool>(result!.Value, "ok"), Is.False);
        Assert.That(GetValue<string>(result.Value, "error"), Is.EqualTo("Access denied. This login is for riders only."));

        // Ensure no sign-in happens for non-rider users.
        _authenticationServiceMock.Verify(x => x.SignInAsync(It.IsAny<Customer>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task Login_WhenUserIsActiveRider_ShouldSignInAndReturnRedirect()
    {
        // Arrange
        var customer = new Customer { Id = 3, Active = true };

        _customerRegistrationServiceMock
            .Setup(x => x.ValidateCustomerAsync("rider@example.com", "pass123"))
            .ReturnsAsync(CustomerLoginResults.Successful);

        _customerServiceMock
            .Setup(x => x.GetCustomerByEmailAsync("rider@example.com"))
            .ReturnsAsync(customer);

        _customerServiceMock
            .Setup(x => x.IsInCustomerRoleAsync(customer, "Rider", true))
            .ReturnsAsync(true);

        var dto = new RiderLoginApiController.RiderLoginRequestDto
        {
            Email = "rider@example.com",
            Password = "pass123"
        };

        // Act
        var result = await _controller.Login(dto) as OkObjectResult;

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(GetValue<bool>(result!.Value, "ok"), Is.True);
        Assert.That(GetValue<string>(result.Value, "redirectUrl"), Is.EqualTo("/rider/dashboard"));

        // AC: Session/auth reuse — uses existing nopCommerce SignInAsync.
        _authenticationServiceMock.Verify(x => x.SignInAsync(customer, false), Times.Once);
    }

    #endregion
}
