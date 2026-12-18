# PayLink Requirements Pack

**Team 4 | Phase 1 | Due: Wednesday 25 November 2026 (internal deadline: Tuesday 24 November, 22:00)**
**Framework:** .NET (declared, fixed for Phase 2)
**Requirements lead:** Member A

---

## 1. Problem Summary

PayLink is a bill-payment and wallet company in Egypt. Millions of people use its mobile app, or an agent's shop terminal, to pay electricity, water, mobile and internet bills without queuing at the biller's office. Customers top up a digital wallet and pay from it. PayLink earns a small service fee on every payment and pays commission to agents.

The main challenge is that PayLink holds customers' money. If a customer is charged twice, or charged for a payment the biller never received, PayLink loses trust and money and may face the regulator. For that reason, every payment must move money in a controlled way: the amount is first held, then charged only after the biller confirms, and released if the payment fails. Every movement must be recorded, so the history can always be checked.

Each biller works differently. Some answer instantly, some are slow, some answer later through a callback, and one works by daily file. A biller can also be slow or down, and the system must not lose or duplicate money when that happens. Billers may also change their API, so the system must be built so that adding or changing a biller touches only one part.

The busiest days of the month, when bills are due, bring many payments at the same moment. The system must handle this load, block suspicious behaviour, and stay correct.

Our goal is a backend that is correct with money, easy to extend with new billers, and ready for heavy load.

## 2. Stakeholders

| Stakeholder | Role | Needs | Concerns |
| --- | --- | --- | --- |
| Customer | Pays bills from the wallet | Fast, clear payments; correct balance; receipt | Being charged twice or for a payment that failed |
| Agent | Pays and tops up on behalf of customers at a shop | Easy payments; commission credited correctly | Missing commission; blocked terminal |
| Biller companies (ElectroCo, AquaCo, TopUpNet, NetCo) | Issue bills and receive payments | Correct, on-time payments; matching records | Payments lost or duplicated; wrong amounts |
| Admin | Manages billers, services, fees and limits | Change values without redeploying; daily totals | Mistakes in configuration; no record of changes |
| Support employee | Handles customer complaints | Search a payment by reference and see its full history; block and unblock accounts | Unclear payment status; no way to trace a problem |
| Fraud and risk team | Prevents misuse | Limits and velocity rules enforced | Rapid or abnormal payments getting through |
| Regulator | Oversees money handling | Full audit trail of money movements and admin actions | Missing or altered records |
| PayLink management | Owns the business | Correct money, low losses, easy growth | Lost trust, financial loss, slow addition of billers |
| SMS provider | Delivers receipts | Valid requests | Downtime affecting notifications (the payment must still complete) |

## 3. Scope and Technology

### 3.1 Modules

| Module | Responsibility |
| --- | --- |
| Accounts and Wallet | Customers, agents, verification levels, wallets, ledger entries, holds, top-ups, refunds |
| Biller Catalog | Billers, services, required input fields, min and max amounts, active or disabled |
| Payment Processing | Payment life cycle, idempotency, orchestration of the payment steps |
| Biller Integration | One adapter per biller; timeout, retry and callback handling |
| Fees and Commissions | Fixed, percentage, tiered and promotion fees; agent commission |
| Notifications | SMS, email and push messages with retry; message templates |
| Fraud Checks (extra) | Daily limit, velocity and blocked-account checks as a chain of rules |
| Reconciliation (extra) | Nightly comparison with settlement files and a difference report |

### 3.2 Technology stack (declared by Member B)

- ASP.NET Core Web API (.NET), EF Core, xUnit
- Relational database: **[B to confirm the database choice]**
- `decimal` for all money values
- Docker and docker compose, GitHub Actions
- Diagrams: **[D to confirm Mermaid or PlantUML]**

### 3.3 Glossary

The same names are used in every document and diagram: Wallet, LedgerEntry, Hold, Payment, Biller, BillerService, Fee, Commission, Agent, Customer, IdempotencyKey, SettlementFile. The full glossary is in `/docs/glossary.md`.

## 4. User Stories

There are 37 user stories covering all 28 functional requirements (FR-1 to FR-28). Each story shows its FR, module, priority and, where it applies, the hard case from the brief that it covers. Acceptance criteria use given/when/then.

### 4.1 Wallet and Accounts (Member A)

#### US-A1 | FR-1 | Accounts and Wallet | Must
**As a** new customer, **I want** to register an account, **so that** I can use PayLink.
- **Given** I provide valid registration details, **when** I submit the registration, **then** a Customer and an empty Wallet are created and my verification level is Basic.
- **Given** an account already exists with the same phone number, **when** I try to register again, **then** the system rejects it with a clear message and creates nothing.

#### US-A2 | FR-2 | Accounts and Wallet | Should
**As an** admin, **I want** to upgrade a customer to Verified, **so that** the customer gets higher limits.
- **Given** a Basic customer, **when** the admin upgrades them, **then** the level becomes Verified and the daily limit changes from 5,000 EGP to 30,000 EGP.
- **Given** the upgrade happens, **when** it completes, **then** an audit log entry records who changed it, when and why.

#### US-A3 | FR-3 | Accounts and Wallet | Must
**As a** customer, **I want** to see my available balance, held balance and transaction history, **so that** I know where my money is.
- **Given** a wallet with 1,000.00 EGP and a held payment of 352.50 EGP, **when** I open my wallet, **then** I see available 647.50 and held 352.50.
- **Given** I have several ledger entries, **when** I open the history, **then** I see them newest first with type, amount and date.

#### US-A4 | FR-4 | Accounts and Wallet | Must
**As a** customer, **I want** to top up my wallet by simulated card, **so that** I have money to pay bills.
- **Given** a valid simulated card, **when** I top up 500.00 EGP, **then** a ledger entry of +500.00 is created and my available balance increases by 500.00.
- **Given** a declined simulated card, **when** I top up, **then** no ledger entry is created and I see the reason.

#### US-A5 | FR-4 | Accounts and Wallet | Must
**As an** agent, **I want** to top up a customer's wallet with cash, **so that** customers without cards can use PayLink.
- **Given** a customer gives cash to an agent, **when** the agent submits a top-up of 200.00 EGP, **then** the customer's wallet gets a +200.00 ledger entry that records the agent.
- **Given** the agent's account is blocked, **when** they try a top-up, **then** it is rejected.

#### US-A6 | FR-5 | Accounts and Wallet | Must
**As** PayLink management, **I want** every balance change recorded as a ledger entry, **so that** balances can be audited and never overwritten.
- **Given** any top-up, hold, charge, release or refund, **when** it happens, **then** exactly one LedgerEntry is created with amount, type, reference and timestamp.
- **Given** a wallet, **when** I recompute its balance from all ledger entries, **then** the result equals the balance the customer sees.
- **Given** the API and the code, **when** I review them, **then** no endpoint or method sets a balance directly; balances are only computed from ledger entries.

#### US-A7 | FR-21 | Accounts and Wallet | Should
**As a** support employee, **I want** to block and unblock an account, **so that** I can stop suspected fraud.
- **Given** an active account, **when** support blocks it, **then** new payments from it are rejected with the reason "account blocked".
- **Given** a blocked account, **when** support unblocks it, **then** payments are allowed again.
- **Given** block or unblock, **when** it happens, **then** it is written to the audit log with the support employee's name and reason.

### 4.2 Payments and Billers (Member B)

#### US-B1 | FR-9 | Payment Processing | Must
**As a** customer, **I want** to pay a bill from my wallet, **so that** I do not queue at the biller's office.
- **Given** a wallet with 1,000.00 EGP and an inquiry showing a total of 352.50 EGP, **when** I confirm payment to ElectroCo, **then** the payment reaches Completed and my available balance is 647.50.
- **Given** the payment amount is below 5 EGP or above 10,000 EGP, **when** I try to pay, **then** it is Rejected with the reason.

#### US-B2 | FR-10 | Payment Processing | Must | Hard case 1
**As a** customer on a slow network, **I want** a repeated request not to charge me twice, **so that** I only pay once.
- **Given** a payment was made with idempotency key K1, **when** the same request with K1 arrives again, **then** no new payment is created and the first result is returned.
- **Given** the original request with key K1 is still being processed, **when** the same request arrives, **then** the current status is returned and no second payment is created.
- **Given** two requests with K1 and different amounts, **when** the second arrives, **then** it is rejected as a conflict.

#### US-B3 | FR-11 | Payment Processing | Must
**As a** developer, **I want** payments to follow only the allowed life cycle, **so that** money state stays correct.
- **Given** a payment in Initiated, **when** fraud checks pass and funds are enough, **then** it moves to FundsHeld; otherwise it moves to Rejected.
- **Given** a payment in FundsHeld, SentToBiller, Unknown or Failed, **when** the matching event happens, **then** it moves only as defined in the brief, section 2.5 (FundsHeld to SentToBiller; SentToBiller to Completed, Failed or Unknown; Unknown to Completed or Failed; Failed to Refunded).

#### US-B4 | FR-11 | Payment Processing | Must
**As** PayLink management, **I want** invalid transitions blocked, **so that** a final payment cannot change.
- **Given** a payment in Completed, Rejected or Refunded, **when** any event tries to change its state, **then** the change is refused and logged.
- **Given** a payment in Initiated, **when** something tries to move it straight to Completed, **then** the system refuses.

#### US-B5 | FR-12 | Payment Processing | Must
**As a** customer, **I want** my money held before the biller is called, **so that** I cannot overspend.
- **Given** a total of 352.50 EGP, **when** the payment passes fraud checks, **then** 352.50 moves from available to held before any request goes to the biller.
- **Given** the payment is in FundsHeld, **when** I view my wallet, **then** the held amount is shown.

#### US-B6 | FR-12 | Payment Processing | Must | Hard case 3
**As a** customer, **I want** my held money released if the biller refuses, **so that** I do not lose money.
- **Given** AquaCo refuses with an error code, **when** the answer arrives, **then** the payment becomes Failed and the hold is released.
- **Given** the payment is Failed, **when** the release completes, **then** it becomes Refunded and I get an SMS with a clear reason.

#### US-B7 | FR-12 | Payment Processing | Must | Hard case 4
**As** PayLink management, **I want** concurrent payments not to overspend a wallet, **so that** balances never go negative.
- **Given** a wallet that covers only one payment, **when** two payments arrive at the same moment, **then** one succeeds and the other is Rejected.
- **Given** the test finishes, **when** I check the wallet, **then** the balance is never below zero.

#### US-B8 | FR-13 | Biller Integration | Must | Hard case 2
**As a** customer, **I want** to be told when a payment is still processing, **so that** I do not pay again.
- **Given** ElectroCo answers after 12 seconds (the timeout is 10), **when** the timeout passes, **then** the payment becomes Unknown and the money stays held.
- **Given** a payment is Unknown, **when** I check it, **then** I see "being processed".

#### US-B9 | FR-13 | Biller Integration | Must
**As** PayLink, **I want** Unknown payments re-queried automatically, **so that** they are resolved quickly.
- **Given** a payment is Unknown, **when** 1, 5 and 15 minutes pass, **then** the biller is queried at each time (3 retries in total).
- **Given** all 3 retries leave it unresolved, **when** the last retry ends, **then** it waits for reconciliation and is never refunded automatically.
- **Given** a retry gets a confirmation or a refusal, **when** the answer arrives, **then** the payment becomes Completed or Failed.

#### US-B10 | FR-14 | Biller Integration | Must | Hard case 6
**As** PayLink, **I want** to accept TopUpNet callbacks and ignore duplicates, **so that** a payment completes only once.
- **Given** TopUpNet replied "accepted", **when** its callback says "success", **then** the payment becomes Completed.
- **Given** the payment is already Completed, **when** the same "success" callback arrives again, **then** it is ignored and logged and no second charge or fee happens.
- **Given** a callback with an unknown reference, **when** it arrives, **then** it is ignored and logged.

#### US-B11 | FR-15 | Biller Integration | Must
**As a** customer, **I want** to pay billers that use different formats, **so that** I can pay all my bills in one app.
- **Given** ElectroCo (REST JSON), AquaCo (XML) and TopUpNet (async JSON), **when** I pay each, **then** each works through its own adapter and the rest of the system sees one common interface.
- **Given** NetCo (daily batch), **when** the team chooses to build it, **then** payments are collected into a daily batch file and the result file is read the next morning (optional).

#### US-B12 | FR-15 | Biller Integration | Must | Hard case 8
**As a** developer, **I want** to add a new biller without changing existing modules, **so that** PayLink is easy to extend.
- **Given** a new biller, **when** I add one adapter and its configuration, **then** payments to it work.
- **Given** that change, **when** I check the diff, **then** only the Biller Integration module and configuration changed.

#### US-B13 | FR-15 | Biller Integration | Must
**As a** customer, **I want** a problem at one biller not to stop my other payments, **so that** I can still pay my other bills.
- **Given** the ElectroCo mock is told to fail, **when** I pay AquaCo and TopUpNet, **then** those payments complete normally.
- **Given** the ElectroCo mock is told to fail, **when** I pay ElectroCo, **then** the payment ends as Failed or Unknown according to the life cycle rules and no other biller is affected.

### 4.3 Fees, Fraud, Notifications and Agent (Member C)

#### US-C1 | FR-16 | Fees and Commissions | Must
**As a** customer, **I want** to see the correct fee for each biller type, **so that** the total is fair and clear.
- **Given** electricity or water, **when** the fee is calculated, **then** it is 2.50 EGP.
- **Given** a mobile top-up of 100 EGP, **when** the fee is calculated, **then** it is 1.50 EGP; for 50 EGP it is the 1.00 EGP minimum.
- **Given** internet payments, **when** the amount is 200 EGP, **then** the fee is 2 EGP; when it is 250 EGP, the fee is 4 EGP.
- **Given** any calculation, **when** it runs, **then** it uses exact decimals, never floating point.

#### US-C2 | FR-16 | Fees and Commissions | Must
**As** PayLink management, **I want** a promotion period with zero fee for one biller, **so that** we can run campaigns.
- **Given** a promotion for ElectroCo from date S to date E, **when** a customer pays ElectroCo within that period, **then** the fee is 0.00.
- **Given** a date outside the period, or a different biller, **when** the fee is calculated, **then** the normal fee applies.

#### US-C3 | FR-17 | Fees and Commissions | Should
**As an** agent, **I want** to pay a bill on behalf of a customer and earn commission, **so that** I earn from my shop.
- **Given** an agent payment with a 2.50 EGP fee, **when** it reaches Completed, **then** 1.00 EGP (40% of the fee) is credited to the agent's wallet.
- **Given** the payment fails, **when** it ends in Failed or Refunded, **then** no commission is paid.
- **Given** a promotion makes the fee 0.00, **when** an agent payment completes, **then** no commission is credited.

#### US-C4 | FR-18 | Fraud Checks | Must
**As** PayLink, **I want** payments over the limits rejected with a clear reason, **so that** customers understand why.
- **Given** a Basic account that already paid 4,900 EGP today, **when** it pays 200 EGP, **then** the payment is Rejected with "daily limit exceeded".
- **Given** a Basic account with a 4,900 EGP payment still in FundsHeld, **when** it submits another 200 EGP payment, **then** it is Rejected, because held payments count toward the daily limit.
- **Given** a Verified account, **when** its daily total would pass 30,000 EGP, **then** it is Rejected.
- **Given** a single payment above 10,000 EGP, **when** I pay, **then** it is Rejected with "above maximum".

#### US-C5 | FR-19 | Fraud Checks | Should
**As** PayLink risk team, **I want** accounts that pay too fast to be blocked, **so that** fraud is limited.
- **Given** 5 payments in 60 seconds, **when** a 6th arrives in the same window, **then** it is rejected and the account is blocked for 10 minutes.
- **Given** the 10 minutes have passed, **when** the customer pays again, **then** the payment is accepted.

#### US-C6 | FR-22 | Notifications | Must
**As a** customer, **I want** an SMS and a push message when my payment completes or fails, **so that** I know the result.
- **Given** a payment reaches Completed, **when** it completes, **then** I receive an SMS and a push message.
- **Given** a payment reaches Failed, **when** it fails, **then** I receive an SMS with the reason.

#### US-C7 | FR-23 | Notifications | Should | Hard case 5
**As** PayLink, **I want** failed notifications retried, **so that** customers still get their receipt.
- **Given** the SMS provider is down when a payment completes, **when** sending fails, **then** the payment is still Completed.
- **Given** a failed message, **when** 3 retries also fail, **then** it is marked undelivered.

#### US-C8 | FR-24 | Fees and Commissions | Should
**As an** admin, **I want** to edit fee and limit values without redeploying, **so that** business changes are fast.
- **Given** a new daily limit entered by the admin, **when** it is saved, **then** the next payment uses it without a restart.
- **Given** any change, **when** it is saved, **then** an audit entry records who, when and the old and new values.

### 4.4 Admin, Support and Reconciliation (Member D)

#### US-D1 | FR-6 | Biller Catalog | Must
**As an** admin, **I want** to add, edit and disable billers and services, **so that** the catalog stays current.
- **Given** valid biller details, **when** I add a biller, **then** it appears in the catalog with its input fields and min and max amounts.
- **Given** an active biller, **when** I disable it, **then** customers cannot start new payments to it.

#### US-D2 | FR-7 | Biller Catalog | Must
**As a** customer, **I want** to see the list of billers and the fields each requires, **so that** I know what to enter.
- **Given** active billers, **when** I open the catalog, **then** I see each biller and its services.
- **Given** ElectroCo, **when** I select it, **then** I see "meter number" as a required field; for TopUpNet, "phone number".

#### US-D3 | FR-8 | Payment Processing | Must
**As a** customer, **I want** to run a bill inquiry and see the amount, fee and total before paying, **so that** there are no surprises.
- **Given** a meter number with a bill of 350.00 EGP, **when** I run the inquiry, **then** I see amount 350.00, fee 2.50 and total 352.50.
- **Given** the biller does not know the number, **when** I run the inquiry, **then** I see a clear error and no payment is created.

#### US-D4 | FR-20 | Payment Processing | Must
**As a** support employee, **I want** to search a payment by reference and see its full history, **so that** I can answer complaints.
- **Given** a payment reference, **when** I search, **then** I see the payment and all state changes with times.
- **Given** an unknown reference, **when** I search, **then** I see "not found".

#### US-D5 | FR-25 | Accounts and Wallet | Must
**As** PayLink management, **I want** every money movement and admin action in an audit log, **so that** we can answer regulators.
- **Given** any money movement or admin action, **when** it happens, **then** an audit record stores who, when and why.
- **Given** a day of payments, **when** I compare money movements to audit records, **then** 100% have one.

#### US-D6 | FR-26 | Reconciliation | Should
**As a** support employee, **I want** a daily reconciliation report from the biller's settlement file, **so that** I can find mismatches.
- **Given** a settlement file and PayLink's records, **when** reconciliation runs, **then** a report lists matched and different payments.
- **Given** an Unknown payment that the biller never received, **when** reconciliation runs, **then** it becomes Failed and its hold is then released.

#### US-D7 | FR-26 | Reconciliation | Should | Hard case 7
**As a** support employee, **I want** differences flagged, **so that** I can review them.
- **Given** the settlement file lists a payment that PayLink has as Failed, **when** reconciliation runs, **then** the difference is flagged in the report for review.
- **Given** a difference, **when** it is flagged, **then** no money is moved automatically.

#### US-D8 | FR-27 | Payment Processing | Could
**As a** customer, **I want** to request a refund of a completed payment, **so that** I can fix a mistake.
- **Given** a Completed payment, **when** I request a refund, **then** a refund request is created as "pending support approval" and the payment stays Completed.
- **Given** support approves it, **when** it is approved, **then** a compensating ledger entry returns the approved amount to my wallet, the payment state does not change, and I am notified.
- **Given** support rejects it, **when** it is rejected, **then** no money moves.

#### US-D9 | FR-28 | Payment Processing | Could
**As an** admin, **I want** daily totals, **so that** I can follow the business.
- **Given** a day of payments, **when** I open the totals, **then** I see payments, fees earned, commissions paid and failures per biller.
- **Given** a day with no payments, **when** I open the totals, **then** all values show 0.00.

## 5. Non-Functional Requirements

| ID | Category | Requirement | Target | How it is measured | Priority |
| --- | --- | --- | --- | --- | --- |
| NFR-1 | Correctness | No customer is charged twice for one payment, and no wallet balance goes below zero | 0 double charges and 0 negative balances in the duplicate-request and concurrent-payment tests (hard cases 1 and 4) | Automated tests in CI that fail the build if any wallet ends negative or any idempotency key produces two charges | Must |
| NFR-2 | Performance | The system keeps up with the busiest day of the month | 100 payments per second sustained for 1 minute against the mock billers | Load test run against docker compose; the report shows payments per second, error rate and the 95th percentile response time | Must |
| NFR-3 | Resilience | A biller outage does not stop payments to other billers | With ElectroCo switched off, 100% of AquaCo and TopUpNet test payments still complete | Integration test with a mock biller told to fail on purpose; other billers' results are checked (US-B13) | Must |
| NFR-4 | Modifiability | Adding a new biller is cheap and safe | Only the Biller Integration module and configuration change; 0 files changed in other modules | The change request (ElectroCo v2) and hard case 8; the pull-request diff file list is shown in the report | Must |
| NFR-5 | Auditability | Every money movement and admin action can be traced | 100% of money movements have an audit record with who, when and why | Test that compares the count of ledger entries and admin actions with the count of audit records; expected difference is 0 | Must |
| NFR-6 | Testability | Domain logic is well tested | At least 70% line coverage on domain logic, reported by CI on every push | Coverage report produced by the GitHub Actions workflow | Must |
| NFR-7 | Performance (team choice) | Customers get a fast answer from a fast biller | 95% of bill inquiry and payment requests to the ElectroCo mock answered in under 2 seconds | Same load test as NFR-2, measuring the 95th percentile | Should |
| NFR-8 | Data accuracy (team choice) | All money values are exact | 100% of money fields use the decimal type; 0 uses of float or double for money | Code review checklist plus a search of the source code in CI for float or double in money classes | Must |

Each NFR is checked by a test or a report, so it can be shown with a number at the final submission.

## 6. Priorities

Priorities use MoSCoW. Each story takes the priority of the functional requirement (FR) it comes from, as given in the project brief. No Must story is removed or downgraded.

| Priority | Meaning |
| --- | --- |
| Must | The system is not acceptable without it |
| Should | Important, built after the Musts, still required for the final system |
| Could | Useful, built only if time allows |

### 6.1 Story priority table

| Story | FR | Module | Priority | Hard case |
| --- | --- | --- | --- | --- |
| US-A1 | FR-1 | Accounts and Wallet | Must | |
| US-A2 | FR-2 | Accounts and Wallet | Should | |
| US-A3 | FR-3 | Accounts and Wallet | Must | |
| US-A4 | FR-4 | Accounts and Wallet | Must | |
| US-A5 | FR-4 | Accounts and Wallet | Must | |
| US-A6 | FR-5 | Accounts and Wallet | Must | |
| US-A7 | FR-21 | Accounts and Wallet | Should | |
| US-B1 | FR-9 | Payment Processing | Must | |
| US-B2 | FR-10 | Payment Processing | Must | 1 |
| US-B3 | FR-11 | Payment Processing | Must | |
| US-B4 | FR-11 | Payment Processing | Must | |
| US-B5 | FR-12 | Payment Processing | Must | |
| US-B6 | FR-12 | Payment Processing | Must | 3 |
| US-B7 | FR-12 | Payment Processing | Must | 4 |
| US-B8 | FR-13 | Biller Integration | Must | 2 |
| US-B9 | FR-13 | Biller Integration | Must | |
| US-B10 | FR-14 | Biller Integration | Must | 6 |
| US-B11 | FR-15 | Biller Integration | Must | |
| US-B12 | FR-15 | Biller Integration | Must | 8 |
| US-B13 | FR-15 | Biller Integration | Must | |
| US-C1 | FR-16 | Fees and Commissions | Must | |
| US-C2 | FR-16 | Fees and Commissions | Must | |
| US-C3 | FR-17 | Fees and Commissions | Should | |
| US-C4 | FR-18 | Fraud Checks | Must | |
| US-C5 | FR-19 | Fraud Checks | Should | |
| US-C6 | FR-22 | Notifications | Must | |
| US-C7 | FR-23 | Notifications | Should | 5 |
| US-C8 | FR-24 | Fees and Commissions | Should | |
| US-D1 | FR-6 | Biller Catalog | Must | |
| US-D2 | FR-7 | Biller Catalog | Must | |
| US-D3 | FR-8 | Payment Processing | Must | |
| US-D4 | FR-20 | Payment Processing | Must | |
| US-D5 | FR-25 | Accounts and Wallet | Must | |
| US-D6 | FR-26 | Reconciliation | Should | |
| US-D7 | FR-26 | Reconciliation | Should | 7 |
| US-D8 | FR-27 | Payment Processing | Could | |
| US-D9 | FR-28 | Payment Processing | Could | |

### 6.2 Summary

| Priority | Stories | FRs |
| --- | --- | --- |
| Must | 27 | 19 |
| Should | 8 | 7 |
| Could | 2 | 2 |
| **Total** | **37** | **28** |

All 28 FRs are covered and the total is above the minimum of 25 stories.

### 6.3 Traceability: FR to stories

| FR | Stories | FR | Stories |
| --- | --- | --- | --- |
| FR-1 | US-A1 | FR-15 | US-B11, US-B12, US-B13 |
| FR-2 | US-A2 | FR-16 | US-C1, US-C2 |
| FR-3 | US-A3 | FR-17 | US-C3 |
| FR-4 | US-A4, US-A5 | FR-18 | US-C4 |
| FR-5 | US-A6 | FR-19 | US-C5 |
| FR-6 | US-D1 | FR-20 | US-D4 |
| FR-7 | US-D2 | FR-21 | US-A7 |
| FR-8 | US-D3 | FR-22 | US-C6 |
| FR-9 | US-B1 | FR-23 | US-C7 |
| FR-10 | US-B2 | FR-24 | US-C8 |
| FR-11 | US-B3, US-B4 | FR-25 | US-D5 |
| FR-12 | US-B5, US-B6, US-B7 | FR-26 | US-D6, US-D7 |
| FR-13 | US-B8, US-B9 | FR-27 | US-D8 |
| FR-14 | US-B10 | FR-28 | US-D9 |

### 6.4 Hard case coverage

| Hard case (brief, section 2.7) | Story |
| --- | --- |
| 1. Same payment sent twice | US-B2 |
| 2. ElectroCo takes 12 seconds | US-B8 |
| 3. AquaCo refuses with an error code | US-B6 |
| 4. Two payments at the same moment | US-B7 |
| 5. SMS provider is down | US-C7 |
| 6. TopUpNet calls the callback twice | US-B10 |
| 7. Settlement file lists a payment PayLink has as Failed | US-D7 |
| 8. A new biller must be added | US-B12 |

### 6.5 Notes

- Hard cases 5 and 7 come from stories marked Should (US-C7, US-D7). The brief still requires an automated test for each of the 8 hard cases, so these two stories are built and tested in Phase 2 as if they were Must.
- Could stories (FR-27 refund request, FR-28 daily totals) are built last and are dropped first if time runs out.

## 7. Questions, Ambiguities and Decisions

"Found by" shows where each question came from: **Brief** (the brief gives the answer or hints at it), **AI** (asked by the AI assistant, see `/docs/prompt-log.md`) or **Team** (found by us while writing stories). Decisions marked *team decision* are assumptions that we chose and that can be changed with a team agreement.

| ID | Question | Found by | Decision | Affects |
| --- | --- | --- | --- | --- |
| AMB-1 | What happens to a payment in Unknown if the settlement file never arrives? | Brief | The payment stays Unknown and the funds stay held. It is never refunded automatically (brief, section 2.5). It appears in a "stuck payments" list for support. The age at which it appears is a configuration value (*team decision:* 3 days). | US-B9, US-D6 |
| AMB-2 | Is agent commission paid when the fee is 0 during a promotion? | Team | No. The commission is 40% of the fee, so 40% of 0.00 is 0.00. No commission ledger entry is created. | US-C2, US-C3 |
| AMB-3 | Is the daily limit counted on completed payments only, or also on held ones? | Team | It counts payments that are Completed or still active (FundsHeld, SentToBiller, Unknown). It does not count Rejected, Failed or Refunded payments. This stops a customer from going over the limit by sending many payments at the same time. *Team decision.* | US-C4 |
| AMB-4 | Do the limits apply to the bill amount or to the total with fee? | Team | Daily and single-payment limits apply to the bill amount only. The wallet balance check uses the total (amount plus fee). *Team decision.* | US-B1, US-C4 |
| AMB-5 | Does a refund return the service fee too? | Team | For a Failed payment, yes: the whole hold (amount plus fee) is released, and no fee income or commission is recorded. For a customer-requested refund of a Completed payment (Could), the approved amount and fee are returned only if support approves, and any agent commission is reversed. *Team decision.* | US-B6, US-D8 |
| AMB-6 | How are fees rounded? | Team | All money uses the decimal type with 2 places. Percentage fees round half up (away from zero). Example: 1.5% of 33.33 EGP is 0.49995, so the fee is 0.50 EGP, then the 1.00 EGP minimum applies. | US-C1 |
| AMB-7 | Does the velocity rule count rejected attempts, and which payment triggers the block? | Team | "More than 5 in 60 seconds" means the 6th payment is rejected and the account is blocked for 10 minutes. All submitted payment attempts count, but a repeated request with the same idempotency key does not. *Team decision.* | US-B2, US-C5 |
| AMB-8 | How long are idempotency keys kept, and what if the same key comes with different data? | Team | A key is unique per customer. The same key with the same data returns the original result, even if that payment is still in progress. The same key with different data is rejected as a conflict. Keys are kept for at least 24 hours (*team decision*). | US-B2 |
| AMB-9 | Can a customer pay part of a bill? | Brief | No. The customer pays the full amount from the inquiry. AquaCo rejects payments above the bill amount (brief, section 2.4), so partial and overpayments are out of scope. *Team decision.* | US-B1, US-D3 |
| AMB-10 | What if a TopUpNet callback arrives for an unknown reference, or says "success" for a payment already Failed? | Team | An unknown reference is ignored and logged. A "success" for a Failed payment is not applied, because the state machine does not allow it. The conflict is logged and flagged for support in the reconciliation report. No money moves automatically. | US-B10, US-D7 |
| AMB-11 | Is NetCo (daily batch) built? | Brief | Optional (FR-15). We design the Biller Integration module so it can be added, and build it only if time allows after the three required billers. | US-B11 |
| AMB-12 | When an agent pays for a customer, whose wallet is charged? | Team | The brief does not say. **Open: to be confirmed with the TA.** Working assumption: the agent's wallet pays (the customer gives the agent cash) and the agent earns the 40% commission. | US-A5, US-C3 |
| AMB-13 | Completed is a final state (brief, section 2.5), but FR-27 asks for a refund of a completed payment. How do both hold? | Team | The Payment state stays Completed. A refund request is a separate record with its own status (pending, approved, rejected). Approval creates compensating ledger entries and does not change the payment state. The Refunded state is used only for Failed payments. *Team decision.* | US-D8, US-B4 |

### Open points to confirm

- AMB-12 needs the TA's answer before the charged wallet is treated as final.
- AMB-3, AMB-5 and AMB-13 affect the class, state and ER diagrams, so they must be agreed with Member B and Member D before those diagrams are finished.
- Fee-income accounting must define its destination ledger/account and exactly-once behavior before the financial workflow is finalized.
- The bill-inquiry request/response contract must be agreed between Payment Processing and Biller Integration before the inquiry endpoint is finalized.
- Callback authentication must define signing, replay protection and secret-rotation rules before callback handling is finalized.
- Durable event delivery must define outbox/retry persistence and the evolution path beyond the initial in-process bus before event-driven deployment is finalized.
- The final payment-to-wallet-hold relationship must be agreed before cross-feature migrations are merged.
- The stable service identity used by the catalog and fee rules (`ServiceType` or `ServiceId`) must be agreed before service-ID-based pricing is added.

The detailed status and responsible members for these decisions are maintained
in [docs/contracts/phase2-shared-contracts.md](contracts/phase2-shared-contracts.md).

## 8. Roles

| Member | Role | Phase 1 deliverables |
| --- | --- | --- |
| A | Requirements and Product Lead | Requirements pack, user stories, NFRs, priorities, ambiguity list |
| B | Architecture Lead | Use-case, class and state diagrams, stack declaration |
| C | Quality and DevOps Lead | Repository, branch protection, .NET skeleton, Dockerfile, compose, CI |
| D | Design and Documentation Lead | Sequence and ER diagrams, prompt log, final PDF, `phase-1` tag |

Roles rotate in Phase 2.
