
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Net.Http.Json;
using System.Xml.Linq;

var builder = WebApplication.CreateBuilder(args);
var topUpNetCallbackSecret = builder.Configuration["TopUpNet__CallbackSecret"]
    ?? "local-topupnet-callback-secret-change-me";
builder.Services.AddHttpClient();
var app = builder.Build();
var electroCoSigningSecret = builder.Configuration["ElectroCo:SigningSecret"]
    ?? string.Empty;

var topUpResults = new ConcurrentDictionary<string, TopUpNetState>(StringComparer.Ordinal);

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "mock-billers" }));

app.MapPost("/electroco/api/v2/payments", async (HttpRequest request,
    ElectroCoPaymentRequest payment, CancellationToken ct) =>
{
    var suppliedSignature = request.Headers["X-PayLink-Signature"].ToString();
    if (request.Headers["X-API-Version"] != "2") return Results.BadRequest(new { error = "API version 2 is required." });
    var canonical = $"{payment.Reference}\n{payment.MeterNumber}\n{payment.AmountInPiasters}\n{payment.Currency}";
    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(electroCoSigningSecret));
    var expectedSignature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    var suppliedBytes = Encoding.UTF8.GetBytes(suppliedSignature);
    var expectedBytes = Encoding.UTF8.GetBytes(expectedSignature);
    if (suppliedBytes.Length != expectedBytes.Length ||
        !CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes))
        return Results.Unauthorized();
    if (payment.AmountInPiasters <= 0 || string.IsNullOrWhiteSpace(payment.MeterNumber))
        return Results.BadRequest(new { status = "failed", errorCode = "INVALID_REQUEST" });
    if (payment.MeterNumber.StartsWith("REFUSE", StringComparison.OrdinalIgnoreCase) ||
        payment.MeterNumber.StartsWith("FAIL", StringComparison.OrdinalIgnoreCase))
        return Results.BadRequest(new { status = "failed", errorCode = "ACCOUNT_NOT_ELIGIBLE", message = "ElectroCo refused this meter number." });
    if (payment.Reference.StartsWith("SLOW", StringComparison.OrdinalIgnoreCase))
        await Task.Delay(TimeSpan.FromSeconds(12), ct);
    return Results.Ok(new { status = "confirmed", billerReference = "ECO-" + payment.Reference });
});

app.MapGet("/electroco/api/v2/payments/{reference}", (string reference, HttpRequest request) =>
{
    var supplied = request.Headers["X-PayLink-Signature"].ToString();
    if (request.Headers["X-API-Version"] != "2") return Results.BadRequest(new { error = "API version 2 is required." });
    var canonical = $"GET\n/api/v2/payments/{reference}";
    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(electroCoSigningSecret));
    var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    var suppliedBytes = Encoding.UTF8.GetBytes(supplied);
    var expectedBytes = Encoding.UTF8.GetBytes(expected);
    if (suppliedBytes.Length != expectedBytes.Length ||
        !CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes))
        return Results.Unauthorized();
    return Results.Ok(new { status = "confirmed", billerReference = "ECO-" + reference });
});

app.MapGet("/electroco/api/v2/inquiries/{accountReference}", (string accountReference, HttpRequest request) =>
{
    var supplied = request.Headers["X-PayLink-Signature"].ToString();
    if (request.Headers["X-API-Version"] != "2") return Results.BadRequest(new { error = "API version 2 is required." });
    var canonical = $"GET\n/api/v2/inquiries/{accountReference}";
    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(electroCoSigningSecret));
    var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    var suppliedBytes = Encoding.UTF8.GetBytes(supplied);
    var expectedBytes = Encoding.UTF8.GetBytes(expected);
    if (suppliedBytes.Length != expectedBytes.Length ||
        !CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes))
        return Results.Unauthorized();
    if (accountReference.StartsWith("REFUSE", StringComparison.OrdinalIgnoreCase))
        return Results.NotFound();
    return Results.Ok(new { status = "confirmed", amount = 350.00m, billerReference = "ECO-INQ-" + accountReference });
});

app.MapPost("/aquaco/soap/payments", async (HttpRequest request, CancellationToken ct) =>
{
    using var reader = new StreamReader(request.Body);
    var xml = XDocument.Parse(await reader.ReadToEndAsync(ct));
    var account = xml.Root?.Element("CustomerNumber")?.Value;
    if (account?.StartsWith("REFUSE", StringComparison.OrdinalIgnoreCase) == true)
        return Results.Content("<PaymentResponse><Result>ERROR</Result><ErrorCode>ACCOUNT_BLOCKED</ErrorCode><ErrorMessage>AquaCo refused this account.</ErrorMessage></PaymentResponse>",
            "application/xml");
    return Results.Content("<PaymentResponse><Result>OK</Result><ConfirmationCode>AQUA-MOCK-001</ConfirmationCode></PaymentResponse>",
        "application/xml");
});

app.MapPost("/aquaco/soap/inquiries", async (HttpRequest request, CancellationToken ct) =>
{
    using var reader = new StreamReader(request.Body);
    var xml = XDocument.Parse(await reader.ReadToEndAsync(ct));
    var account = xml.Root?.Element("CustomerNumber")?.Value;
    if (account?.StartsWith("REFUSE", StringComparison.OrdinalIgnoreCase) == true)
        return Results.Content("<InquiryResponse><Result>ERROR</Result><ErrorCode>ACCOUNT_NOT_FOUND</ErrorCode></InquiryResponse>", "application/xml");
    return Results.Content("<InquiryResponse><Result>OK</Result><BillAmount>350.00</BillAmount><BillerReference>AQUA-INQ-001</BillerReference></InquiryResponse>", "application/xml");
});

app.MapPost("/topupnet/api/payments", (TopUpNetPaymentRequest payment) =>
{
    var providerReference = "TUN-" + payment.TransactionReference;
    topUpResults.TryAdd(payment.TransactionReference,
        new TopUpNetState(providerReference, payment.CallbackUrl, "accepted"));
    return Results.Accepted(value: new { status = "accepted", providerReference });
});

app.MapGet("/topupnet/api/payments/{reference}", (string reference) =>
{
    if (!topUpResults.TryGetValue(reference, out var state)) return Results.NotFound();
    return Results.Ok(new { status = state.Status, providerReference = state.ProviderReference });
});

app.MapGet("/topupnet/api/inquiries/{accountReference}", (string accountReference) =>
{
    if (accountReference.StartsWith("REFUSE", StringComparison.OrdinalIgnoreCase)) return Results.NotFound();
    return Results.Ok(new { status = "confirmed", amount = 100.00m, providerReference = "TUN-INQ-" + accountReference });
});

app.MapPost("/topupnet/simulate-callback/{reference}/{status}",
    async (string reference, string status, IHttpClientFactory clients, CancellationToken ct) =>
{
    if (status is not ("success" or "failed"))
        return Results.BadRequest(new { error = "Status must be success or failed." });
    if (!topUpResults.TryGetValue(reference, out var state)) return Results.NotFound();

    topUpResults[reference] = state with { Status = status };
    var callback = new
    {
        eventId = Guid.NewGuid().ToString("N"),
        transactionReference = reference,
        status,
        providerReference = state.ProviderReference,
        errorCode = status == "failed" ? "TOPUP_FAILED" : null
    };
    try
    {
        var canonical = string.Join('|', callback.eventId, callback.transactionReference,
            callback.status, callback.providerReference ?? "", callback.errorCode ?? "");
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(topUpNetCallbackSecret));
        var signature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
        using var request = new HttpRequestMessage(HttpMethod.Post, state.CallbackUrl)
        {
            Content = JsonContent.Create(callback)
        };
        request.Headers.Add("X-TopUpNet-Signature", signature);
        using var response = await clients.CreateClient().SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            return Results.Problem("PayLink callback endpoint rejected the mock callback.", statusCode: 502);
        return Results.Ok(new { delivered = true, callback });
    }
    catch (HttpRequestException)
    {
        return Results.Problem("Callback delivery failed.", statusCode: 502);
    }
});

app.Run();

public sealed record ElectroCoPaymentRequest(string Reference, string MeterNumber, long AmountInPiasters, string Currency);
public sealed record TopUpNetPaymentRequest(string TransactionReference, string Msisdn,
    decimal Amount, string Currency, string CallbackUrl);
public sealed record TopUpNetState(string ProviderReference, string CallbackUrl, string Status);
