```mermaid
sequenceDiagram
autonumber

actor Customer
participant PO as PaymentOrchestrator
participant Idem as IdempotencyService
participant Account as AccountService
participant Payment
participant Fee as FeeCalculator
participant Fraud as FraudCheckService
participant Wallet as WalletService
participant Factory as BillerAdapterFactory
participant ElectroCo as ElectroCoAdapter
participant Result as BillerResult
participant Hold
participant Commission as CommissionCalculator
participant Agent
participant Publisher as PaymentEventPublisher
participant Notify as NotificationService
participant SMS as SmsChannel
participant Push as PushChannel
participant Notification
participant Scheduler as RetryScheduler
participant Query as QueryUnknownPaymentCommand

Customer->>PO: pay(req)
PO->>Idem: find(key)
Idem-->>PO: Existing record / no record

alt Existing record found
    Note over PO,Idem: Return responseSnapshot.<br/>Do not process the payment again.
    PO-->>Customer: Original responseSnapshot
else New request
    PO->>Customer: isBlocked(now)
    Customer-->>PO: blocked / not blocked
    Note over PO,Account: Read verificationLevel as an attribute.<br/>AccountService has no verification method in the class diagram.

    alt Account is blocked
        Note over PO,Payment: Create Payment internally with INITIATED status.
        PO->>Payment: changeState(REJECTED)
        PO->>Idem: save(r)
        Idem-->>PO: Saved
        PO-->>Customer: Rejected - account blocked
    else Account is not blocked
        PO->>Fee: calculate(s, amt, d)
        Fee-->>PO: fee
        Note over PO,Fee: Electricity fee is 2.50 EGP.<br/>An active promotion makes the fee 0 EGP.<br/>Total = bill amount + fee.
        Note over PO,Payment: Create Payment internally with INITIATED status.

        PO->>Fraud: runChain(ctx)
        Fraud-->>PO: Passed / failed with reason
        Note over Fraud: Check single-payment limits, daily limit by verificationLevel,<br/>velocity (maximum 5 payments in 60 seconds),<br/>and blocked account status.

        alt Fraud checks fail
            PO->>Payment: fraudFailed()
            Note over Payment: INITIATED → REJECTED
            PO->>Idem: save(r)
            Idem-->>PO: Saved
            PO-->>Customer: Rejected - fraud check failed
        else Fraud checks pass
            PO->>Wallet: hold(w, total, p)
            Note over Wallet,Hold: Move total from available balance to held balance.<br/>Create the corresponding ledger entries.
            Wallet-->>PO: Hold created / insufficient funds

            alt Insufficient funds
                PO->>Payment: changeState(REJECTED)
                Note over Payment: INITIATED → REJECTED
                PO->>Idem: save(r)
                Idem-->>PO: Saved
                PO-->>Customer: Rejected - insufficient funds
            else Funds held successfully
                PO->>Payment: fraudPassed()
                Note over Payment: INITIATED → FUNDS_HELD
                PO->>Factory: getAdapter(billerCode)
                Factory-->>PO: ElectroCoAdapter
                PO->>Payment: requestSent()
                Note over Payment: FUNDS_HELD → SENT_TO_BILLER
                PO->>ElectroCo: pay(req)
                ElectroCo-->>Result: BillerResult
                Result-->>PO: CONFIRMED / REFUSED / TIMEOUT

                alt CONFIRMED
                    PO->>PO: handleBillerResult(p, r)
                    PO->>Payment: billerConfirmed()
                    Note over Payment: SENT_TO_BILLER → COMPLETED
                    PO->>Wallet: capture(h)
                    Wallet-->>PO: Held amount captured
                    PO->>Wallet: credit(w, fee, 'Electricity service fee income')
                    Wallet-->>PO: Fee income ledger entry recorded

                    opt Agent involved
                        PO->>Commission: calculate(fee)
                        Commission-->>PO: Commission amount
                        PO->>Commission: credit(a, p)
                        Commission-->>Agent: Commission credited
                    end

                    PO->>Publisher: publish(e)
                    Publisher-->>PO: Event published
                    PO->>Notify: onPaymentEvent(e)
                    Notify->>SMS: send(n)
                    SMS-->>Notify: Sent / failed
                    Notify->>Push: send(n)
                    Push-->>Notify: Sent / failed
                    Note over Notify,Notification: On failure, call retry(n) up to 3 times.<br/>Update status using markFailedAttempt(),<br/>markSent(), or markUndelivered().
                    PO->>Idem: save(r)
                    Idem-->>PO: Saved
                    PO-->>Customer: Payment completed

                else REFUSED
                    PO->>PO: handleBillerResult(p, r)
                    PO->>Payment: billerRefused()
                    Note over Payment: SENT_TO_BILLER → FAILED
                    PO->>Wallet: release(h)
                    Wallet-->>PO: Hold released, ledger entries recorded
                    PO->>Payment: holdReleased()
                    Note over Payment: FAILED → REFUNDED, only after hold release
                    PO->>Publisher: publish(e)
                    Publisher-->>PO: Event published
                    PO->>Notify: onPaymentEvent(e)
                    Notify->>SMS: send(n)
                    SMS-->>Notify: Sent / failed
                    Notify->>Push: send(n)
                    Push-->>Notify: Sent / failed
                    Note over Notify,Notification: Retry failed notifications up to 3 times.<br/>Update notification status accordingly.
                    PO->>Idem: save(r)
                    Idem-->>PO: Saved
                    PO-->>Customer: Payment refused, funds refunded

                else TIMEOUT
                    PO->>Payment: timeout()
                    Note over Payment: SENT_TO_BILLER → UNKNOWN
                    Note over PO,Hold: Keep funds held.<br/>Never refund automatically while status is UNKNOWN.
                    Note over PO,Query: Create QueryUnknownPaymentCommand internally.
                    Query->>Query: getDelay()
                    Query-->>PO: 1, 5, or 15 minutes
                    PO->>Scheduler: schedule(cmd)
                    Scheduler-->>PO: Scheduled
                    PO->>Idem: save(r)
                    Idem-->>PO: Saved
                    PO-->>Customer: Status unknown, funds remain held

                    opt Asynchronous unknown-payment recovery
                        loop Up to 3 scheduled attempts at 1, 5, and 15 minutes
                            Scheduler->>Scheduler: runDue()
                            Scheduler->>Query: execute()
                            Query->>ElectroCo: queryStatus(ref)
                            ElectroCo-->>Result: BillerResult
                            Result-->>Query: CONFIRMED / REFUSED / no result

                            alt Later confirmation
                                Query->>PO: handleBillerResult(p, r)
                                PO->>Payment: billerConfirmed()
                                Note over Payment: UNKNOWN → COMPLETED
                                PO->>Wallet: capture(h)
                                Wallet-->>PO: Held amount captured
                                PO->>Wallet: credit(w, fee, 'Electricity service fee income')
                                Wallet-->>PO: Fee income ledger entry recorded

                                opt Agent involved
                                    PO->>Commission: calculate(fee)
                                    Commission-->>PO: Commission amount
                                    PO->>Commission: credit(a, p)
                                    Commission-->>Agent: Commission credited
                                end

                                PO->>Publisher: publish(e)
                                Publisher-->>PO: Event published
                                PO->>Notify: onPaymentEvent(e)
                                Notify->>SMS: send(n)
                                SMS-->>Notify: Sent / failed
                                Notify->>Push: send(n)
                                Push-->>Notify: Sent / failed
                                Note over Notify,Notification: Retry failed notifications up to 3 times.<br/>Update notification status accordingly.
                                PO->>Idem: save(r)
                                Idem-->>PO: Saved

                            else Later refusal
                                Query->>PO: handleBillerResult(p, r)
                                PO->>Payment: billerRefused()
                                Note over Payment: UNKNOWN → FAILED
                                PO->>Wallet: release(h)
                                Wallet-->>PO: Hold released
                                PO->>Payment: holdReleased()
                                Note over Payment: FAILED → REFUNDED
                                PO->>Publisher: publish(e)
                                Publisher-->>PO: Event published
                                PO->>Notify: onPaymentEvent(e)
                                Notify->>SMS: send(n)
                                SMS-->>Notify: Sent / failed
                                Notify->>Push: send(n)
                                Push-->>Notify: Sent / failed
                                Note over Notify,Notification: Retry failed notifications up to 3 times.<br/>Update notification status accordingly.
                                PO->>Idem: save(r)
                                Idem-->>PO: Saved

                            else No conclusive result
                                Note over Scheduler,Hold: Keep payment UNKNOWN and hold active.<br/>After 3 attempts, wait for reconciliation.<br/>Do not release the funds automatically.
                            end
                        end
                    end
                end
            end
        end
    end
end
```
