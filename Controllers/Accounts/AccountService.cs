namespace Autobase.Controllers.Accounts;

public interface IAccountService
{
    AccountResponse GetByReference(string reference);
    decimal GetMoney(string reference);
    AccountRecord? Authenticate(string usernameOrEmail, string password);
}

public sealed class AccountService(AccountRepository repository) : IAccountService
{
    public AccountResponse GetByReference(string reference)
    {
        var accountRecord = repository.GetByReference(reference);
        return new AccountResponse(accountRecord.Email);
    }

    public decimal GetMoney(string reference) =>
        repository.GetMoney(reference);

    public AccountRecord? Authenticate(string usernameOrEmail, string password) =>
        repository.Authenticate(usernameOrEmail, password);
}