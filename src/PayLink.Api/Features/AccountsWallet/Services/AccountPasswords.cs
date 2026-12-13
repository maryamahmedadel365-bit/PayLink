using Microsoft.AspNetCore.Identity;
using PayLink.Api.Features.AccountsWallet.Models;

namespace PayLink.Api.Features.AccountsWallet.Services;

public static class AccountPasswords
{
    private static readonly PasswordHasher<Account>
        Hasher = new();

    public static void SetPassword(
        Account account,
        string password)
    {
        if (string.IsNullOrWhiteSpace(password) ||
            password.Length < 12 ||
            password.Length > 128)
        {
            throw new ArgumentException(
                "Password must contain 12 to 128 characters.");
        }

        account.PasswordHash =
            Hasher.HashPassword(account, password);
    }

    public static bool Verify(
        Account account,
        string password)
    {
        if (string.IsNullOrEmpty(account.PasswordHash) ||
            string.IsNullOrEmpty(password) ||
            password.Length > 128)
        {
            return false;
        }

        var result = Hasher.VerifyHashedPassword(
            account,
            account.PasswordHash,
            password);

        return result != PasswordVerificationResult.Failed;
    }
}