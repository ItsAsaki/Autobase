using Microsoft.AspNetCore.Identity;

namespace Autobase.Controllers.Accounts;

public class AccountRepository
{
    private readonly Dictionary<string, AccountRecord> _storage = new();
    private readonly IPasswordHasher<AccountRecord> _passwordHasher;

    public AccountRepository(
        IPasswordHasher<AccountRecord> passwordHasher,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        _passwordHasher = passwordHasher;

        var password = configuration["DemoAccount:Password"];
        if (string.IsNullOrWhiteSpace(password))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "Configure DemoAccount:Password outside Development.");
            }

            password = "12345678";
        }

        var account = new AccountRecord
        {
            Email = "test@test.com",
            Username = "test",
            Reference = "1234",
            PasswordHash = string.Empty
        };
        account.PasswordHash = _passwordHasher.HashPassword(account, password);
        _storage.Add("", account);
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
}

public class AccountRecord
{
    public required string Reference { get; set; }
    public required string Email { get; set; }
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
}