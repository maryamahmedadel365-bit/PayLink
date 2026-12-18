using PayLink.Api.Integrations.Billers;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using PayLink.Api.Features.Payments.Contracts;
using PayLink.Api.Features.Payments.Enums;

namespace PayLink.Api.Integrations.Billers.TopUpNet;

public sealed class TopUpNetAdapter(HttpClient http, IOptions<BillerAdapterOptions> options) : IBillerAdapter
{
    private readonly BillerAdapterOptions _settings = options.Value;

    public async Task<BillerInquiryResult> InquireAsync(BillerInquiryCommand command, CancellationToken ct)
    {
        try
        {
            using var response = await http.GetAsync($"api/inquiries/{Uri.EscapeDataString(command.AccountReference)}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new(BillerResultStatus.Refused, ErrorCode: "ACCOUNT_NOT_FOUND");
            if (!response.IsSuccessStatusCode) return new(BillerResultStatus.Timeout);
            var result = await response.Content.ReadFromJsonAsync<TopUpNetInquiry>(cancellationToken: ct);
            return result?.Status == "confirmed"
                ? new(BillerResultStatus.Confirmed, result.Amount, result.ProviderReference)
                : new(BillerResultStatus.Refused, ErrorCode: result?.ErrorCode ?? "INQUIRY_REFUSED");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        { return new(BillerResultStatus.Timeout, Message: "TopUpNet inquiry timed out."); }
        catch (HttpRequestException ex)
        { return new(BillerResultStatus.Timeout, Message: ex.Message); }
    }

    public async Task<BillerPaymentResult> PayAsync(BillerPaymentCommand command, CancellationToken ct)
    {
        try
        {
            var payload = new
            {
                transactionReference = command.PaymentReference,
                msisdn = command.AccountReference,
                amount = command.Amount,
                currency = command.Currency,
                callbackUrl = _settings.PublicCallbackUrl
            };
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(_settings.TimeoutSeconds));
            using var response = await HttpRetry.SendAsync(http, () =>
            {
                var request = new HttpRequestMessage(HttpMethod.Post, "api/payments")
                { Content = System.Net.Http.Json.JsonContent.Create(payload) };
                request.Headers.Add("Idempotency-Key", command.PaymentReference);
                return request;
            }, _settings.MaxTransientRetries, timeout.Token);
            if (response.StatusCode == HttpStatusCode.RequestTimeout ||
                response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500)
                return new(BillerResultStatus.Timeout, Message: "TopUpNet did not provide a conclusive response.");
            if (!response.IsSuccessStatusCode)
                return new(BillerResultStatus.Refused, ErrorCode: $"HTTP_{(int)response.StatusCode}",
                    Message: "TopUpNet request failed.");
            var result = await response.Content.ReadFromJsonAsync<TopUpNetAccepted>(cancellationToken: ct);
            return result?.Status == "accepted"
                ? new(BillerResultStatus.Accepted, result.ProviderReference)
                : new(BillerResultStatus.Refused, ErrorCode: result?.ErrorCode ?? "TOPUPNET_REFUSED");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        { return new(BillerResultStatus.Timeout, Message: "TopUpNet request timed out."); }
        catch (HttpRequestException ex)
        { return new(BillerResultStatus.Timeout, Message: $"TopUpNet is unavailable: {ex.Message}"); }
    }

    public async Task<BillerPaymentResult> QueryStatusAsync(string paymentReference, CancellationToken ct)
    {
        try
        {
            using var response = await http.GetAsync($"api/payments/{Uri.EscapeDataString(paymentReference)}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new(BillerResultStatus.Refused, ErrorCode: "NOT_FOUND");
            if (!response.IsSuccessStatusCode) return new(BillerResultStatus.Timeout);
            var result = await response.Content.ReadFromJsonAsync<TopUpNetAccepted>(cancellationToken: ct);
            return result?.Status == "success" ? new(BillerResultStatus.Confirmed, result.ProviderReference) :
                result?.Status == "failed" ? new(BillerResultStatus.Refused, ErrorCode: result.ErrorCode) :
                new(BillerResultStatus.Accepted, result?.ProviderReference);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        { return new(BillerResultStatus.Timeout, Message: "TopUpNet status query timed out."); }
        catch (HttpRequestException ex)
        { return new(BillerResultStatus.Timeout, Message: ex.Message); }
    }

    private sealed record TopUpNetAccepted(string Status, string? ProviderReference, string? ErrorCode);
    private sealed record TopUpNetInquiry(string Status, decimal Amount, string? ProviderReference, string? ErrorCode);
}
