namespace PayLink.Api.Features.AccountsWallet.Models;

public class Agent : Account
{
    public string AgentCode { get; set; }
        = string.Empty;

    public string TerminalId { get; set; }
        = string.Empty;
}