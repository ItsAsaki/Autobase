using Microsoft.AspNetCore.Identity;

namespace Autobase.Controllers.Accounts;

public class AccountRepository
{
    private readonly Dictionary<string, AccountRecord> _storage = new();
    private readonly IPasswordHasher<AccountRecord> _passwordHasher;

    public AccountRepository(
        IPasswordHasher<AccountRecord> passwordHasher)
    {
        _passwordHasher = passwordHasher;

        var account = new AccountRecord
        {
            Email = "demo@demo.com",
            Username = "demo",
            Password = "demo",
            Reference = "1234",
            PasswordHash = string.Empty,
            Money = 0
        };

        account.PasswordHash = _passwordHasher.HashPassword(account, account.Password);
        _storage.Add(account.Reference, account);
    }

    public AccountRecord GetByReference(string reference)
    {
        if (_storage.TryGetValue(reference, out var account))
            return account;

        throw new KeyNotFoundException("Could not find reference");
    }

    public AccountRecord? Authenticate(string usernameOrEmail, string password)
    {
        var account = _storage.Values.FirstOrDefault(candidate =>
            string.Equals(candidate.Username, usernameOrEmail, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(candidate.Email, usernameOrEmail, StringComparison.OrdinalIgnoreCase));

        if (account is null)
            return null;

        var result = _passwordHasher.VerifyHashedPassword(
            account,
            account.PasswordHash,
            password);
        if (result == PasswordVerificationResult.Failed)
            return null;

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            account.PasswordHash = _passwordHasher.HashPassword(account, password);
        }

        return account;
    }

    public decimal GetMoney(string reference) =>
        GetByReference(reference).Money;

    public bool TrySpendMoney(string reference, decimal amount)
    {
        var account = GetByReference(reference);
        if (amount < 0 || account.Money < amount)
            return false;

        account.Money -= amount;
        return true;
    }

    public void AddMoney(string reference, decimal amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        GetByReference(reference).Money += amount;
    }
}

public class AccountRecord
{
    public required string Reference { get; set; }
    public required string Email { get; set; }
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
    public string Password { get; internal set; }
    public decimal Money { get; set; }
}