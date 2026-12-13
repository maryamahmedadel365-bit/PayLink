using PayLink.Api.Features.AccountsWallet.Enums;

namespace PayLink.Api.Features.AccountsWallet.Models;

public class StaffUser : Account
{
    public StaffRole Role { get; set; }
        = StaffRole.Support;
}