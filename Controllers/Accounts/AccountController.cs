using Autobase.Controllers.HttpTemplates;
using Microsoft.AspNetCore.Mvc;

namespace Autobase.Controllers.Accounts;

[ApiController]
public class AccountController : ControllerBase
{
   
    [HttpGet(GetTemplates.Account)]
    public AccountResponse Get()
    {
        var accountResponse = new AccountService().GetByReference("");
        return accountResponse;
    }
}

public class AccountResponse
{
    public required string Email { get; set; }
}