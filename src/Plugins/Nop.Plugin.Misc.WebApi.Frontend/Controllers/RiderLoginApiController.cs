using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Nop.Core.Domain.Customers;
using Nop.Services.Authentication;
using Nop.Services.Customers;

namespace Nop.Plugin.Misc.WebApi.Frontend.Controllers;

/// <summary>
/// API controller for Rider login.
///
/// User Story: Rider Login
/// Acceptance Criteria:
///   - Rider logs in using standard nopCommerce email/password credentials.
///   - System checks: user is Active AND has the "Rider" customer role.
///   - If the user is NOT a rider → 403 Access Denied is returned.
///   - Existing nopCommerce authentication session is reused (no duplicate user table).
///   - Works with the Angular frontend app via this JSON API.
/// </summary>
[Route("api/rider")]
[ApiController]
public class RiderLoginApiController : Controller
{
    #region Constants

    /// <summary>
    /// The system name of the nopCommerce customer role that grants rider access.
    /// Must match the role created in the Admin → Customers → Customer Roles panel.
    /// </summary>
    private const string RiderRoleSystemName = "Rider";

    #endregion

    #region Fields

    private readonly ICustomerService _customerService;
    private readonly ICustomerRegistrationService _customerRegistrationService;
    private readonly IAuthenticationService _authenticationService;
    private readonly ILogger<RiderLoginApiController> _logger;

    #endregion

    #region Ctor

    /// <summary>
    /// Initializes a new instance of <see cref="RiderLoginApiController"/>.
    /// All dependencies are injected by the nopCommerce DI container —
    /// no new tables or services are created for rider login.
    /// </summary>
    public RiderLoginApiController(
        ICustomerService customerService,
        ICustomerRegistrationService customerRegistrationService,
        IAuthenticationService authenticationService,
        ILogger<RiderLoginApiController> logger)
    {
        _customerService = customerService;
        _customerRegistrationService = customerRegistrationService;
        _authenticationService = authenticationService;
        _logger = logger;
    }

    #endregion

    #region DTOs

    /// <summary>Request body expected from the Angular login form.</summary>
    public class RiderLoginRequestDto
    {
        /// <summary>Registered email address of the rider.</summary>
        public string Email { get; set; }

        /// <summary>Password for the account (transmitted over HTTPS only).</summary>
        public string Password { get; set; }
    }

    #endregion

    #region Endpoints

    /// <summary>
    /// POST /api/rider/login
    ///
    /// Validates rider credentials and, on success, signs the rider in using
    /// nopCommerce's built-in <see cref="IAuthenticationService"/> so that
    /// the existing session infrastructure is reused (no duplicate user table).
    ///
    /// Returns a JSON envelope:
    ///   { ok: true,  redirectUrl: "/rider/dashboard" }   — success
    ///   { ok: false, error: "..." }                       — failure
    ///
    /// Error messages are intentionally generic to prevent user-enumeration attacks.
    /// </summary>
    [HttpPost("login")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Login([FromBody] RiderLoginRequestDto dto)
    {
        // --- AC: Input validation ---
        if (dto == null ||
            string.IsNullOrWhiteSpace(dto.Email) ||
            string.IsNullOrWhiteSpace(dto.Password))
        {
            return Ok(new { ok = false, error = "Email and password are required." });
        }

        var email = dto.Email.Trim().ToLowerInvariant();

        try
        {
            // --- AC: Uses standard nopCommerce login (no duplicate user table) ---
            // ValidateCustomerAsync checks credentials + account status (Active, not deleted, etc.)
            var loginResult = await _customerRegistrationService.ValidateCustomerAsync(
                email, dto.Password.Trim());

            if (loginResult != CustomerLoginResults.Successful)
            {
                // Generic message — never reveal whether the email exists or the password is wrong.
                return Ok(new { ok = false, error = "Invalid email or password." });
            }

            // --- AC: Check user is Active (ValidateCustomerAsync already handles Deleted/NotActive,
            //         but we double-check Active flag explicitly for clarity) ---
            var customer = await _customerService.GetCustomerByEmailAsync(email);
            if (customer == null || !customer.Active)
                return Ok(new { ok = false, error = "Account is not active. Please contact support." });

            // --- AC: Check user has the "Rider" role ---
            var isRider = await _customerService.IsInCustomerRoleAsync(customer, RiderRoleSystemName, onlyActiveRoles: true);
            if (!isRider)
            {
                // --- AC: If NOT rider → access denied ---
                _logger.LogWarning("Rider login denied for {Email}: user does not have the '{Role}' role.", email, RiderRoleSystemName);
                return Ok(new { ok = false, error = "Access denied. This login is for riders only." });
            }

            // --- AC: Token/session reused — sign in using existing nopCommerce auth ---
            // isPersistent: false keeps the session cookie alive only for the browser session.
            await _authenticationService.SignInAsync(customer, isPersistent: false);

            _logger.LogInformation("Rider login successful for {Email}.", email);

            // Return success with the Angular dashboard route.
            return Ok(new { ok = true, redirectUrl = "/rider/dashboard" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Rider login error for {Email}.", email);
            return Ok(new { ok = false, error = "Login failed. Please try again later." });
        }
    }

    #endregion
}
