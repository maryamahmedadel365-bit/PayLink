using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PayLink.Api.Features.AccountsWallet.Interfaces;
using PayLink.Api.Features.BillerCatalog.Contracts;
using PayLink.Api.Features.AccountsWallet.Models;
using PayLink.Api.Features.Payments.Contracts;
using PayLink.Api.Features.Payments.DTOs;
using PayLink.Api.Features.Payments.Enums;
using PayLink.Api.Features.Payments.Fraud;
using PayLink.Api.Features.Payments.Models;
using PayLink.Api.Infrastructure.Messaging;
using PayLink.Api.Infrastructure.Messaging.Events;
using PayLink.Api.Infrastructure.Messaging.Outbox;
using PayLink.Api.Infrastructure.Persistence;

namespace PayLink.Api.Features.Payments.Services;

public sealed record PaymentEvent(Guid PaymentId, string Type, DateTime OccurredAt);
public interface IPaymentEventPublisher
{
    Task PublishAsync(PaymentEvent paymentEvent, CancellationToken cancellationToken);
}
public sealed class LoggingPaymentEventPublisher : IPaymentEventPublisher
{
    private readonly ILogger<LoggingPaymentEventPublisher> _logger;
    public LoggingPaymentEventPublisher(ILogger<LoggingPaymentEventPublisher> logger) => _logger = logger;
    public Task PublishAsync(PaymentEvent paymentEvent, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Payment event {Type} for {PaymentId}", paymentEvent.Type, paymentEvent.PaymentId);
        return Task.CompletedTask;
    }
}

public sealed class PaymentOrchestrator
{
    // Prevents duplicate in-process requests from issuing the same biller command concurrently.
    // A multi-instance deployment must replace this with a database/distributed lease.
    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> ProcessingLocks = new();
    private readonly PayLinkDbContext _db;
    private readonly IAccountService _accounts;
    private readonly IWalletService _wallet;
    private readonly RefundService _refunds;
    private readonly IFeeCalculator _fees;
    private readonly IBillerAdapterFactory _billers;
    private readonly FraudCheckService _fraud;
    private readonly IPaymentEventPublisher _events;
    private readonly IEventBus _eventBus;
    private readonly PaymentRetryOptions _retryOptions;
    private readonly ILogger<PaymentOrchestrator> _logger;
    private readonly IBillerCatalog? _catalog;
    private readonly BillInquiryService? _inquiries;

    public PaymentOrchestrator(PayLinkDbContext db, IAccountService accounts, IWalletService wallet,
        RefundService refunds, IFeeCalculator fees, IBillerAdapterFactory billers, FraudCheckService fraud,
        IPaymentEventPublisher events, IEventBus eventBus,
        IOptions<PaymentRetryOptions> retryOptions, ILogger<PaymentOrchestrator> logger,
        IBillerCatalog? catalog = null, BillInquiryService? inquiries = null)
    {
        _db = db; _accounts = accounts; _wallet = wallet; _refunds = refunds; _fees = fees; _billers = billers;
        _fraud = fraud;
        _events = events;
        _eventBus = eventBus;
        _retryOptions = retryOptions.Value;
        _logger = logger;
        _catalog = catalog;
        _inquiries = inquiries;
        if (_retryOptions.UnknownRetryDelayMinutes.Length == 0 ||
            _retryOptions.UnknownRetryDelayMinutes.Any(delay => delay < 1))
            throw new InvalidOperationException("Unknown retry delays must contain positive minute values.");
    }

    public async Task<PaymentResponse> PayAsync(
        PaymentRequest request,
        Guid actorId,
        CancellationToken cancellationToken,
        bool deferProcessing = false)
    {
        ValidateRequest(request);
        var hash = RequestHash(request);
        var customer = await _accounts.GetAccountAsync(request.CustomerId)
            ?? throw new KeyNotFoundException("Customer account not found.");
        if (customer.AccountType != "Customer" || customer.WalletId is null)
            throw new InvalidOperationException("A customer wallet is required.");
        if (actorId == request.CustomerId && request.AgentId.HasValue)
            throw new UnauthorizedAccessException("A customer cannot submit an agent identity.");
        if (actorId != request.CustomerId && (request.AgentId != actorId ||
            (await _accounts.GetAccountAsync(actorId))?.AccountType != "Agent"))
            throw new UnauthorizedAccessException("Only the customer or the assigned agent can submit this payment.");

        if (_inquiries is not null && !request.InquiryId.HasValue)
            throw new ArgumentException("A valid bill inquiry is required before payment.");

        BillInquiry? inquiry = null;
        if (request.InquiryId.HasValue && _inquiries is not null)
        {
            inquiry = await _inquiries.GetValidAsync(request.InquiryId.Value, request.CustomerId,
                cancellationToken) ?? throw new ArgumentException("The bill inquiry is missing or expired.");
            if (inquiry.ServiceId != request.ServiceId ||
                !string.Equals(inquiry.BillerCode, request.BillerCode, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(inquiry.AccountReference, request.BillerAccountRef, StringComparison.Ordinal) ||
                inquiry.Amount != request.Amount)
                throw new ArgumentException("The payment does not match the bill inquiry.");
        }

        // Authorize the caller before replaying an idempotent result.
        var existing = await _db.IdempotencyRecords.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Key == request.IdempotencyKey, cancellationToken);
        if (existing != null)
        {
            return deferProcessing
                ? await ReplayOrEnqueueAsync(existing, hash, actorId, cancellationToken)
                : await ReplayOrResumeAsync(existing, hash, actorId, cancellationToken);
        }

        if (_catalog != null)
        {
            var inputName = request.BillerCode.Trim().ToUpperInvariant() switch
            {
                "ELECTROCO" => "meterNumber",
                "AQUACO" => "customerNumber",
                "TOPUPNET" => "phoneNumber",
                _ => throw new KeyNotFoundException($"No biller input mapping exists for '{request.BillerCode}'.")
            };
            var validation = await _catalog.ValidatePaymentAsync(
                request.ServiceId, request.Amount,
                new Dictionary<string, string> { [inputName] = request.BillerAccountRef },
                cancellationToken);
            if (!validation.IsValid || validation.Service == null)
                throw new ArgumentException(string.Join(" ", validation.Errors));
            if (!string.Equals(validation.Service.BillerCode, request.BillerCode, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The selected service does not belong to the requested biller.");
        }

        var agentWalletId = await ResolveAgentWalletIdAsync(
            request.AgentId);

        var fee = inquiry?.Fee ?? await _fees.CalculateAsync(request.ServiceId, request.BillerCode,
            request.Amount, DateTime.UtcNow, cancellationToken);
        if (fee < 0m || fee != decimal.Round(fee, 2))
            throw new InvalidOperationException("Fee calculator returned an invalid EGP amount.");

        var fraudDecision = await _fraud.CheckAsync(
            new FraudContext(request.CustomerId, request.Amount, customer, DateTime.UtcNow, actorId), cancellationToken);

        var payment = new Payment(request.CustomerId, request.AgentId, agentWalletId, request.ServiceId,
            customer.WalletId.Value, request.BillerCode, request.BillerAccountRef, request.Amount, fee);

        _db.Payments.Add(payment);
        AddTransition(payment, null, PaymentStatus.Initiated, "PaymentCreated");
        if (!fraudDecision.Allowed)
        {
            payment.TransitionTo(PaymentStatus.Rejected, fraudDecision.Reason);
            AddTransition(payment, PaymentStatus.Initiated, PaymentStatus.Rejected, "FraudRejected");
        }

        var idempotency = new IdempotencyRecord(request.IdempotencyKey, hash,
            payment.Id, JsonSerializer.Serialize(ToResponse(payment)));
        _db.IdempotencyRecords.Add(idempotency);
        if (deferProcessing && fraudDecision.Allowed)
            _db.PaymentDispatches.Add(new PaymentDispatch(payment.Id, actorId));
        try
        {
            // Claim the unique idempotency key before reserving money or contacting the biller.
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _db.ChangeTracker.Clear();
            var winner = await _db.IdempotencyRecords.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Key == request.IdempotencyKey, cancellationToken);
            if (winner != null)
            {
                return deferProcessing
                    ? await ReplayOrEnqueueAsync(winner, hash, actorId, cancellationToken)
                    : await ReplayOrResumeAsync(winner, hash, actorId, cancellationToken);
            }
            throw;
        }

        if (!fraudDecision.Allowed || deferProcessing)
            return ToResponse(payment);

        return await ProcessWithLockAsync(payment.Id, actorId, cancellationToken);
    }

    private async Task<PaymentResponse> ReplayOrResumeAsync(IdempotencyRecord existing, string requestHash,
        Guid actorId, CancellationToken cancellationToken)
    {
        if (!CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(existing.RequestHash), Encoding.UTF8.GetBytes(requestHash)))
            throw new InvalidOperationException("Idempotency key was already used for a different request.");

        var original = JsonSerializer.Deserialize<PaymentResponse>(existing.ResponseSnapshot)
            ?? throw new InvalidOperationException("Stored idempotency response is invalid.");

        var current = await _db.Payments.AsNoTracking()
            .SingleOrDefaultAsync(p => p.Id == existing.PaymentId, cancellationToken)
            ?? throw new InvalidOperationException("Idempotency record references a missing payment.");

        // If the first request completed, replay its exact response even if a later callback
        // or reconciliation has advanced the payment. Initiated means the first request may
        // have stopped between its database and wallet commits, so resume idempotently.
        if (original.Status != PaymentStatus.Initiated && current.Status != PaymentStatus.Initiated &&
            current.Status != PaymentStatus.FundsHeld && current.Status != PaymentStatus.SentToBiller)
            return original;

        return await ProcessWithLockAsync(existing.PaymentId, actorId, cancellationToken);
    }

    private async Task<PaymentResponse> ReplayOrEnqueueAsync(IdempotencyRecord existing, string requestHash,
        Guid actorId, CancellationToken cancellationToken)
    {
        if (!CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(existing.RequestHash), Encoding.UTF8.GetBytes(requestHash)))
            throw new InvalidOperationException("Idempotency key was already used for a different request.");

        var original = JsonSerializer.Deserialize<PaymentResponse>(existing.ResponseSnapshot)
            ?? throw new InvalidOperationException("Stored idempotency response is invalid.");

        var current = await _db.Payments.AsNoTracking()
            .SingleOrDefaultAsync(p => p.Id == existing.PaymentId, cancellationToken)
            ?? throw new InvalidOperationException("Idempotency record references a missing payment.");

        if (original.Status != PaymentStatus.Initiated && current.Status != PaymentStatus.Initiated &&
            current.Status != PaymentStatus.FundsHeld && current.Status != PaymentStatus.SentToBiller)
            return original;

        var dispatchExists = await _db.PaymentDispatches.AsNoTracking()
            .AnyAsync(d => d.PaymentId == existing.PaymentId, cancellationToken);
        if (!dispatchExists)
        {
            _db.PaymentDispatches.Add(new PaymentDispatch(existing.PaymentId, actorId));
            await _db.SaveChangesAsync(cancellationToken);
        }

        return original;
    }

    public Task<PaymentResponse> ProcessDispatchedAsync(Guid paymentId, Guid actorId,
        CancellationToken cancellationToken) =>
        ProcessWithLockAsync(paymentId, actorId, cancellationToken);

    private async Task<PaymentResponse> ProcessWithLockAsync(Guid paymentId, Guid actorId,
        CancellationToken cancellationToken)
    {
        var gate = ProcessingLocks.GetOrAdd(paymentId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            var payment = await _db.Payments.SingleAsync(p => p.Id == paymentId, cancellationToken);
            var idempotency = await _db.IdempotencyRecords.SingleAsync(
                i => i.PaymentId == paymentId, cancellationToken);
            var original = JsonSerializer.Deserialize<PaymentResponse>(idempotency.ResponseSnapshot)
                ?? throw new InvalidOperationException("Stored idempotency response is invalid.");

            if (payment.Status is PaymentStatus.Initiated or PaymentStatus.FundsHeld)
            {
                // Resolve before reserve: an unavailable biller must never leave a new hold behind.
                var adapter = _billers.GetAdapter(payment.BillerCode);
                var reserved = await _wallet.ReserveAsync(payment.WalletId, payment.Total, payment.Id, actorId);
                if (!reserved)
                {
                    if (payment.Status == PaymentStatus.Initiated)
                    {
                        payment.TransitionTo(PaymentStatus.Rejected, "Insufficient wallet balance.");
                        AddTransition(payment, PaymentStatus.Initiated, PaymentStatus.Rejected, "InsufficientFunds");
                        idempotency.UpdateResponse(JsonSerializer.Serialize(ToResponse(payment)));
                        await _db.SaveChangesAsync(cancellationToken);
                    }
                    else if (payment.Status == PaymentStatus.Rejected)
                    {
                        idempotency.UpdateResponse(JsonSerializer.Serialize(ToResponse(payment)));
                        await _db.SaveChangesAsync(cancellationToken);
                    }
                    return ToResponse(payment);
                }

                if (payment.Status == PaymentStatus.Initiated)
                {
                    payment.TransitionTo(PaymentStatus.FundsHeld);
                    AddTransition(payment, PaymentStatus.Initiated, PaymentStatus.FundsHeld, "FundsReserved");
                }

                payment.TransitionTo(PaymentStatus.SentToBiller);
                AddTransition(payment, PaymentStatus.FundsHeld, PaymentStatus.SentToBiller, "BillerRequestSent");
                // Persist both payment transitions together after the wallet hold is committed.
                // If this save is interrupted, the existing hold and Initiated payment are
                // safely resumed by the idempotent retry path.
                await _db.SaveChangesAsync(cancellationToken);

                var result = await CallBillerAsync(adapter, payment, cancellationToken);
                await ApplyBillerResultAsync(payment, result, actorId, cancellationToken);
            }
            else if (payment.Status == PaymentStatus.SentToBiller)
            {
                // A retry after a process interruption must query status, never send the payment twice.
                var adapter = _billers.GetAdapter(payment.BillerCode);
                BillerPaymentResult result;
                try
                {
                    result = await adapter.QueryStatusAsync(payment.Reference, cancellationToken);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    result = new BillerPaymentResult(BillerResultStatus.Timeout, Message: "Biller status query timed out.");
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    result = new BillerPaymentResult(BillerResultStatus.Timeout, Message: $"Biller status is unknown: {ex.Message}");
                }
                await ApplyBillerResultAsync(payment, result, actorId, cancellationToken);
            }

            // Only replace the initial placeholder snapshot. A previously returned Unknown result
            // remains the original idempotent response even after a later callback resolves it.
            if (original.Status == PaymentStatus.Initiated && payment.Status != PaymentStatus.Initiated)
            {
                idempotency.UpdateResponse(JsonSerializer.Serialize(ToResponse(payment)));
                await _db.SaveChangesAsync(cancellationToken);
                return ToResponse(payment);
            }
            return original.Status == PaymentStatus.Initiated ? ToResponse(payment) : original;
        }
        finally
        {
            gate.Release();
        }
    }

    private static async Task<BillerPaymentResult> CallBillerAsync(IBillerAdapter adapter,
        Payment payment, CancellationToken cancellationToken)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            return await adapter.PayAsync(
                new BillerPaymentCommand(payment.Reference, payment.BillerAccountRef, payment.Amount, "EGP"),
                timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new BillerPaymentResult(BillerResultStatus.Timeout, Message: "Biller did not respond within 10 seconds.");
        }
        catch (TimeoutException)
        {
            return new BillerPaymentResult(BillerResultStatus.Timeout, Message: "Biller timeout.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new BillerPaymentResult(BillerResultStatus.Timeout,
                Message: $"Biller outcome is unknown: {ex.Message}");
        }
    }

    public async Task<PaymentResponse?> GetByReferenceAsync(string reference, CancellationToken cancellationToken)
    {
        var payment = await _db.Payments.AsNoTracking()
            .SingleOrDefaultAsync(p => p.Reference == reference, cancellationToken);
        return payment == null ? null : ToResponse(payment);
    }

    public async Task<IReadOnlyList<PaymentTransition>> GetHistoryAsync(Guid paymentId, CancellationToken cancellationToken)
    {
        return await _db.PaymentTransitions.AsNoTracking().Where(t => t.PaymentId == paymentId)
            .OrderBy(t => t.At).ToListAsync(cancellationToken);
    }

    public async Task ApplyBillerResultAsync(Payment payment, BillerPaymentResult result,
        Guid actorId, CancellationToken cancellationToken)
    {
        string? eventType = null;
        PaymentCompletedEvent? completedEvent = null;
        PaymentRefundedEvent? refundedEvent = null;
        switch (result.Status)
        {
            case BillerResultStatus.Confirmed:
                if (payment.Status is not (PaymentStatus.SentToBiller or PaymentStatus.Unknown))
                    return;
                var previousComplete = payment.Status;
                payment.TransitionTo(PaymentStatus.Completed);
                AddTransition(payment, previousComplete, PaymentStatus.Completed, "BillerConfirmed");
                await _wallet.CaptureAsync(payment.Id, actorId);
                eventType = "PaymentCompleted";
                completedEvent = new PaymentCompletedEvent(
                    EventId: Guid.NewGuid(),
                    PaymentId: payment.Id,
                    PaymentReference: payment.Reference,
                    CustomerId: payment.CustomerId,
                    AgentId: payment.AgentId,
                    AgentWalletId: payment.AgentWalletId,
                    ServiceFee: payment.Fee,
                    Currency: "EGP",
                    OccurredAt: DateTimeOffset.UtcNow,
                    Version: 1);
                break;

            case BillerResultStatus.Refused:
                if (payment.Status is PaymentStatus.SentToBiller or PaymentStatus.Unknown)
                {
                    var previousFailed = payment.Status;
                    payment.TransitionTo(PaymentStatus.Failed,
                        result.Message ?? result.ErrorCode ?? "Biller refused payment.");
                    AddTransition(payment, previousFailed, PaymentStatus.Failed, "BillerRefused");
                    await _db.SaveChangesAsync(cancellationToken);
                }
                else if (payment.Status != PaymentStatus.Failed)
                {
                    return;
                }
                await _refunds.RefundFailedPaymentAsync(payment, actorId, cancellationToken);
                eventType = "PaymentRefunded";
                refundedEvent = new PaymentRefundedEvent(
                    EventId: Guid.NewGuid(),
                    PaymentId: payment.Id,
                    PaymentReference: payment.Reference,
                    CustomerId: payment.CustomerId,
                    Reason: payment.FailureReason ?? "The biller refused the payment.",
                    OccurredAt: DateTimeOffset.UtcNow,
                    Version: 1);
                break;

            case BillerResultStatus.Timeout:
            case BillerResultStatus.Accepted:
                if (payment.Status != PaymentStatus.SentToBiller) return;
                payment.TransitionTo(PaymentStatus.Unknown, result.Message ?? "Biller outcome is not yet known.");
                AddTransition(payment, PaymentStatus.SentToBiller, PaymentStatus.Unknown, "BillerTimeoutOrPending");
                _db.UnknownPaymentRetries.Add(new UnknownPaymentRetry(payment.Id, _retryOptions.UnknownRetryDelayMinutes[0]));
                eventType = "PaymentUnknown";
                break;
        }

        PaymentEventOutbox? outbox = null;
        if (completedEvent is not null)
        {
            outbox = new PaymentEventOutbox(
                completedEvent.EventId,
                completedEvent.PaymentId,
                nameof(PaymentCompletedEvent),
                JsonSerializer.Serialize(completedEvent),
                completedEvent.OccurredAt.UtcDateTime);
            _db.PaymentEventOutboxes.Add(outbox);
        }
        else if (refundedEvent is not null)
        {
            outbox = new PaymentEventOutbox(
                refundedEvent.EventId,
                refundedEvent.PaymentId,
                nameof(PaymentRefundedEvent),
                JsonSerializer.Serialize(refundedEvent),
                refundedEvent.OccurredAt.UtcDateTime);
            _db.PaymentEventOutboxes.Add(outbox);
        }

        await _db.SaveChangesAsync(cancellationToken);
        if (eventType != null)
        {
            try
            {
                if (completedEvent is not null)
                {
                    await _eventBus.PublishAsync(completedEvent, cancellationToken);
                }
                else if (refundedEvent is not null)
                {
                    await _eventBus.PublishAsync(refundedEvent, cancellationToken);
                }
                else
                {
                    await _events.PublishAsync(
                        new PaymentEvent(payment.Id, eventType, DateTime.UtcNow),
                        cancellationToken);
                }

                if (outbox is not null)
                {
                    outbox.MarkProcessed(DateTime.UtcNow);
                    await _db.SaveChangesAsync(cancellationToken);
                }
            }
            catch (Exception ex)
            {
                if (outbox is not null)
                {
                    outbox.MarkFailed(DateTime.UtcNow, ex.Message);
                    await _db.SaveChangesAsync(cancellationToken);
                }
                // Payment persistence and wallet finalization must not depend on event availability.
                _logger.LogError(ex, "Could not publish {EventType} for payment {PaymentId}.", eventType, payment.Id);
            }
        }
    }

    public async Task<bool> HandleTopUpNetCallbackAsync(string paymentReference, bool succeeded,
        string? providerReference, string? errorCode, Guid actorId, CancellationToken cancellationToken)
    {
        var paymentId = await _db.Payments.AsNoTracking()
            .Where(p => p.Reference == paymentReference && p.BillerCode.ToUpper() == "TOPUPNET")
            .Select(p => (Guid?)p.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (!paymentId.HasValue) return false;

        var gate = ProcessingLocks.GetOrAdd(paymentId.Value, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            var payment = await _db.Payments.SingleAsync(p => p.Id == paymentId.Value, cancellationToken);
            if (payment.Status is not (PaymentStatus.SentToBiller or PaymentStatus.Unknown))
                return true; // Duplicate or stale callback for an already-final payment.

            var result = succeeded
                ? new BillerPaymentResult(BillerResultStatus.Confirmed, providerReference)
                : new BillerPaymentResult(BillerResultStatus.Refused, providerReference,
                    errorCode ?? "TOPUPNET_FAILED", "TopUpNet reported that the top-up failed.");
            await ApplyBillerResultAsync(payment, result, actorId, cancellationToken);
            return true;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<PaymentResponse> QueryUnknownAsync(Guid paymentId, Guid actorId, CancellationToken cancellationToken)
    {
        var payment = await _db.Payments.SingleOrDefaultAsync(p => p.Id == paymentId, cancellationToken)
            ?? throw new KeyNotFoundException("Payment not found.");
        if (payment.Status != PaymentStatus.Unknown)
            return ToResponse(payment);

        var retry = await _db.UnknownPaymentRetries.SingleOrDefaultAsync(r => r.PaymentId == paymentId, cancellationToken)
            ?? throw new InvalidOperationException("Unknown-payment retry record is missing.");
        if (retry.Exhausted || retry.NextAttemptAt > DateTime.UtcNow)
            throw new InvalidOperationException("Unknown payment is not due for another query.");
        var result = await _billers.GetAdapter(payment.BillerCode).QueryStatusAsync(payment.Reference, cancellationToken);
        retry.RecordAttempt(_retryOptions.UnknownRetryDelayMinutes);
        if (result.Status is BillerResultStatus.Confirmed or BillerResultStatus.Refused)
            await ApplyBillerResultAsync(payment, result, actorId, cancellationToken);
        else
            await _db.SaveChangesAsync(cancellationToken);
        return ToResponse(payment);
    }

    public async Task<int> RunDueUnknownQueriesAsync(Guid serviceActorId, CancellationToken cancellationToken)
    {
        var dueIds = await _db.UnknownPaymentRetries.AsNoTracking()
            .Where(r => !r.Exhausted && r.NextAttemptAt <= DateTime.UtcNow)
            .Select(r => r.PaymentId).ToListAsync(cancellationToken);
        var processed = 0;
        foreach (var paymentId in dueIds)
        {
            try
            {
                await QueryUnknownAsync(paymentId, serviceActorId, cancellationToken);
                processed++;
            }
            catch (Exception ex) when (ex is HttpRequestException or TimeoutException ||
                (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
            {
                var retry = await _db.UnknownPaymentRetries.SingleOrDefaultAsync(
                    r => r.PaymentId == paymentId, cancellationToken);
                if (retry != null)
                {
                    retry.RecordAttempt(_retryOptions.UnknownRetryDelayMinutes);
                    await _db.SaveChangesAsync(cancellationToken);
                }
                processed++;
            }
        }
        return processed;
    }

    private static PaymentResponse ToResponse(Payment p) =>
        new(p.Id, p.Reference, p.Status, p.Amount, p.Fee, p.Total, p.FailureReason, p.CreatedAt);

    private void AddTransition(Payment payment, PaymentStatus? from, PaymentStatus to, string name) =>
        _db.PaymentTransitions.Add(new PaymentTransition(payment.Id, from, to, name));

    private static void ValidateRequest(PaymentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey) || request.IdempotencyKey.Length > 128)
            throw new ArgumentException("A 1-128 character idempotency key is required.");
        if (request.CustomerId == Guid.Empty || request.ServiceId == Guid.Empty)
            throw new ArgumentException("Customer and service are required.");
        if (string.IsNullOrWhiteSpace(request.BillerCode) || string.IsNullOrWhiteSpace(request.BillerAccountRef))
            throw new ArgumentException("Biller code and account reference are required.");
        if (request.Amount <= 0m || request.Amount > 9999999999999999.99m ||
            request.Amount != decimal.Round(request.Amount, 2))
            throw new ArgumentOutOfRangeException(nameof(request.Amount), "Payment amount must be a positive EGP amount with at most two decimal places.");
    }

    private async Task<Guid?> ResolveAgentWalletIdAsync(Guid? agentId)
    {
        if (!agentId.HasValue)
        {
            return null;
        }

        var agent = await _accounts.GetAccountAsync(agentId.Value);
        if (agent == null ||
            agent.AccountType != "Agent" ||
            !agent.WalletId.HasValue ||
            agent.WalletId.Value == Guid.Empty)
        {
            throw new InvalidOperationException(
                "The payment agent must have a valid wallet.");
        }

        return agent.WalletId.Value;
    }

    private static string RequestHash(PaymentRequest request)
    {
        var canonical = $"{request.CustomerId}|{request.AgentId}|{request.ServiceId}|{request.BillerCode.Trim().ToUpperInvariant()}|{request.BillerAccountRef.Trim()}|{request.Amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}
