namespace PayLink.Api.Features.BillerCatalog.DTOs;

public sealed record InputFieldDto(string Name, string Label, string DataType = "string",
    bool IsRequired = true, string? ValidationPattern = null);
public sealed record CreateBillerDto(string Code, string Name, string Category, string Protocol);
public sealed record UpdateBillerDto(string Name, string Category, string Protocol, bool IsEnabled);
public sealed record CreateBillerServiceDto(string Code, string Name, decimal MinimumAmount,
    decimal MaximumAmount, IReadOnlyList<InputFieldDto> InputFields);
public sealed record UpdateBillerServiceDto(string Name, decimal MinimumAmount,
    decimal MaximumAmount, bool IsEnabled, IReadOnlyList<InputFieldDto> InputFields);
