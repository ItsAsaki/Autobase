namespace Autobase.Controllers.Accounts;

public class AccountService
{
    public AccountResponse GetByReference(string empty)
    {
        var accountRecord = new AccountRepository().GetByReference(empty);
        return new AccountResponse
        {
            Email = accountRecord.Email
        };
    }
}