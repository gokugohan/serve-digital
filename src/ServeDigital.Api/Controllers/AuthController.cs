using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ServeDigital.Infrastructure.Identity;
using System.Security.Claims;

namespace ServeDigital.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting("auth-policy")]
public class AuthController : ControllerBase
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        ILogger<AuthController> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _logger = logger;
    }

    // ── POST /api/v1/auth/login ───────────────────────────────────────────────

    /// <summary>Authenticate with email and password. Sets a secure session cookie on success.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _userManager.FindByEmailAsync(request.Email);

        if (user is null || !user.IsActive)
        {
            // Uniform message — do not reveal whether the email exists
            _logger.LogWarning("Login failed for email {Email}: user not found or inactive", request.Email);
            return Unauthorized(new { error = "Invalid credentials." });
        }

        var result = await _signInManager.CheckPasswordSignInAsync(
            user, request.Password, lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            if (result.IsLockedOut)
                _logger.LogWarning("Login failed for {Email}: account locked", request.Email);
            else
                _logger.LogWarning("Login failed for {Email}: invalid password", request.Email);

            return Unauthorized(new { error = "Invalid credentials." });
        }

        await _signInManager.SignInAsync(user, isPersistent: false);

        var roles = await _userManager.GetRolesAsync(user);

        _logger.LogInformation("User {UserId} authenticated successfully", user.Id);

        return Ok(new LoginResponse(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            roles.ToList()));
    }

    // ── POST /api/v1/auth/register ────────────────────────────────────────────

    /// <summary>
    /// Creates an applicant account and signs it in. Staff accounts are never created here.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var email = request.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
            return Conflict(new { error = "An account with this email already exists. Sign in instead." });

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            DisplayName = request.DisplayName.Trim(),
            IsActive = true,
        };

        var created = await _userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return BadRequest(new { error = string.Join(" ", created.Errors.Select(e => e.Description)) });

        var roleResult = await _userManager.AddToRoleAsync(user, "Applicant");
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            _logger.LogError("Applicant role assignment failed for new user {UserId}", user.Id);
            return Problem("The account could not be created. Please try again.");
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        _logger.LogInformation("Applicant account {UserId} registered", user.Id);

        return StatusCode(StatusCodes.Status201Created,
            new LoginResponse(user.Id, user.Email, user.DisplayName, ["Applicant"]));
    }

    // ── POST /api/v1/auth/logout ──────────────────────────────────────────────

    /// <summary>Sign out the current user and clear the session cookie.</summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Rotating the security stamp revokes every session of this user, so a copied cookie
        // cannot be replayed after sign-out (validated in SessionValidator).
        var user = userId is null ? null : await _userManager.FindByIdAsync(userId);
        if (user is not null)
            await _userManager.UpdateSecurityStampAsync(user);

        await _signInManager.SignOutAsync();
        _logger.LogInformation("User {UserId} signed out; sessions revoked", userId);
        return Ok(new { message = "Signed out successfully." });
    }

    // ── GET /api/v1/auth/session ──────────────────────────────────────────────

    /// <summary>
    /// Reports whether the caller has a valid session. Always 200, so clients can check on
    /// start-up without provoking a 401; use /me when authentication is required.
    /// </summary>
    [HttpGet("session")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SessionResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Session()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Ok(new SessionResponse(false, null));

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null || !user.IsActive) return Ok(new SessionResponse(false, null));

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(new SessionResponse(
            true,
            new LoginResponse(user.Id, user.Email ?? string.Empty, user.DisplayName, roles.ToList())));
    }

    // ── GET /api/v1/auth/me ───────────────────────────────────────────────────

    /// <summary>Returns the currently authenticated user's identity and roles.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null || !user.IsActive) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(new LoginResponse(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            roles.ToList()));
    }
}

// ── Request / Response DTOs ───────────────────────────────────────────────────

public sealed record LoginRequest(
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.EmailAddress]
    string Email,

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.MinLength(1)]
    string Password);

public sealed record RegisterRequest(
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.MaxLength(200)]
    string DisplayName,

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.EmailAddress]
    [System.ComponentModel.DataAnnotations.MaxLength(256)]
    string Email,

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.MinLength(8)]
    [System.ComponentModel.DataAnnotations.MaxLength(128)]
    string Password);

public sealed record LoginResponse(
    Guid UserId,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles);

public sealed record SessionResponse(
    bool Authenticated,
    LoginResponse? User);
