# PayLink User Stories (all modules, merged)

**Team 4 | Phase 1 | Source of truth for stories. The same text appears in Section 4 of requirements.md.**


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

