using PayLink.Api.Features.AccountsWallet.Enums;
using PayLink.Api.Features.AccountsWallet.Models;
using Xunit;

namespace PayLink.Tests.AccountsWallet;

public class CustomerTests
{
    [Fact]
    public void NewCustomer_ShouldBeBasic()
    {
        var customer = new Customer();

        Assert.Equal(
            VerificationLevel.Basic,
            customer.VerificationLevel);
    }

    [Fact]
    public void NewCustomer_ShouldBeActive()
    {
        var customer = new Customer();

        Assert.Equal(
            AccountStatus.Active,
            customer.Status);
    }

    [Fact]
    public void Upgrade_ShouldMakeCustomerVerified()
    {
        var customer = new Customer();

        customer.UpgradeToVerified();

        Assert.Equal(
            VerificationLevel.Verified,
            customer.VerificationLevel);
    }

    [Fact]
    public void Block_ShouldBlockCustomer()
    {
        var customer = new Customer();

        customer.Block();

        Assert.True(
            customer.IsBlocked(DateTime.UtcNow));
    }

    [Fact]
    public void Unblock_ShouldReactivateCustomer()
    {
        var customer = new Customer();

        customer.Block();
        customer.Unblock();

        Assert.Equal(
            AccountStatus.Active,
            customer.Status);

        Assert.False(
            customer.IsBlocked(DateTime.UtcNow));
    }

    [Fact]
    public void TemporaryBlock_ShouldExpire()
    {
        var customer = new Customer();

        var now = DateTime.UtcNow;

        customer.Block(now.AddMinutes(10));

        Assert.True(
            customer.IsBlocked(now.AddMinutes(5)));

        Assert.False(
            customer.IsBlocked(now.AddMinutes(11)));
    }
}