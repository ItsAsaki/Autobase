namespace Autobase.Controllers.Accounts;

public class AccountRepository
{
    private Dictionary<string, AccountRecord> _storage = new Dictionary<string, AccountRecord>();

    public AccountRepository()
    {
            _storage.Add("", new AccountRecord
            {
                Email = "test@test.com",
                Reference = "1234"
            });

            _storage.Add("", new AccountRecord
            {
                Email = "test_admin@test.com",
                Reference = "1234"
            });
    }

    public AccountRecord GetByReference(string reference)
    {
        if(_storage.TryGetValue(reference, out AccountRecord account))
            return account;
        
         throw new Exception("Could not find reference");
    }
}

public class AccountRecord
{
    public required string Reference { get; set; }
    public required string Email { get; set; }
}