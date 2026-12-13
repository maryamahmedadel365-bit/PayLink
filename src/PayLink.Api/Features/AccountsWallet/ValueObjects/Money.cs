namespace PayLink.Api.Features.AccountsWallet.ValueObjects;

public sealed record Money
{
    public decimal Amount { get; }

    public string Currency { get; }

    public Money(decimal amount, string currency = "EGP")
    {
        if (currency != "EGP")
        {
            throw new ArgumentException(
                "Only EGP currency is supported.");
        }

        Amount = decimal.Round(
            amount, 2, MidpointRounding.AwayFromZero);

        Currency = currency;
    }

    public Money Add(Money other)
    {
        return new Money(
            Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        return new Money(
            Amount - other.Amount, Currency);
    }

    public Money Multiply(decimal factor)
    {
        return new Money(
            Amount * factor, Currency);
    }

    public int CompareTo(Money other)
    {
        return Amount.CompareTo(other.Amount);
    }

    public override string ToString()
    {
        return $"{Amount:F2} {Currency}";
    }
}