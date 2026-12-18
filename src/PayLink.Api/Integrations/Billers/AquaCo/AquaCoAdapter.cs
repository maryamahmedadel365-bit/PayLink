using PayLink.Api.Integrations.Billers;
using System.Net;
using System.Xml.Linq;
using Microsoft.Extensions.Options;
using PayLink.Api.Features.Payments.Contracts;
using PayLink.Api.Features.Payments.Enums;

namespace PayLink.Api.Integrations.Billers.AquaCo;

public sealed class AquaCoAdapter(HttpClient http, IOptions<BillerAdapterOptions> options) : IBillerAdapter
{
    public async Task<BillerInquiryResult> InquireAsync(BillerInquiryCommand command, CancellationToken ct)
    {
        try
        {
            var xml = new XDocument(new XElement("InquiryRequest",
                new XElement("CustomerNumber", command.AccountReference)));
            using var response = await http.PostAsync("soap/inquiries",
                new StringContent(xml.ToString(SaveOptions.DisableFormatting), System.Text.Encoding.UTF8, "application/xml"), ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new(BillerResultStatus.Refused, ErrorCode: "ACCOUNT_NOT_FOUND");
            if (!response.IsSuccessStatusCode) return new(BillerResultStatus.Timeout, Message: "AquaCo inquiry unavailable.");
            var doc = XDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var amount = decimal.TryParse(doc.Root?.Element("BillAmount")?.Value,
                System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
                ? parsed : 0m;
            return doc.Root?.Element("Result")?.Value == "OK" && amount > 0m
                ? new(BillerResultStatus.Confirmed, amount, doc.Root?.Element("BillerReference")?.Value)
                : new(BillerResultStatus.Refused, ErrorCode: doc.Root?.Element("ErrorCode")?.Value ?? "INQUIRY_REFUSED");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        { return new(BillerResultStatus.Timeout, Message: "AquaCo inquiry timed out."); }
        catch (HttpRequestException ex)
        { return new(BillerResultStatus.Timeout, Message: ex.Message); }
        catch (System.Xml.XmlException)
        { return new(BillerResultStatus.Refused, ErrorCode: "INVALID_XML_RESPONSE"); }
    }

    public async Task<BillerPaymentResult> PayAsync(BillerPaymentCommand command, CancellationToken ct)
    {
        try
        {
            var xml = new XDocument(new XElement("PaymentRequest",
                new XElement("TransactionId", command.PaymentReference),
                new XElement("CustomerNumber", command.AccountReference),
                new XElement("Amount", command.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)),
                new XElement("CurrencyCode", command.Currency)));

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));
            using var response = await HttpRetry.SendAsync(http, () =>
            {
                var request = new HttpRequestMessage(HttpMethod.Post, "soap/payments")
                {
                    Content = new StringContent(xml.ToString(SaveOptions.DisableFormatting),
                        System.Text.Encoding.UTF8, "application/xml")
                };
                request.Headers.Add("Idempotency-Key", command.PaymentReference);
                return request;
            }, options.Value.MaxTransientRetries, timeout.Token);

            if (response.StatusCode == HttpStatusCode.RequestTimeout ||
                response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500)
                return new(BillerResultStatus.Timeout, Message: "AquaCo did not provide a conclusive response.");
            if (!response.IsSuccessStatusCode)
                return new(BillerResultStatus.Refused, ErrorCode: $"HTTP_{(int)response.StatusCode}",
                    Message: "AquaCo request failed.");

            var text = await response.Content.ReadAsStringAsync(ct);
            var doc = XDocument.Parse(text);
            var status = doc.Root?.Element("Result")?.Value;
            var reference = doc.Root?.Element("ConfirmationCode")?.Value;
            var error = doc.Root?.Element("ErrorCode")?.Value;
            return status == "OK" ? new(BillerResultStatus.Confirmed, reference) :
                new(BillerResultStatus.Refused, ErrorCode: error ?? "AQUACO_REFUSED",
                    Message: doc.Root?.Element("ErrorMessage")?.Value ?? "AquaCo refused the payment.");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        { return new(BillerResultStatus.Timeout, Message: "AquaCo request timed out."); }
        catch (HttpRequestException ex)
        { return new(BillerResultStatus.Timeout, Message: $"AquaCo is unavailable: {ex.Message}"); }
        catch (System.Xml.XmlException)
        { return new(BillerResultStatus.Refused, ErrorCode: "INVALID_XML_RESPONSE", Message: "AquaCo returned invalid XML."); }
    }

    public Task<BillerPaymentResult> QueryStatusAsync(string paymentReference, CancellationToken ct) =>
        Task.FromResult(new BillerPaymentResult(BillerResultStatus.Timeout,
            Message: "AquaCo status inquiry is not supported by this mock contract."));
}
