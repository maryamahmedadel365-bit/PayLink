namespace PayLink.Api.Features.AccountsWallet.DTOs;

public record RegisterAgentRequest(
    string Name,
    string Email,
    string Phone,
    string AgentCode,
    string TerminalId,
    string Password
);