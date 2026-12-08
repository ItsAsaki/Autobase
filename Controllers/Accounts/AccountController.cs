using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Autobase.Controllers.HttpTemplates;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Autobase.Controllers.Accounts;

[ApiController]
public sealed class AccountController(IAccountService accountService) : ControllerBase
{
    [HttpGet(GetTemplates.Account)]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status200OK)]
    public ActionResult<AccountResponse> Get()
    {
        return Ok(accountService.GetByReference(""));
    }

    [HttpPost(GetTemplates.Login)]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountResponse>> Login(LoginRequest request)
    {
        var account = accountService.Authenticate(request.Username, request.Password);
        if (account is null)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Invalid username or password."
            });
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, account.Reference),
            new Claim(ClaimTypes.Name, account.Username),
            new Claim(ClaimTypes.Email, account.Email)
        };
        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        return Ok(new AccountResponse(account.Email));
    }

    [HttpGet(GetTemplates.AuthStatus)]
    [ProducesResponseType(typeof(AuthStatusResponse), StatusCodes.Status200OK)]
    public ActionResult<AuthStatusResponse> GetAuthStatus()
    {
        Response.Headers.CacheControl = "no-store";
        var authenticated = User.Identity?.IsAuthenticated == true;
        var email = authenticated ? User.FindFirstValue(ClaimTypes.Email) : null;
        return Ok(new AuthStatusResponse(authenticated, email));
    }

    [Authorize]
    [HttpGet(GetTemplates.AccountBalance)]
    [ProducesResponseType(typeof(AccountBalanceResponse), StatusCodes.Status200OK)]
    public ActionResult<AccountBalanceResponse> GetBalance()
    {
        var accountReference = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(accountReference))
            return Unauthorized();

        return Ok(new AccountBalanceResponse(
            accountService.GetMoney(accountReference)));
    }

    [Authorize]
    [HttpPost(GetTemplates.Logout)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }
}

/// <summary>Credentials used to sign in to an Autobase account.</summary>
public sealed record LoginRequest
{
    [Required]
    public required string Username { get; init; }

    [Required]
    public required string Password { get; init; }
}

/// <summary>Account information returned by the account API.</summary>
public sealed record AccountResponse(string Email);

/// <summary>Indicates whether the current request has an authenticated account.</summary>
public sealed record AuthStatusResponse(bool Authenticated, string? Email);
public sealed record AccountBalanceResponse(decimal Money);
