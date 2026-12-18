using PayLink.Api.Integrations.Billers;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using PayLink.Api.Features.Payments.Contracts;
using PayLink.Api.Features.Payments.Enums;

namespace PayLink.Api.Integrations.Billers.ElectroCo;

public sealed class ElectroCoAdapter(HttpClient http, IOptions<BillerAdapterOptions> options,
    ElectroCoV2Mapper mapper) : IBillerAdapter
{
    private readonly BillerAdapterOptions _options = options.Value;

    public async Task<BillerInquiryResult> InquireAsync(BillerInquiryCommand command, CancellationToken ct)
    {
        try
        {
            var signature = mapper.SignInquiry(command.AccountReference, _options.ElectroCoSigningSecret);
            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"api/v2/inquiries/{Uri.EscapeDataString(command.AccountReference)}");
            request.Headers.Add("X-API-Version", "2");
            request.Headers.Add("X-PayLink-Signature", signature);
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new(BillerResultStatus.Refused, ErrorCode: "ACCOUNT_NOT_FOUND");
            if (!response.IsSuccessStatusCode) return new(BillerResultStatus.Timeout, Message: "ElectroCo inquiry unavailable.");
            var result = await response.Content.ReadFromJsonAsync<ElectroCoInquiryResponse>(cancellationToken: ct);
            return result?.Status == "confirmed"
                ? new(BillerResultStatus.Confirmed, result.Amount, result.BillerReference)
                : new(BillerResultStatus.Refused, ErrorCode: result?.ErrorCode ?? "INQUIRY_REFUSED");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        { return new(BillerResultStatus.Timeout, Message: "ElectroCo inquiry timed out."); }
        catch (HttpRequestException ex)
        { return new(BillerResultStatus.Timeout, Message: ex.Message); }
    }

    public async Task<BillerPaymentResult> PayAsync(BillerPaymentCommand command, CancellationToken ct)
    {
        try
        {
            var payload = mapper.Map(command.PaymentReference, command.AccountReference, command.Amount);
            var signature = mapper.Sign(payload, _options.ElectroCoSigningSecret);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));
            using var response = await HttpRetry.SendAsync(http, () =>
            {
                var request = new HttpRequestMessage(HttpMethod.Post, "api/v2/payments")
                { Content = JsonContent.Create(payload) };
                request.Headers.Add("X-PayLink-Signature", signature);
                request.Headers.Add("X-API-Version", "2");
                request.Headers.Add("Idempotency-Key", command.PaymentReference);
                return request;
            }, _options.MaxTransientRetries, timeout.Token);

            if (response.StatusCode == HttpStatusCode.RequestTimeout ||
                response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500)
                return new(BillerResultStatus.Timeout, Message: "ElectroCo did not provide a conclusive response.");
            if (!response.IsSuccessStatusCode)
                return new(BillerResultStatus.Refused, ErrorCode: $"HTTP_{(int)response.StatusCode}",
                    Message: "ElectroCo refused the request.");

            var result = await response.Content.ReadFromJsonAsync<ElectroCoResponse>(cancellationToken: ct);
            return result?.Status == "confirmed"
                ? new(BillerResultStatus.Confirmed, result.BillerReference)
                : new(BillerResultStatus.Refused, ErrorCode: result?.ErrorCode ?? "BILLER_REFUSED",
                    Message: result?.Message);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return new(BillerResultStatus.Timeout, Message: "Biller request exceeded the configured timeout.");
        }
        catch (HttpRequestException ex)
        {
            return new(BillerResultStatus.Timeout, Message: $"Biller is unavailable: {ex.Message}");
        }
    }

    public async Task<BillerPaymentResult> QueryStatusAsync(string paymentReference, CancellationToken ct)
    {
        try
        {
            var signature = mapper.SignStatusQuery(paymentReference, _options.ElectroCoSigningSecret);
            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"api/v2/payments/{Uri.EscapeDataString(paymentReference)}");
            request.Headers.Add("X-API-Version", "2");
            request.Headers.Add("X-PayLink-Signature", signature);
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new(BillerResultStatus.Refused, ErrorCode: "NOT_FOUND");
            if (!response.IsSuccessStatusCode) return new(BillerResultStatus.Timeout, Message: "ElectroCo status unavailable.");
            var result = await response.Content.ReadFromJsonAsync<ElectroCoResponse>(cancellationToken: ct);
            return result?.Status == "confirmed" ? new(BillerResultStatus.Confirmed, result.BillerReference) :
                result?.Status == "failed" ? new(BillerResultStatus.Refused, ErrorCode: result.ErrorCode) :
                new(BillerResultStatus.Timeout, Message: "ElectroCo has not resolved the payment.");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        { return new(BillerResultStatus.Timeout, Message: "ElectroCo status query timed out."); }
        catch (HttpRequestException ex)
        { return new(BillerResultStatus.Timeout, Message: ex.Message); }
    }

    private sealed record ElectroCoResponse(string Status, string? BillerReference, string? ErrorCode, string? Message);
    private sealed record ElectroCoInquiryResponse(string Status, decimal Amount, string? BillerReference, string? ErrorCode);
}
