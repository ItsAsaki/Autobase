namespace Autobase.Controllers.Accounts;

public class AccountRepository
{
    private readonly Dictionary<string, AccountRecord> _storage = new();

    public AccountRepository()
    {
        _storage.Add("", new AccountRecord
        {
            Email = "test@test.com",
            Reference = "1234"
        });
    }

    public AccountRecord GetByReference(string reference)
    {
        if (_storage.TryGetValue(reference, out var account))
            return account;

        throw new KeyNotFoundException("Could not find reference");
    }
}

public class AccountRecord
{
    public required string Reference { get; set; }
    public required string Email { get; set; }
}