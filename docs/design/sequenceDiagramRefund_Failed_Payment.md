```mermaid
sequenceDiagram
autonumber

actor Customer
participant PaymentOrchestrator
participant BillerResult
participant Payment
participant RefundService
participant Refund
participant WalletService
participant Hold
participant Wallet



BillerResult-->>PaymentOrchestrator: REFUSED (direct response, or later retry / callback on an UNKNOWN payment)
PaymentOrchestrator->>PaymentOrchestrator: handleBillerResult(p, r)

Note over PaymentOrchestrator,Payment: Payment status before this step:<br/>SENT_TO_BILLER or UNKNOWN.<br/>UNKNOWN is never refunded automatically.<br/>Only a confirmed refusal can move it to FAILED.

PaymentOrchestrator->>Payment: billerRefused()
Note over Payment: SENT_TO_BILLER → FAILED<br/>(or UNKNOWN → FAILED after a confirmed refusal)
Payment-->>PaymentOrchestrator: Status = FAILED

PaymentOrchestrator->>RefundService: refundFailedPayment(p)

alt Payment status is not FAILED (for example UNKNOWN)
    Note over RefundService,Payment: Refund is not allowed.<br/>No automatic refund while the biller result is unknown.<br/>Funds stay held until a confirmed refusal or reconciliation result.
    RefundService-->>PaymentOrchestrator: Refund not performed
else Payment status is FAILED
    Note over RefundService,Refund: Internal action by RefundService:<br/>record a Refund for the failed payment with the original held amount.<br/>Refund has no declared methods, and no requestRefund or approve is used.

    RefundService->>WalletService: release(h)

    alt Hold release fails
        Note over WalletService,Hold: Hold stays ACTIVE.<br/>No RELEASE ledger entries are created.<br/>Held and available balances are unchanged.
        WalletService-->>RefundService: Release failed
        Note over RefundService,Payment: Payment stays FAILED.<br/>holdReleased() is NOT called, so no move to REFUNDED.<br/>Internal action: Refund status is not set to DONE.
        RefundService-->>PaymentOrchestrator: Refund not completed, funds still held
        PaymentOrchestrator-->>Customer: Payment refused, refund pending
    else Hold release succeeds
        Note over WalletService,Hold: Hold: ACTIVE → RELEASED.<br/>Internal action: RELEASE ledger entries are created for the original held amount.<br/>HELD bucket decreases and AVAILABLE bucket increases.
        WalletService->>Hold: Internal action: status = RELEASED
        WalletService-->>RefundService: Hold released, ledger entries recorded

        Note over WalletService,Wallet: Balances are not modified directly.<br/>They are computed from ledger entries.
        WalletService->>Wallet: getAvailableBalance()
        Wallet-->>WalletService: Available balance (original held amount returned)
        WalletService->>Wallet: getHeldBalance()
        Wallet-->>WalletService: Held balance (reduced by the released amount)

        RefundService->>Payment: holdReleased()
        Note over Payment: FAILED → REFUNDED (final)<br/>Allowed only after the hold is released.
        Payment-->>RefundService: Status = REFUNDED

        RefundService->>Refund: Internal action: status = DONE
        Note over RefundService,Refund: Refund has no declared methods,<br/>so the status update is an internal action.<br/>REQUESTED / APPROVED → DONE applies only if the refund<br/>was created in one of those states.

        RefundService-->>PaymentOrchestrator: Failed payment refunded
        PaymentOrchestrator-->>Customer: Payment refused, funds refunded
    end
end
```
