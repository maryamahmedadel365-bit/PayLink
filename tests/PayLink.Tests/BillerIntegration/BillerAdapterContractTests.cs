using System.Net;
using System.Net.Http;
using Microsoft.Extensions.Options;
using PayLink.Api.Features.Payments.Contracts;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Integrations.Billers;
using PayLink.Api.Integrations.Billers.AquaCo;
using PayLink.Api.Integrations.Billers.ElectroCo;
using PayLink.Api.Integrations.Billers.TopUpNet;

namespace PayLink.Tests.BillerIntegration;

public sealed class BillerAdapterContractTests
{
    [Fact]
    public async Task ElectroCo_UsesV2PiastersAndRequestSignature()
    {
        string? sentJson = null;
        string? signature = null;
        string? apiVersion = null;
        var client = new HttpClient(new StubHandler(async (request, _) =>
        {
            sentJson = await request.Content!.ReadAsStringAsync();
            signature = request.Headers.GetValues("X-PayLink-Signature").Single();
            apiVersion = request.Headers.GetValues("X-API-Version").Single();
            return new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent("""{"status":"confirmed","billerReference":"ECO-1"}""") };
        }))
        { BaseAddress = new Uri("https://electro.test/") };
        var options = Options.Create(new BillerAdapterOptions { ElectroCoSigningSecret = "test-secret" });
        var adapter = new ElectroCoAdapter(client, options, new ElectroCoV2Mapper());

        var result = await adapter.PayAsync(new BillerPaymentCommand("PAY-1", "METER-1", 10.25m, "EGP"), default);

        Assert.Equal(BillerResultStatus.Confirmed, result.Status);
        Assert.Equal("ECO-1", result.BillerReference);
        Assert.Equal("2", apiVersion);
        Assert.False(string.IsNullOrWhiteSpace(signature));
        Assert.Contains("\"amountInPiasters\":1025", sentJson);
        Assert.Contains("\"meterNumber\":\"METER-1\"", sentJson);
    }



    [Fact]
    public async Task ElectroCo_StatusQueryIsAlsoSigned()
    {
        string? signature = null;
        string? apiVersion = null;
        var client = new HttpClient(new StubHandler((request, _) =>
        {
            signature = request.Headers.GetValues("X-PayLink-Signature").Single();
            apiVersion = request.Headers.GetValues("X-API-Version").Single();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent("""{"status":"confirmed","billerReference":"ECO-PAY-6"}""") });
        }))
        { BaseAddress = new Uri("https://electro.test/") };
        var mapper = new ElectroCoV2Mapper();
        var adapter = new ElectroCoAdapter(client,
            Options.Create(new BillerAdapterOptions { ElectroCoSigningSecret = "test-secret" }), mapper);

        var result = await adapter.QueryStatusAsync("PAY-6", default);

        Assert.Equal(BillerResultStatus.Confirmed, result.Status);
        Assert.Equal("2", apiVersion);
        Assert.Equal(mapper.SignStatusQuery("PAY-6", "test-secret"), signature);
    }

    [Fact]
    public async Task ElectroCo_MapsExhaustedTransientFailuresToTimeout()
    {
        var attempts = 0;
        var client = new HttpClient(new StubHandler((_, _) =>
        {
            attempts++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }))
        { BaseAddress = new Uri("https://electro.test/") };
        var adapter = new ElectroCoAdapter(client,
            Options.Create(new BillerAdapterOptions { ElectroCoSigningSecret = "test-secret", MaxTransientRetries = 2 }),
            new ElectroCoV2Mapper());

        var result = await adapter.PayAsync(new BillerPaymentCommand("PAY-5", "METER-5", 10m, "EGP"), default);

        Assert.Equal(3, attempts);
        Assert.Equal(BillerResultStatus.Timeout, result.Status);
    }

    [Fact]
    public async Task ElectroCo_12SecondResponse_IsTimedOutByTheAdapterBudget()
    {
        var providerObservedCancellation = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new HttpClient(new StubHandler(async (_, cancellationToken) =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(12), cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                providerObservedCancellation.TrySetResult();
                throw;
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent("{\"status\":\"confirmed\"}") };
        }))
        { BaseAddress = new Uri("https://electro.test/") };
        var adapter = new ElectroCoAdapter(client,
            Options.Create(new BillerAdapterOptions
            {
                ElectroCoSigningSecret = "test-secret",
                TimeoutSeconds = 10,
                MaxTransientRetries = 0
            }),
            new ElectroCoV2Mapper());

        var result = await adapter.PayAsync(
            new BillerPaymentCommand("SLOW-PAY-1", "METER-5", 10m, "EGP"), default);

        Assert.Equal(BillerResultStatus.Timeout, result.Status);
        await providerObservedCancellation.Task.WaitAsync(TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task AquaCo_SendsXmlAndMapsRefusalCode()
    {
        string? sent = null;
        var client = new HttpClient(new StubHandler(async (request, _) =>
        {
            sent = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent("<PaymentResponse><Result>ERROR</Result><ErrorCode>ACCOUNT_BLOCKED</ErrorCode><ErrorMessage>Refused</ErrorMessage></PaymentResponse>") };
        }))
        { BaseAddress = new Uri("https://aqua.test/") };
        var result = await new AquaCoAdapter(client, Options.Create(new BillerAdapterOptions())).PayAsync(
            new BillerPaymentCommand("PAY-2", "REFUSE-123", 30m, "EGP"), default);

        Assert.Contains("<CustomerNumber>REFUSE-123</CustomerNumber>", sent);
        Assert.Equal(BillerResultStatus.Refused, result.Status);
        Assert.Equal("ACCOUNT_BLOCKED", result.ErrorCode);
    }

    [Fact]
    public async Task TopUpNet_MapsAcceptedAsynchronousResult()
    {
        var client = new HttpClient(new StubHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted)
            { Content = new StringContent("{\"status\":\"accepted\",\"providerReference\":\"TUN-1\"}") })))
        { BaseAddress = new Uri("https://topup.test/") };
        var adapter = new TopUpNetAdapter(client, Options.Create(new BillerAdapterOptions
        { PublicCallbackUrl = "https://paylink.test/callback" }));

        var result = await adapter.PayAsync(new BillerPaymentCommand("PAY-3", "01000000000", 50m, "EGP"), default);

        Assert.Equal(BillerResultStatus.Accepted, result.Status);
        Assert.Equal("TUN-1", result.BillerReference);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            send(request, cancellationToken);
    }
}
