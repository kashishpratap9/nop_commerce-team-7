using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Plugin.Misc.RiderManagement.Domains;
using Nop.Plugin.Misc.RiderManagement.Services;
using Nop.Plugin.Misc.WebApi.Frontend.Controllers;
using Nop.Services.Customers;
using Nop.Services.Orders;
using NUnit.Framework;

namespace Nop.Tests.Nop.Plugins.Tests.WebApiFrontend;

/// <summary>
/// Unit tests for <see cref="RiderPortalApiController"/>.
/// </summary>
[TestFixture]
public class RiderLoginApiControllerTests
{
    #region Fields

    private Mock<ICustomerService> _customerServiceMock;
    private Mock<IDeliveryOrderService> _deliveryOrderServiceMock;
    private Mock<IOrderService> _orderServiceMock;
    private Mock<IRiderService> _riderServiceMock;
    private Mock<IWorkContext> _workContextMock;
    private Mock<ILogger<RiderPortalApiController>> _loggerMock;

    private RiderPortalApiController _controller;

    #endregion

    #region Setup

    [SetUp]
    public void SetUp()
    {
        _customerServiceMock = new Mock<ICustomerService>();
        _deliveryOrderServiceMock = new Mock<IDeliveryOrderService>();
        _orderServiceMock = new Mock<IOrderService>();
        _riderServiceMock = new Mock<IRiderService>();
        _workContextMock = new Mock<IWorkContext>();
        _loggerMock = new Mock<ILogger<RiderPortalApiController>>();

        _controller = new RiderPortalApiController(
            _customerServiceMock.Object,
            _deliveryOrderServiceMock.Object,
            _orderServiceMock.Object,
            _riderServiceMock.Object,
            _workContextMock.Object,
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
    public async Task Session_WhenCustomerIsGuest_ShouldReturnUnauthorized()
    {
        var customer = new Customer { Id = 2, Active = true };
        _workContextMock.Setup(x => x.GetCurrentCustomerAsync()).ReturnsAsync(customer);
        _customerServiceMock.Setup(x => x.IsGuestAsync(customer)).ReturnsAsync(true);

        var result = await _controller.Session() as UnauthorizedObjectResult;

        Assert.That(result, Is.Not.Null);
        Assert.That(GetValue<bool>(result!.Value, "authenticated"), Is.False);
    }

    [Test]
    public async Task Exists_WhenRiderProfileExists_ShouldReturnTrue()
    {
        var customer = new Customer { Id = 3, Active = true };
        _workContextMock.Setup(x => x.GetCurrentCustomerAsync()).ReturnsAsync(customer);
        _customerServiceMock.Setup(x => x.IsGuestAsync(customer)).ReturnsAsync(false);
        _riderServiceMock.Setup(x => x.RiderExistsForCustomerAsync(customer.Id)).ReturnsAsync(true);

        var result = await _controller.Exists() as OkObjectResult;

        Assert.That(result, Is.Not.Null);
        Assert.That(GetValue<bool>(result!.Value, "exists"), Is.True);
    }

    [Test]
    public async Task Onboard_WhenRiderAlreadyExists_ShouldReturnAlreadyExistsResponse()
    {
        var customer = new Customer { Id = 4, Active = true, Email = "rider@example.com", FirstName = "Test", LastName = "Rider" };
        var existingRider = new Rider
        {
            Id = 10,
            CustomerId = customer.Id,
            Name = "Test Rider",
            RiderStatus = "Offline",
            Availability = true,
            IsApproved = true
        };

        _workContextMock.Setup(x => x.GetCurrentCustomerAsync()).ReturnsAsync(customer);
        _customerServiceMock.Setup(x => x.IsGuestAsync(customer)).ReturnsAsync(false);
        _riderServiceMock.Setup(x => x.GetRiderByCustomerIdAsync(customer.Id)).ReturnsAsync(existingRider);

        var dto = new RiderPortalApiController.CreateRiderRequestDto
        {
            VehicleType = "Bike",
            LicenseNumber = "LIC12345",
            CurrentLocation = "Hyderabad",
            Availability = true
        };

        var result = await _controller.Onboard(dto) as OkObjectResult;

        Assert.That(result, Is.Not.Null);
        Assert.That(GetValue<bool>(result!.Value, "ok"), Is.True);
        Assert.That(GetValue<bool>(result.Value, "alreadyExists"), Is.True);
        Assert.That(GetValue<string>(result.Value, "redirectUrl"), Is.EqualTo("/rider/dashboard"));
    }

    [Test]
    public async Task UpdateStatus_WhenUnauthenticated_ShouldReturnUnauthorized()
    {
        _workContextMock.Setup(x => x.GetCurrentCustomerAsync()).ReturnsAsync((Customer)null);

        var result = await _controller.UpdateStatus(new RiderPortalApiController.UpdateRiderStatusRequestDto
        {
            IsOnline = true,
            Availability = true
        }) as UnauthorizedObjectResult;

        Assert.That(result, Is.Not.Null);
        Assert.That(GetValue<bool>(result!.Value, "ok"), Is.False);
    }

    #endregion
}
