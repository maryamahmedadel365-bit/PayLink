# Prompt Log


| Date | Author | Stage | Tool and model | Prompt | Summary of answer | Verdict (accepted, fixed, rejected) and why |
| --- | --- | --- | --- | --- | --- | --- |
| 2026-11-22 | Ahmed Yasser | Requirements: story list | Claude [exact model name] | [paste your story-list prompt] | 36 stories for FR-1 to FR-28 in four files, with priorities and hard-case tags | Fixed: US-D8 let a Completed payment be refunded, but brief section 2.5 says Completed is final and only Failed leads to Refunded. I kept the payment Completed and made the refund a separate request with compensating ledger entries (AMB-13). |
| 2026-11-22 | Ahmed Yasser | Requirements: story list | Claude [exact model name] | [same prompt] | Same output | Fixed: US-B11 mixed three billers, NetCo and outage isolation in one story. I split out US-B13 for outage isolation (NFR-3), so the total is now 37. US-A6 also had an untestable criterion ("provides no way to set a balance"), which I rewrote as a code and API check. |
| 2026-11-22 | Ahmed Yasser | Requirements: problem summary | Claude [exact model name] | [paste your problem-summary prompt] | Draft summary of about 250 words and a 9-row stakeholder table | [Fixed or Accepted: write what you really did, for example "rewrote the summary in my own words; kept the SMS provider because B's use-case diagram has it as an actor"] |
| 2026-11-22 | Ahmed Yasser | Requirements: NFRs | Claude [exact model name] | [paste your NFR prompt] | 8 NFRs with targets and measurement methods | Fixed: NFR-7 said "excluding the biller's own time limit", which cannot be measured. I changed it to "95% of requests to the ElectroCo mock under 2 seconds". NFR-1 to NFR-6 match the brief's quality table. |
| 2026-11-23 | Ahmed Yasser | Requirements: ambiguities | Claude [exact model name] | [paste your "ask 12 questions, do not answer them" prompt] | List of ambiguities with proposed decisions | Fixed: the AI labelled rows "found by AI" before I had run the prompt. I changed them to "Team" so the report only claims what really happened. AMB-12 (whose wallet pays for an agent payment) is not in the brief, so it stays open until the TA answers. |
| 2026-11-23 | Ahmed Yasser | Requirements: priorities | Claude [exact model name] | [paste the check prompt, or write "not used, built by hand"] | Priority table, counts 27 Must, 8 Should, 2 Could | Accepted: I checked every story's priority against the FR table in the brief, and the counts add up to 37 stories and 28 FRs. |
|---|---|---|---|---|---|---|
| 24/11/2026 | Angam Maher | Design: Use Case Diagram | (claude) | [B-1](#b-1) | Generated use case diagram covering the main actors and system functionalities. However, all actors were grouped on the left side instead of being distributed clearly around the system boundary | (Fixed: The overall design was good, but the PlantUML text contained syntax errors that needed correction.) |
| 25/11/2026 | Angam Maher | Design: Class Diagram | (claude) | [B-2](#b-2) |Generated a detailed class diagram representing the system's classes, attributes, relationships, and modules. However, some lines overlapped, making parts of the diagram less readable. | (accepted : The design was good and comprehensive.) |
| 25/11/2026 | Angam Maher | Design: State Diagram (payment life cycle) | (chatgpt) | [B-3](#b-3) |(Generated a payment life-cycle state diagram showing the main states, transitions, and conditions. It covered the essential payment processing flow and financial integrity rules.) | (accepted:The diagram accurately represented the payment life cycle and followed the required business rules.) |
| 25/11/2026 | Yasmin Mohamed  | Design: ERD, candidate tables and attributes | ChatGPT | [D-1](#d-1) | Identified PayLink's main database tables and their attributes.Distinguished required tables from supporting tables. | Rejected unnecessary tables: NotificationTemplate, unsupported supporting tables.Removed attributes or entities not required by the project. |
| 25/11/2026 | Yasmin Mohamed  | Design: ERD, cardinalities and relationships | ChatGPT | [D-2](#d-2) | - Defined entity relationships and cardinalities. -Specified foreign keys and inheritance relationships. | Fixed User inheritance with Customer, Agent, and Staff.Fixed wallet ownership (only Customers and Agents have wallets).Fixed the missing User–Report relationship.Removed relationships referencing nonexistent (excluded) tables, such as BillInquiry. |
| 25/11/2026 | Yasmin Mohamed  | Design: ERD, Mermaid code (ERD.md) | ChatGPT | [D-3](#d-3) | - Converted the ERD into Mermaid syntax. -Fixed formatting and rendering issues. | Fixed invalid Mermaid syntax and formatting that gave error in the file. |
| 25/11/2026 | Yasmin Mohamed  | Design: Sequence Diagram, Pay a Bill (steps) | ChatGPT | [D-4](#d-4) | - Explained the payment process from request to biller response.- Covered success, failure, rejection, and unknown outcomes. | I accepted all steps gevin by AI because all steps were reasonable and it did not use non-exist metods or classes in the class diagram  |
| 25/11/2026 | Yasmin Mohamed  | Design: Sequence Diagram, Pay a Bill (Mermaid code) | ChatGPT | [D-5](#d-5) | Converted the steps into a Mermaid sequence diagram.Fixed syntax and followed the class diagram methods. | I accepted the sequence diagram because it is clear, covers all the required steps, uses only the methods and classes defined in the class diagram, and does not introduce anything outside its scope.  |
| 25/11/2026 | Yasmin Mohamed  | Design: Sequence Diagram, Refund a Failed Payment (steps) | ChatGPT | [D-6](#d-6) | - Explained the transition from SENT_TO_BILLER to FAILED.- Described hold release and the final REFUNDED state. | I accepted all steps gevin by AI because all steps were reasonable and it did not use non-exist metods or classes in the class diagram |
| 25/11/2026 | Yasmin Mohamed  | Design: Sequence Diagram, Refund a Failed Payment (Mermaid code) | ChatGPT | [D-7](#d-7) | Illustrated successful and failed refund scenarios.-Followed the class diagram without inventing methods. | I accepted the sequence diagram because it is clear, covers all the required steps, uses only the methods and classes defined in the class diagram, and does not introduce anything outside its scope. |
| --- | --- | --- | --- | --- | --- | --- |
| 2026-11 (day unverified) | Maryam Ahmed | Planning: Maryam Ahmed responsibilities | ChatGPT (exact historical model not verified) | Explain Maryam Ahmed responsibilities and guide me through one task at a time. **Improved prompt (reconstructed):** Based strictly on the assignment and team plan, identify only required Maryam Ahmed deliverables and present them sequentially. | The plan initially included additional practices beyond the required scope. **Correction:** The plan was narrowed to repository management, skeleton, tests, Docker, Compose, CI, clean-clone and tag verification, and stories. | Fixed: The initial plan exceeded Phase 1 scope. I narrowed it to the required deliverables and checked it against the assignment and team plan. |
| 2026-11 (day unverified) | Maryam Ahmed | DevOps: application skeleton | ChatGPT (exact historical model not verified) | Guide me through creating the solution and minimal API. | Instructions created PayLink.sln, global.json and API endpoints GET / and GET /health. | Accepted: The solution built locally and both API endpoints worked. Issue #16. |
| 2026-11 (day unverified) | Maryam Ahmed | DevOps: NuGet troubleshooting | ChatGPT (exact historical model not verified) | Fix the missing NuGet fallback folder error. | Create a repository-level NuGet.Config clearing inherited fallback folders and using nuget.org. | Accepted: Clearing the inherited fallback folder configuration resolved the restore/build failure. Issue #16. |
| 2026-11 (day unverified) | Maryam Ahmed | QA: automated testing | ChatGPT (exact historical model not verified) | Create and execute a simple automated test. | An xUnit test checks 350 EGP + 2.50 EGP = 352.50 EGP. | Accepted: One test passed with zero failures. This demonstrates the test infrastructure, not production payment logic. Issue #18. |
| 2026-11 (day unverified) | Maryam Ahmed | DevOps: Docker/WSL troubleshooting | ChatGPT (exact historical model not verified) | Explain the WSL error and help identify its cause. | Guidance included shutting down WSL and checking disk space; C: had approximately 0.30 GB free. | Accepted: Docker became operational and hello-world ran. The effect of each troubleshooting action was not isolated. |
| 2026-11-24 | Maryam Ahmed | DevOps: Dockerfile | ChatGPT (exact historical model not verified) | Generate a Dockerfile and explain building and running it. | A multi-stage build uses the SDK image to publish and ASP.NET runtime to execute; .dockerignore excludes unnecessary files. | Accepted: The image built successfully and the API container started. Issue #17. |
| 2026-11-24 | Maryam Ahmed | DevOps: Docker Compose | ChatGPT (exact historical model not verified) | Create a Compose configuration for PayLink and PostgreSQL. | Two services (api and db), connection string, environment variables and PostgreSQL health check. | Accepted: Both containers started, the API returned healthy and PostgreSQL SELECT 1 returned one row. Database access from the API itself was not tested. Issue #17. |
| 2026-11-24 | Maryam Ahmed | CI: GitHub Actions | ChatGPT (exact historical model not verified) | Configure automated restore, lint, build and test. **Improved prompt (reconstructed):** Provide YAML separately from terminal commands. Use Notepad instead of a multiline PowerShell command and verify the file before committing. | The workflow structure was provided with a multiline PowerShell here-string for creating the file. **Correction:** The workflow was created in Notepad, verified locally, then pushed; checkout, SDK setup, restore, lint, build and test were included. | Fixed: The original here-string instructions failed in my PowerShell session. I created ci.yml in Notepad instead and verified the pipeline. All checks passed in [run 45456160786](https://github.com/maryamahmedadel365-bit/PayLink/actions/runs/45456160786). Issue #18. |
| 2026-11-24 | Maryam Ahmed | Documentation: README | ChatGPT (exact historical model not verified) | Write the overview, stack, prerequisites, startup, tests and CI instructions. | README.md was drafted with setup, execution, testing and CI guidance. | Accepted: README commit 4b70d70 was pushed and CI passed. The clean-clone test subsequently confirmed the startup instructions. |
| 2026-11-24 | Maryam Ahmed | QA: pull request review | ChatGPT (exact historical model not verified) | Explain how to create, review and merge a pull request. | Guidance covered creating a PR, requesting review, checking CI and merging. | Accepted with a compliance limitation: PR #26 merged and main CI passed, but the reviews array was empty. Pre-merge approval was not satisfied; future PRs must receive teammate approval. [PR #26](https://github.com/maryamahmedadel365-bit/PayLink/pull/26). |
| 2026-11-24 | Maryam Ahmed | QA: clean-clone verification | ChatGPT (exact historical model not verified) | Explain how to perform a clean-clone test. | Clone into E:\PayLink-CleanTest, start Compose, check API health and query PostgreSQL. | Accepted: Fresh clone built successfully; API returned healthy and PostgreSQL SELECT 1 returned one row. A teammate test was subsequently reported complete. Issue #19. |
| 2026-11-24 | Maryam Ahmed | Requirements: user stories | ChatGPT (exact historical model not verified) | Generate assigned user stories with priorities and acceptance criteria. | Seven stories drafted: FR-16 Service Fee Calculation; FR-17 Agent Payment and Commission; FR-18 Payment Limits; FR-19 Payment Velocity Restrictions; FR-22 Customer Notifications; FR-23 Notification Retries; FR-24 Configurable Fees and Limits. | Accepted as a draft only: All seven stories were saved and inspected. Final check against the brief, approval and integration were not yet verified. Issue #20. |
| 2026-11-24 | Maryam Ahmed | Documentation: Markdown correction | ChatGPT (exact historical model not verified) | Fix formatting and character display in Maryam Ahmed.md. **Improved prompt (reconstructed):** Read the existing file explicitly as UTF-8, remove unwanted Markdown escapes and verify without rewriting requirements. | Copied output contained unwanted backslashes; default PowerShell encoding displayed em dashes incorrectly. **Correction:** Read with -Encoding UTF8, remove backslashes before #, * and -, save as UTF-8. | Fixed: I read the file with UTF-8 and removed unwanted Markdown escapes. The corrected headings, bold text, bullets and em dashes were verified. This was a copy/encoding issue, not necessarily an incorrect AI answer. |
| 2026-11-24 | Maryam Ahmed | Release: final tag verification | ChatGPT (exact historical model not verified) | Explain how to check if phase-1 exists. | Fetch tags and query git ls-remote --tags origin refs/tags/phase-1. | Accepted: The remote tag query returned no output. The tag did not exist when checked; final tag and CI verification remain pending. Issue #19. |

**Documentation note:** Prompts are reconstructed summaries, not verbatim transcripts. Improved prompts describe the corrective discussions retrospectively. Dates are given only to the precision supported by the available record; the exact historical model was not verified. Outcomes reflect reported verification at the time of the log.

## Full prompts

Each prompt below is copied word for word from the team's file.

<a id="b-1"></a>

### B-1: Design: Use Case Diagram

~~~~text
ROLE
You are a senior software architect and UML expert who also knows Mermaid syntax very well.

CONTEXT
I am designing "PayLink", a bill-payment and wallet backend (similar to Fawry). I need ONE UML use-case diagram for it, written in Mermaid. Mermaid has no native use-case diagram type, so use `flowchart LR` and style it like a use-case diagram. The diagram must reproduce EXACTLY the model below. Do not add, remove, rename or merge any actor, use case or relationship.

LAYOUT RULES
1. Direction: `flowchart LR`.
2. Left side: the 5 PRIMARY actors, declared first: Customer, Agent, Admin, Support Employee, Scheduler.
3. Middle: one `subgraph` named "PayLink System" containing all use cases (the system boundary).
4. Right side: the 2 EXTERNAL SYSTEM actors, declared last: "External Biller Systems" (ElectroCo, AquaCo, TopUpNet, NetCo) and "SMS Provider".
5. Inside the system boundary, group use cases in nested subgraphs: "Accounts and Wallet", "Catalog and Admin", "Payment Processing", "Notifications", "Reconciliation". Use cases marked (internal) stay in the group of the use case that includes them.
6. Actors: rectangle nodes with an actor icon in the label (for example "👤 Customer"). Use classDef: primary actors in one colour, external actors in another.
7. Use cases: stadium-shaped nodes `UCxx(["UCxx: name"])`. Mark optional or internal ones in the label, for example "(internal)" or "(optional)".
8. Actor-to-use-case association: solid line `---` with no arrowhead.
9. Include: dashed arrow `-.->|"«include»"|`, drawn FROM the base use case TO the included use case.
10. Extend: dashed arrow `-.->|"«extend»"|`, drawn FROM the extending use case TO the base use case. Add the condition in the label, for example `|"«extend» [biller refuses]"|`.
11. Always wrap node labels and edge labels in double quotes. Use the guillemets « » (not < >) so the syntax does not break.
12. Use short node IDs (A1.., E1.., UC01..). Do not use any feature that needs a Mermaid plugin.

ACTORS
Primary (left): A1 Customer, A2 Agent, A3 Admin, A4 Support Employee, A5 Scheduler.
External (right): E1 External Biller Systems, E2 SMS Provider.

USE CASES
Accounts and Wallet:
- UC01 Register Account
- UC02 Upgrade Customer to Verified
- UC03 View Wallet and Transaction History
- UC04 Top Up Wallet (card or agent cash)
- UC05 Block / Unblock Account
Catalog and Admin:
- UC06 Manage Billers and Services
- UC07 Browse Biller Catalog
- UC08 Manage Fees, Promotions and Limits
- UC09 View Daily Business Totals
Payment Processing:
- UC10 Run Bill Inquiry
- UC11 Pay Bill (customer, or agent on behalf of a customer)
- UC12 Calculate Service Fee (internal)
- UC13 Perform Fraud Checks (internal)
- UC14 Check Idempotency (internal)
- UC15 Enforce Payment Life Cycle (internal)
- UC16 Hold Funds (internal)
- UC17 Submit Payment to Biller (internal)
- UC18 Record Ledger Entry (internal)
- UC19 Write Audit Log (internal)
- UC21 Auto-Block Account (Velocity Rule)
- UC22 Release Hold and Refund Failed Payment
- UC23 Credit Agent Commission
- UC24 Re-query Unknown Payment
- UC25 Process Asynchronous Biller Callback
- UC27 Search Payment and View History
- UC28 Request Refund of Completed Payment
- UC29 Review Refund Request (approve or reject)
- UC34 Submit NetCo Daily Batch (optional)
Notifications:
- UC20 Send Notification
- UC26 Retry Failed Notification
Reconciliation:
- UC30 Run Nightly Reconciliation
- UC31 Flag Reconciliation Differences
- UC32 Fail Unreceived Unknown Payment
- UC33 View Reconciliation Report

ACTOR ASSOCIATIONS (solid lines)
- Customer: UC01, UC03, UC04, UC07, UC10, UC11, UC28
- Agent: UC04, UC07, UC10, UC11
- Admin: UC02, UC06, UC08, UC09
- Support Employee: UC05, UC27, UC29, UC33
- Scheduler: UC24, UC26, UC30, UC34
- External Biller Systems: UC10, UC17, UC24, UC25, UC30, UC34
- SMS Provider: UC20, UC26

<<include>> RELATIONSHIPS (base -> included)
- UC11 -> UC10
- UC11 -> UC14
- UC11 -> UC13
- UC11 -> UC16
- UC11 -> UC17
- UC11 -> UC15
- UC11 -> UC20
- UC10 -> UC12
- UC16 -> UC18
- UC04 -> UC18
- UC22 -> UC18
- UC18 -> UC19
- UC02 -> UC19
- UC05 -> UC19
- UC06 -> UC19
- UC08 -> UC19
- UC30 -> UC31
- UC32 -> UC22
- UC29 -> UC20

<<extend>> RELATIONSHIPS (extending -> base) with conditions
- UC21 -> UC13 [more than 5 payments in 60 s]
- UC22 -> UC11 [biller refuses, payment Failed]
- UC24 -> UC11 [biller timeout over 10 s, payment Unknown]
- UC25 -> UC11 [TopUpNet replied "accepted"]
- UC23 -> UC11 [agent payment Completed and fee above 0]
- UC26 -> UC20 [SMS provider fails]
- UC32 -> UC30 [Unknown payment missing from settlement file]
- UC34 -> UC17 [biller is NetCo]

OUTPUT
 ONLY one Mermaid code block in a file named useCaseDiagram.md
~~~~

<a id="b-2"></a>

### B-2: Design: Class Diagram

~~~~text
ROLE
You are a senior software architect and a PlantUML expert.

TASK
Convert the class specification below into ONE valid, compilable PlantUML class diagram.

CONTEXT
The system is "PayLink", a bill-payment and wallet backend. The diagram is the
domain class diagram for a university project (Phase 1 design pack).

CONSTRAINTS
1. Output a single @startuml ... @enduml block with no commentary inside it.
2. Group classes in PlantUML `package` blocks, one per module:
   Accounts and Wallet, Biller Catalog, Payment Processing, Biller Integration,
   Fees and Commissions, Notifications, Fraud Checks, Reconciliation, Cross-cutting.
3. Use the correct UML notation:
   <|-- inheritance, <|.. realization, *-- composition, o-- aggregation,
   --> association, ..> dependency. Add multiplicities and short labels.
4. Show attributes as "name: Type" and methods as "name(): Type".
   Use + for public and - for private.
   Mark interfaces with `interface`, abstract classes with `abstract class`, enums with `enum`.
5. Add `skinparam classAttributeIconSize 0` and `hide empty members`.
6. Add short <<pattern>> notes for State, Strategy, Adapter/Factory, Chain of Responsibility,
   Observer and Command.
7. Do not invent classes or relationships that are not in the spec.
   Keep names exactly as written.
8. Money is an exact decimal value object (never float).
9. After the code block, list in at most 5 bullets any ambiguity you resolved.

SPECIFICATION
ENUMS: VerificationLevel{BASIC,VERIFIED}; AccountStatus{ACTIVE,BLOCKED}; StaffRole{ADMIN,SUPPORT};
LedgerEntryType{TOPUP,HOLD,RELEASE,CAPTURE,FEE_INCOME,COMMISSION,REFUND}; BalanceBucket{AVAILABLE,HELD};
HoldStatus{ACTIVE,CAPTURED,RELEASED}; TopUpSource{CARD,AGENT_CASH};
BillerCategory{ELECTRICITY,WATER,MOBILE,INTERNET}; BillerProtocol{REST_JSON,SOAP_XML,ASYNC_REST,BATCH_CSV};
PaymentStatus{INITIATED,FUNDS_HELD,SENT_TO_BILLER,COMPLETED,FAILED,UNKNOWN,REJECTED,REFUNDED};
BillerResultStatus{CONFIRMED,REFUSED,ACCEPTED,TIMEOUT}; NotificationChannelType{SMS,EMAIL,PUSH};
NotificationStatus{PENDING,SENT,UNDELIVERED}; RefundStatus{REQUESTED,APPROVED,REJECTED,DONE};
DifferenceType{MISSING_IN_PAYLINK,MISSING_IN_BILLER,STATUS_MISMATCH,AMOUNT_MISMATCH}; ReviewStatus{OPEN,REVIEWED}

ACCOUNTS AND WALLET
- abstract Account(id,name,phone,email,createdAt); Customer extends Account(verificationLevel,status,blockedUntil;
  upgradeToVerified(),block(until),unblock(),isBlocked(now)); Agent extends Account(agentCode,terminalId);
  StaffUser extends Account(role)
- Wallet(id,currency; getAvailableBalance(),getHeldBalance()); LedgerEntry(id,type,bucket,amount,reason,createdAt);
  Hold(id,amount,status,createdAt); TopUp(id,amount,source,createdAt); Money(amount:BigDecimal,currency;
  add,subtract,multiply,compareTo)
- WalletService(createWallet,topUp,hold,release,capture,credit,getHistory); AccountService(register,upgrade,block,unblock)
- Relations: Account 1--0..1 Wallet; Wallet *-- 0..* LedgerEntry; Wallet 1--0..* Hold; Wallet 1--0..* TopUp

BILLER CATALOG
- Biller(id,code,name,category,protocol,active; enable,disable); BillerService(id,name,minAmount,maxAmount,active;
  isAmountAllowed); InputField(name,label,dataType,required,regex; validate); CatalogService(addBiller,editBiller,
  disableBiller,listBillers,getRequiredFields)
- Relations: Biller *-- 1..* BillerService; BillerService *-- 0..* InputField

PAYMENT PROCESSING
- Payment(id,reference,idempotencyKey,billerAccountRef,amount,fee,total,status,failureReason,createdAt,updatedAt;
  changeState, plus event methods that delegate to the state) - State pattern CONTEXT
- interface PaymentState(onFraudPassed,onFraudFailed,onRequestSent,onBillerConfirmed,onBillerRefused,onTimeout,
  onLateConfirmation,onLateRefusal,onHoldReleased,getStatus)
- Concrete states implementing PaymentState: InitiatedState, FundsHeldState, SentToBillerState, UnknownState,
  CompletedState, FailedState, RejectedState, RefundedState
- PaymentTransition(id,fromStatus,toStatus,event,at); IdempotencyRecord(key,requestHash,responseSnapshot,createdAt);
  Refund(id,amount,reason,status,requestedAt,approvedBy); PaymentRequest DTO; BillInquiryResult DTO(billAmount,fee,total,billerRef)
- PaymentOrchestrator(inquire,pay,handleBillerResult,handleCallback); IdempotencyService(find,save);
  RefundService(requestRefund,approve,refundFailedPayment)
- Relations: Payment-->Customer; Payment-->0..1 Agent; Payment-->BillerService; Payment o-- PaymentState;
  Payment *-- 0..* PaymentTransition; Payment 1--0..1 Hold; Payment 1--0..* LedgerEntry;
  IdempotencyRecord-->Payment; Refund-->Payment; Commission-->Payment and Agent
- PaymentOrchestrator ..> FraudCheckService, FeeCalculator, WalletService, BillerAdapterFactory,
  PaymentEventPublisher, IdempotencyService, CommissionCalculator

BILLER INTEGRATION
- interface BillerAdapter(inquire(req):BillInfo, pay(req):BillerResult, queryStatus(ref):BillerResult)
- Implementations: ElectroCoAdapter, ElectroCoV2Adapter(signingKey), AquaCoAdapter, TopUpNetAdapter(callbackUrl),
  NetCoBatchAdapter (optional)
- BillerAdapterFactory(getAdapter(billerCode)) ..> BillerAdapter (creates); BillerResult DTO(status,billerReference,errorCode,message)
- CallbackHandler(handleTopUpNetCallback) ..> PaymentOrchestrator, CallbackLog; CallbackLog(id,billerReference,payload,receivedAt,duplicate)
- Command pattern: interface RetryCommand(execute,getDelay); QueryUnknownPaymentCommand(paymentId,attempt) implements it;
  RetryScheduler(schedule,runDue) 1--0..* RetryCommand

FEES AND COMMISSIONS
- interface FeeStrategy(calculate(amount):Money); FixedFeeStrategy(fee); PercentageFeeStrategy(rate,minimum);
  TieredFeeStrategy(threshold,lowFee,highFee)
- FeeRule(id,strategyType,params) 1--1 BillerService; Promotion(id,startDate,endDate; isActive25/11/2026) --> Biller;
  FeeCalculator(calculate(service,amount,date):Money) --> FeeStrategy, Promotion
- Commission(id,amount,createdAt); CommissionCalculator(ratePercent=40; calculate(fee),credit(agent,payment))

NOTIFICATIONS
- interface PaymentObserver(onPaymentEvent(event)); PaymentEvent DTO(paymentId,type,occurredAt);
  PaymentEventPublisher(subscribe,unsubscribe,publish) o-- 0..* PaymentObserver
- NotificationService implements PaymentObserver (maxRetries=3; notify,retry)
- interface NotificationChannel(send(notification):boolean); SmsChannel, EmailChannel, PushChannel implement it
- Notification(id,channel,recipient,body,status,attempts,lastAttemptAt; markSent,markFailedAttempt,markUndelivered)
  --> Account; MessageTemplate(code,channel,body; render(params)); NotificationService ..> NotificationChannel, MessageTemplate

FRAUD CHECKS
- interface FraudRule(setNext(rule),check(ctx):FraudResult); abstract AbstractFraudRule implements FraudRule (next: FraudRule)
- Subclasses: AmountLimitRule(min,max), DailyLimitRule(basicLimit,verifiedLimit),
  VelocityRule(maxPayments=5,windowSec=60,blockMinutes=10), BlockedAccountRule
- FraudContext(customer,amount,now); FraudResult(passed,reason); FraudCheckService(runChain(ctx)) --> FraudRule (chain head)

RECONCILIATION
- SettlementFile(id,fileName,settlementDate,importedAt) *-- 0..* SettlementRecord(billerReference,paymentReference,amount,status)
- ReconciliationReport(id,runDate,totalChecked,totalDifferences) *-- 0..* ReconciliationDifference(id,type,paylinkStatus,billerStatus,review)
- ReconciliationDifference --> 0..1 Payment; ReconciliationService(importFile,reconcile,generateReport) ..> SettlementFile, ReconciliationReport

CROSS-CUTTING
- AuditLog(id,actorId,action,entityType,entityId,reason,details,at); AuditService(record(actor,action,entity,reason)) --> AuditLog;
  ConfigService(getLimit,getFeeRule,update)
~~~~

<a id="b-3"></a>

### B-3: Design: State Diagram (payment life cycle)

~~~~text
Role: Act as a Senior Software Architect designing the PayLink bill-payment and digital wallet backend.



Context: We are implementing the Payment Processing module using the State design pattern. Every payment must exist in exactly one state and follow strict financial integrity rules so money is never lost or double-charged.



Task: Generate a UML State Diagram representing the complete payment life cycle.

input:  Initial State: Initiated (triggered when a customer submits a payment).

1. Initiated to FundsHeld (Event: Fraud checks pass and wallet has enough available funds)
2. Initiated to Rejected (Event: Fraud check fails or available funds are insufficient)
3. FundsHeld to SentToBiller (Event: Payment request sent to biller)
4. SentToBiller to Completed (Event: Biller confirms payment)
5. SentToBiller to Failed (Event: Biller refuses payment)
6. SentToBiller to Unknown (Event: No answer within the 10-second biller timeout)
7. Unknown to Completed (Event: Biller later confirms via callback, retry, or nightly settlement file)
8. Unknown to Failed (Event: Biller later refuses, or nightly reconciliation finds no payment)
9. Failed to Refunded (Event: Held funds released back to the wallet's available balance)

 Constraints:

- No other transitions are permitted .
- Unknown never transitions directly to Refunded: Money is only returned once the system confirms the biller did not receive it (by transitioning to Failed first).

output : PlantUML code for the state diagram
~~~~

<a id="d-1"></a>

### D-1: Design: ERD, candidate tables and attributes

~~~~text
Context: payLink Ptroject (ERD)

Task: List the candidate tables and their attributes.

Input:

- problem mentioned in functional requirments:
  ```
  2.5 Payment life cycle
  Every payment is in exactly one state. Your design must allow only the transitions below
  (this is the basis of your state diagram and State pattern).
  From | Event | To
  Initiated | Fraud checks pass and wallet has enough funds | FundsHeld
  Initiated | Fraud check fails or funds are insufficient | Rejected
  FundsHeld | Request sent to biller | SentToBiller
  SentToBiller | Biller confirms | Completed
  SentToBiller | Biller refuses | Failed
  SentToBiller | No answer within the timeout | Unknown
  Unknown | Biller later confirms (callback, retry or settlement
  file) | Completed
  Unknown |Biller later refuses, or reconciliation finds no
  payment | Failed
  Failed | Hold released to the wallet | Refunded

  Completed, Rejected and Refunded are final. A payment in Unknown is never refunded
  automatically: money is only returned once the system is sure the biller did not receive it.

  2.6 Business rules
  These numbers are fixed so that every team solves the same problem. Put them in
  configuration, not in code.
  Rule | Value
  Daily payment limit | 5,000 EGP for basic accounts, 30,000 EGP for
  verified accounts
  Minimum and maximum single
  payment | 5 EGP and 10,000 EGP
  Fee for electricity and water | Fixed 2.50 EGP
  Fee for mobile top-up | 1.5% of the amount, minimum 1 EGP
  Fee for internet | Tiered: 2 EGP up to 200 EGP, 4 EGP above
  Promotion | During a promotion period the fee is 0 for one
  chosen biller (configurable start and end dates)
  Agent commission | 40% of the service fee, credited to the agent's
  wallet when the payment completes
  Velocity rule | More than 5 payments in 60 seconds from one
  account is blocked for 10 minutes
  Biller timeout | 10 seconds for live billers; after that the payment
  becomes Unknown
  Retries | A payment in Unknown is re-queried up to 3 times
  (after 1, 5 and 15 minutes) before it waits for
  reconciliation
  Notification retry | An SMS or email that fails is retried 3 times, then
  marked undelivered
  Rounding | All money uses exact decimal types, never floating
  point
  ```
- functional requirements:
```sql
ID Requirement Priority
FR-2A customer can be upgraded to verified, which
raises limits | Should
FR-3A customer can view wallet balance (available and
held) and transaction history | Must
FR-4A customer can top up the wallet (simulated card
or agent cash) | Must
FR-5Every balance change creates a ledger entry;
balances are computed from the ledger | Must
FR-6An admin can add, edit and disable billers and
services | Must
FR-7A customer can see the list of billers and the input
fields each requires | Must
FR-8A customer can run a bill inquiry and see the
amount, fee and total before paying | Must
FR-9A customer can pay a bill from the wallet | Must
FR-10A repeated request with the same idempotency
key returns the original result | Must
FR-11A payment follows the life cycle in section 2.5 and
no other transitions | Must
FR-12Funds are held before the biller is called and
released if the payment fails | Must
FR-13A payment that times out becomes Unknown and
is re-queried by the retry rules | Must
FR-14The system accepts asynchronous callbacks from
TopUpNet and ignores duplicates | Must
FR-15The system supports at least 3 billers with
different formats (ElectroCo, AquaCo, TopUpNet);
NetCo batch is optional | Must
FR-16Fees follow the rules in section 2.6, including the
promotion period | Must
FR-17An agent can pay on behalf of a customer and
earns commission | Should
FR-18Payments above the single-payment limit or the
daily limit are rejected with a clear reason | Must
FR-19More than 5 payments in 60 seconds blocks the
account for 10 minutes | Should
FR-20A support employee can search a payment by
reference and see its full history | Must
FR-21A support employee can block and unblock an
account | Should
FR-22A customer receives an SMS and a push message
on completion and on failure | Must
FR-23Failed notifications are retried 3 times then marked
undelivered | Should
FR-24An admin can edit fee and limit values without
redeploying | Should
FR-25Every money movement and admin action is
written to an audit log | Must
FR-26The system produces a daily reconciliation report
from a settlement file | Should
FR-27A customer can request a refund of a completed
payment; support approves it | Could
FR-28An admin can view daily totals: payments, fees
earned, commissions paid, failures per biller | Could
```

- class Diagram Plant code:
```@startuml PayLink_Domain_Class_Diagram
skinparam classAttributeIconSize 0
skinparam packageStyle rectangle
hide empty members

enum VerificationLevel {
  BASIC
  VERIFIED
}
enum AccountStatus {
  ACTIVE
  BLOCKED
}
enum StaffRole {
  ADMIN
  SUPPORT
}
enum LedgerEntryType {
  TOPUP
  HOLD
  RELEASE
  CAPTURE
  FEE_INCOME
  COMMISSION
  REFUND
}
enum BalanceBucket {
  AVAILABLE
  HELD
}
enum HoldStatus {
  ACTIVE
  CAPTURED
  RELEASED
}
enum TopUpSource {
  CARD
  AGENT_CASH
}
enum BillerCategory {
  ELECTRICITY
  WATER
  MOBILE
  INTERNET
}
enum BillerProtocol {
  REST_JSON
  SOAP_XML
  ASYNC_REST
  BATCH_CSV
}
enum PaymentStatus {
  INITIATED
  FUNDS_HELD
  SENT_TO_BILLER
  COMPLETED
  FAILED
  UNKNOWN
  REJECTED
  REFUNDED
}
enum BillerResultStatus {
  CONFIRMED
  REFUSED
  ACCEPTED
  TIMEOUT
}
enum NotificationChannelType {
  SMS
  EMAIL
  PUSH
}
enum NotificationStatus {
  PENDING
  SENT
  UNDELIVERED
}
enum RefundStatus {
  REQUESTED
  APPROVED
  REJECTED
  DONE
}
enum DifferenceType {
  MISSING_IN_PAYLINK
  MISSING_IN_BILLER
  STATUS_MISMATCH
  AMOUNT_MISMATCH
}
enum ReviewStatus {
  OPEN
  REVIEWED
}

package "Accounts and Wallet" as AccountsAndWallet {
  abstract class Account {
    - id: UUID
    - name: String
    - phone: String
    - email: String
    - createdAt: DateTime
  }
  class Customer {
    - verificationLevel: VerificationLevel
    - status: AccountStatus
    - blockedUntil: DateTime
    + upgradeToVerified(): void
    + block(until: DateTime): void
    + unblock(): void
    + isBlocked(now: DateTime): boolean
  }
  class Agent {
    - agentCode: String
    - terminalId: String
  }
  class StaffUser {
    - role: StaffRole
  }
  class Wallet {
    - id: UUID
    - currency: String
    + getAvailableBalance(): Money
    + getHeldBalance(): Money
  }
  class LedgerEntry {
    - id: UUID
    - type: LedgerEntryType
    - bucket: BalanceBucket
    - amount: Money
    - reason: String
    - createdAt: DateTime
  }
  class Hold {
    - id: UUID
    - amount: Money
    - status: HoldStatus
    - createdAt: DateTime
  }
  class TopUp {
    - id: UUID
    - amount: Money
    - source: TopUpSource
    - createdAt: DateTime
  }
  class Money <<value object>> {
    - amount: BigDecimal
    - currency: String
    + add(m: Money): Money
    + subtract(m: Money): Money
    + multiply(f: BigDecimal): Money
    + compareTo(m: Money): int
  }
  class WalletService <<service>> {
    + createWallet(owner: Account): Wallet
    + topUp(w: Wallet, amt: Money, src: TopUpSource): TopUp
    + hold(w: Wallet, amt: Money, p: Payment): Hold
    + release(h: Hold): void
    + capture(h: Hold): void
    + credit(w: Wallet, amt: Money, reason: String): LedgerEntry
    + getHistory(w: Wallet): LedgerEntry[]
  }
  class AccountService <<service>> {
    + register(name: String, phone: String): Customer
    + upgrade(c: Customer): void
    + block(c: Customer): void
    + unblock(c: Customer): void
  }
}

Account <|-- Customer
Account <|-- Agent
Account <|-- StaffUser
Account "1" --> "0..1" Wallet : owns
Wallet "1" *-- "0..*" LedgerEntry : records
Wallet "1" --> "0..*" Hold : tracks
Wallet "1" --> "0..*" TopUp : logs
WalletService ..> Wallet : manages
AccountService ..> Customer : manages

package "Biller Catalog" as BillerCatalog {
  class Biller {
    - id: UUID
    - code: String
    - name: String
    - category: BillerCategory
    - protocol: BillerProtocol
    - active: boolean
    + enable(): void
    + disable(): void
  }
  class BillerService {
    - id: UUID
    - name: String
    - minAmount: Money
    - maxAmount: Money
    - active: boolean
    + isAmountAllowed(m: Money): boolean
  }
  class InputField {
    - name: String
    - label: String
    - dataType: String
    - required: boolean
    - regex: String
    + validate(value: String): boolean
  }
  class CatalogService <<service>> {
    + addBiller(b: Biller): void
    + editBiller(b: Biller): void
    + disableBiller(id: UUID): void
    + listBillers(): Biller[]
    + getRequiredFields(serviceId: UUID): InputField[]
  }
}

Biller "1" *-- "1..*" BillerService : offers
BillerService "1" *-- "0..*" InputField : requires
CatalogService ..> Biller : manages

package "Payment Processing" as PaymentProcessing {
  class Payment {
    - id: UUID
    - reference: String
    - idempotencyKey: String
    - billerAccountRef: String
    - amount: Money
    - fee: Money
    - total: Money
    - status: PaymentStatus
    - failureReason: String
    - createdAt: DateTime
    - updatedAt: DateTime
    + changeState(s: PaymentState): void
    + fraudPassed(): void
    + fraudFailed(): void
    + requestSent(): void
    + billerConfirmed(): void
    + billerRefused(): void
    + timeout(): void
    + holdReleased(): void
  }
  interface PaymentState {
    + onFraudPassed(p: Payment): void
    + onFraudFailed(p: Payment): void
    + onRequestSent(p: Payment): void
    + onBillerConfirmed(p: Payment): void
    + onBillerRefused(p: Payment): void
    + onTimeout(p: Payment): void
    + onLateConfirmation(p: Payment): void
    + onLateRefusal(p: Payment): void
    + onHoldReleased(p: Payment): void
    + getStatus(): PaymentStatus
  }
  class InitiatedState
  class FundsHeldState
  class SentToBillerState
  class UnknownState
  class CompletedState
  class FailedState
  class RejectedState
  class RefundedState
  class PaymentTransition {
    - id: UUID
    - fromStatus: PaymentStatus
    - toStatus: PaymentStatus
    - event: String
    - at: DateTime
  }
  class IdempotencyRecord {
    - key: String
    - requestHash: String
    - responseSnapshot: String
    - createdAt: DateTime
  }
  class Refund {
    - id: UUID
    - amount: Money
    - reason: String
    - status: RefundStatus
    - requestedAt: DateTime
    - approvedBy: UUID
  }
  class PaymentRequest <<DTO>> {
    - customerId: UUID
    - agentId: UUID
    - serviceId: UUID
    - billerAccountRef: String
    - amount: Money
    - idempotencyKey: String
  }
  class BillInquiryResult <<DTO>> {
    - billAmount: Money
    - fee: Money
    - total: Money
    - billerRef: String
  }
  class PaymentOrchestrator <<service>> {
    + inquire(serviceId: UUID, ref: String): BillInquiryResult
    + pay(req: PaymentRequest): Payment
    + handleBillerResult(p: Payment, r: BillerResult): void
    + handleCallback(ref: String, r: BillerResult): void
  }
  class IdempotencyService <<service>> {
    + find(key: String): IdempotencyRecord
    + save(r: IdempotencyRecord): void
  }
  class RefundService <<service>> {
    + requestRefund(p: Payment, reason: String): Refund
    + approve(r: Refund, staff: StaffUser): void
    + refundFailedPayment(p: Payment): void
  }
}

note top of PaymentState
  <<pattern>> State
  Payment delegates lifecycle events
  to its active PaymentState.
end note

PaymentState <|.. InitiatedState
PaymentState <|.. FundsHeldState
PaymentState <|.. SentToBillerState
PaymentState <|.. UnknownState
PaymentState <|.. CompletedState
PaymentState <|.. FailedState
PaymentState <|.. RejectedState
PaymentState <|.. RefundedState
Payment "1" o-- "1" PaymentState : current state
Payment "1" *-- "0..*" PaymentTransition : logs
Payment "0..*" --> "1" Customer : paid by
Payment "0..*" --> "0..1" Agent : via
Payment "0..*" --> "1" BillerService : for
Payment "1" --> "0..1" Hold : reserves
Payment "1" --> "0..*" LedgerEntry : posts
IdempotencyRecord "0..1" --> "1" Payment : tracks
Refund "0..*" --> "1" Payment : refunds
RefundService ..> Refund : processes
IdempotencyService ..> IdempotencyRecord : manages
PaymentOrchestrator ..> PaymentRequest : accepts
PaymentOrchestrator ..> BillInquiryResult : returns
PaymentOrchestrator ..> IdempotencyService : uses
PaymentOrchestrator ..> AccountsAndWallet.WalletService : uses

package "Biller Integration" as BillerIntegration {
  interface BillerAdapter {
    + inquire(req: InquiryRequest): BillInfo
    + pay(req: BillerPaymentRequest): BillerResult
    + queryStatus(ref: String): BillerResult
  }
  class ElectroCoAdapter {
    - baseUrl: String
    - timeoutSec: int
  }
  class ElectroCoV2Adapter {
    - baseUrl: String
    - signingKey: String
    - timeoutSec: int
  }
  class AquaCoAdapter {
    - endpoint: String
  }
  class TopUpNetAdapter {
    - baseUrl: String
    - callbackUrl: String
  }
  class NetCoBatchAdapter <<optional>> {
    - uploadDir: String
    - resultDir: String
  }
  class BillerAdapterFactory <<Factory>> {
    + getAdapter(billerCode: String): BillerAdapter
  }
  class BillerResult <<DTO>> {
    - status: BillerResultStatus
    - billerReference: String
    - errorCode: String
    - message: String
  }
  class CallbackHandler <<service>> {
    + handleTopUpNetCallback(payload: String): void
  }
  class CallbackLog {
    - id: UUID
    - billerReference: String
    - payload: String
    - receivedAt: DateTime
    - duplicate: boolean
  }
  interface RetryCommand {
    + execute(): void
    + getDelay(): Duration
  }
  class QueryUnknownPaymentCommand {
    - paymentId: UUID
    - attempt: int
    + execute(): void
    + getDelay(): Duration
  }
  class RetryScheduler <<service>> {
    + schedule(cmd: RetryCommand): void
    + runDue(): void
  }
}

note top of BillerAdapterFactory
  <<pattern>> Adapter / Factory
  Factory resolves billerCode to a
  unified BillerAdapter implementation.
end note

note top of RetryCommand
  <<pattern>> Command
  Encapsulates deferred status queries
  scheduled by RetryScheduler.
end note

BillerAdapter <|.. ElectroCoAdapter
BillerAdapter <|.. ElectroCoV2Adapter
BillerAdapter <|.. AquaCoAdapter
BillerAdapter <|.. TopUpNetAdapter
BillerAdapter <|.. NetCoBatchAdapter
BillerAdapterFactory ..> BillerAdapter : creates
BillerAdapter ..> BillerResult : produces
CallbackHandler ..> PaymentOrchestrator : notifies
CallbackHandler ..> CallbackLog : records
RetryCommand <|.. QueryUnknownPaymentCommand
RetryScheduler "1" --> "0..*" RetryCommand : schedules
PaymentOrchestrator ..> BillerAdapterFactory : uses

package "Fees and Commissions" as FeesAndCommissions {
  interface FeeStrategy {
    + calculate(amount: Money): Money
  }
  class FixedFeeStrategy {
    - fee: Money
  }
  class PercentageFeeStrategy {
    - rate: BigDecimal
    - minimum: Money
  }
  class TieredFeeStrategy {
    - threshold: Money
    - lowFee: Money
    - highFee: Money
  }
  class FeeRule <<config>> {
    - id: UUID
    - strategyType: String
    - params: JSON
  }
  class Promotion <<config>> {
    - id: UUID
    - startDate: Date
    - endDate: Date
    + isActive(d: Date): boolean
  }
  class FeeCalculator <<service>> {
    + calculate(s: BillerService, amt: Money, d: Date): Money
  }
  class Commission {
    - id: UUID
    - amount: Money
    - createdAt: DateTime
  }
  class CommissionCalculator <<service>> {
    - ratePercent: BigDecimal = 40
    + calculate(fee: Money): Money
    + credit(a: Agent, p: Payment): Commission
  }
}

note top of FeeStrategy
  <<pattern>> Strategy
  Interchangeable fee algorithms selected
  at runtime by FeeCalculator.
end note

FeeStrategy <|.. FixedFeeStrategy
FeeStrategy <|.. PercentageFeeStrategy
FeeStrategy <|.. TieredFeeStrategy
FeeCalculator --> "1" FeeStrategy : applies
FeeCalculator --> "0..*" Promotion : checks
FeeRule "1" --> "1" BillerService : configures
Promotion "0..*" --> "1" Biller : discounts
Commission "0..1" --> "1" PaymentProcessing.Payment : earned on
Commission "0..*" --> "1" Agent : credited to
CommissionCalculator ..> Commission : creates
PaymentOrchestrator ..> FeeCalculator : uses
PaymentOrchestrator ..> CommissionCalculator : uses

package "Notifications" as Notifications {
  interface PaymentObserver {
    + onPaymentEvent(e: PaymentEvent): void
  }
  class PaymentEvent <<DTO>> {
    - paymentId: UUID
    - type: String
    - occurredAt: DateTime
  }
  class PaymentEventPublisher <<Subject>> {
    + subscribe(o: PaymentObserver): void
    + unsubscribe(o: PaymentObserver): void
    + publish(e: PaymentEvent): void
  }
  class NotificationService <<service>> {
    - maxRetries: int = 3
    + onPaymentEvent(e: PaymentEvent): void
    + notify(a: Account, templateCode: String): void
    + retry(n: Notification): void
  }
  interface NotificationChannel {
    + send(n: Notification): boolean
  }
  class SmsChannel
  class EmailChannel
  class PushChannel
  class Notification {
    - id: UUID
    - channel: NotificationChannelType
    - recipient: String
    - body: String
    - status: NotificationStatus
    - attempts: int
    - lastAttemptAt: DateTime
    + markSent(): void
    + markFailedAttempt(): void
    + markUndelivered(): void
  }
  class MessageTemplate {
    - code: String
    - channel: NotificationChannelType
    - body: String
    + render(params: Map): String
  }
}

note top of PaymentEventPublisher
  <<pattern>> Observer
  Decouples payment lifecycle events
  from notification delivery.
end note

PaymentObserver <|.. NotificationService
PaymentEventPublisher "1" o-- "0..*" PaymentObserver : notifies
PaymentEventPublisher ..> PaymentEvent : publishes
NotificationChannel <|.. SmsChannel
NotificationChannel <|.. EmailChannel
NotificationChannel <|.. PushChannel
NotificationService ..> NotificationChannel : dispatches via
NotificationService ..> MessageTemplate : renders
NotificationService ..> Notification : manages
Notification "0..*" --> "1" Account : sent to
PaymentOrchestrator ..> PaymentEventPublisher : uses

package "Fraud Checks" as FraudChecks {
  interface FraudRule {
    + setNext(r: FraudRule): FraudRule
    + check(ctx: FraudContext): FraudResult
  }
  abstract class AbstractFraudRule {
    # next: FraudRule
    + setNext(r: FraudRule): FraudRule
    + check(ctx: FraudContext): FraudResult
    # evaluate(ctx: FraudContext): FraudResult
  }
  class AmountLimitRule {
    - min: Money
    - max: Money
  }
  class DailyLimitRule {
    - basicLimit: Money
    - verifiedLimit: Money
  }
  class VelocityRule {
    - maxPayments: int = 5
    - windowSec: int = 60
    - blockMinutes: int = 10
  }
  class BlockedAccountRule
  class FraudContext <<DTO>> {
    - customer: Customer
    - amount: Money
    - now: DateTime
  }
  class FraudResult <<DTO>> {
    - passed: boolean
    - reason: String
  }
  class FraudCheckService <<service>> {
    + runChain(ctx: FraudContext): FraudResult
  }
}

note top of FraudRule
  <<pattern>> Chain of Responsibility
  Passes FraudContext sequentially through
  linked validation rules.
end note

FraudRule <|.. AbstractFraudRule
AbstractFraudRule <|-- AmountLimitRule
AbstractFraudRule <|-- DailyLimitRule
AbstractFraudRule <|-- VelocityRule
AbstractFraudRule <|-- BlockedAccountRule
AbstractFraudRule "1" --> "0..1" FraudRule : next
FraudCheckService "1" --> "1" FraudRule : chain head
FraudCheckService ..> FraudContext : evaluates
FraudCheckService ..> FraudResult : returns
PaymentOrchestrator ..> FraudCheckService : uses

package "Reconciliation" as Reconciliation {
  class SettlementFile {
    - id: UUID
    - fileName: String
    - settlementDate: Date
    - importedAt: DateTime
  }
  class SettlementRecord {
    - billerReference: String
    - paymentReference: String
    - amount: Money
    - status: String
  }
  class ReconciliationReport {
    - id: UUID
    - runDate: Date
    - totalChecked: int
    - totalDifferences: int
  }
  class ReconciliationDifference {
    - id: UUID
    - type: DifferenceType
    - paylinkStatus: String
    - billerStatus: String
    - review: ReviewStatus
  }
  class ReconciliationService <<service>> {
    + importFile(f: File): SettlementFile
    + reconcile(f: SettlementFile): ReconciliationReport
    + generateReport(date: Date): ReconciliationReport
  }
}

SettlementFile "1" *-- "0..*" SettlementRecord : contains
ReconciliationReport "1" *-- "0..*" ReconciliationDifference : reports
ReconciliationDifference "0..*" --> "0..1" PaymentProcessing.Payment : references
ReconciliationService ..> SettlementFile : imports
ReconciliationService ..> ReconciliationReport : generates

package "Cross-cutting" as CrossCutting {
  class AuditLog {
    - id: UUID
    - actorId: UUID
    - action: String
    - entityType: String
    - entityId: String
    - reason: String
    - details: String
    - at: DateTime
  }
  class AuditService <<service>> {
    + record(actor: UUID, action: String, entity: String, reason: String): void
  }
  class ConfigService <<service>> {
    + getLimit(key: String): Money
    + getFeeRule(serviceId: UUID): FeeRule
    + update(key: String, value: String): void
  }
}

AuditService "1" --> "0..*" AuditLog : writes
@enduml
```

Constraints: mark each table Explicit (the word is in the requirements), Inferred (not

named, but the design needs it) or Rejected (no evidence). Write the requirement number or class name in the class diagram as evidence.

Output: List of tables in ERD

Example of the output format for each table in ERD: table Name | attributes | Evidence | Explicit/Inferred/Rejected | Why
~~~~

<a id="d-2"></a>

### D-2: Design: ERD, cardinalities and relationships

~~~~text
Context: payLink Ptroject (ERD) the tables and attributes are approved


Task: List the cardenalities and relationship of the tables and their attributes and rename the account table with user.


input:

- approved tables and attributes:
```
User	  user_id (PK), name, phone, email, created_at
Customer	customer_id (PK, FK), verification_level, status, blocked_until
Agent	agent_id (PK, FK), agent_code, terminal_id
Staff	staff_id (PK, FK), role
Wallet	wallet_id (PK), user_id (FK), currency
LedgerEntry	entry_id (PK), wallet_id (FK), payment_id (FK, nullable), type, bucket, amount, reason, created_at
Hold	hold_id (PK), wallet_id (FK), payment_id (FK), amount, status, created_at
TopUp	topup_id (PK), wallet_id (FK), amount, source, created_at
Biller	biller_id (PK), code, name, category, protocol, active
BillerService	service_id (PK), biller_id (FK), name, min_amount, max_amount, Payment	payment_id (PK), reference, customer_id (FK), agent_id (FK, nullable), service_id (FK), hold_id (FK, nullable), biller_account_ref, amount, fee, total, status, failure_reason, created_at, updated_at
PaymentTransition	transition_id (PK), payment_id (FK), from_status, to_status, event, at
IdempotencyRecord	idempotency_id (PK), key (UNIQUE), request_hash, payment_id (FK), response_snapshot, created_at
Refund	refund_id (PK), payment_id (FK), amount, reason, status, requested_at, approved_by (FK)
CallbackLog	callback_id (PK), biller_reference, payload, received_at, duplicate
FeeRule	fee_rule_id (PK), service_id (FK), strategy_type, parameters, active
Promotion	promotion_id (PK), biller_id (FK), start_date, end_date, active
Commission	commission_id (PK), payment_id (FK), agent_id (FK), amount, created_at
Notification	notification_id (PK), account_id (FK), payment_id (FK), channel, recipient, body, status, attempts, last_attempt_atAuditLog	audit_id (PK), actor_id (FK), action, entity_type, entity_id, reason, timestamp
SettlementFile	file_id (PK), file_name, settlement_date, imported_at
SettlementRecord	record_id (PK), file_id (FK), biller_reference, payment_reference, amount, status
ReconciliationReport	report_id (PK), run_date, total_checked, total_differences
ReconciliationDifference	difference_id (PK), report_id (FK), payment_id (FK, nullable), type, paylink_status, biller_status, review_status
AuditLog	audit_id (PK), actor_id (FK), action, entity_type, entity_id, reason, details, created_at

```

Constraints: Do not make more tables, Make the customer, agent, and stuff inherit from user,

Label the relations.

Output: cardinalities and relationships between the tables and the label for each relationship
~~~~

<a id="d-3"></a>

### D-3: Design: ERD, Mermaid code (ERD.md)

~~~~text
Context: payLink Ptroject (ERD) implementation

Task: make the ER Diagram mermaid code

User	  user_id (PK), name, phone, email, created_at
Customer	customer_id (PK, FK), verification_level, status, blocked_until
Agent	agent_id (PK, FK), agent_code, terminal_id
Staff	staff_id (PK, FK), role
Wallet	wallet_id (PK), user_id (FK), currency
LedgerEntry	entry_id (PK), wallet_id (FK), payment_id (FK, nullable), type, bucket, amount, reason, created_at
Hold	hold_id (PK), wallet_id (FK), payment_id (FK), amount, status, created_at
TopUp	topup_id (PK), wallet_id (FK), amount, source, created_at
Biller	biller_id (PK), code, name, category, protocol, active
BillerService	service_id (PK), biller_id (FK), name, min_amount, max_amount, Payment	payment_id (PK), reference, customer_id (FK), agent_id (FK, nullable), service_id (FK), hold_id (FK, nullable), biller_account_ref, amount, fee, total, status, failure_reason, created_at, updated_at
PaymentTransition	transition_id (PK), payment_id (FK), from_status, to_status, event, at
IdempotencyRecord	idempotency_id (PK), key (UNIQUE), request_hash, payment_id (FK), response_snapshot, created_at
Refund	refund_id (PK), payment_id (FK), amount, reason, status, requested_at, approved_by (FK)
CallbackLog	callback_id (PK), biller_reference, payload, received_at, duplicate
FeeRule	fee_rule_id (PK), service_id (FK), strategy_type, parameters, active
Promotion	promotion_id (PK), biller_id (FK), start_date, end_date, active
Commission	commission_id (PK), payment_id (FK), agent_id (FK), amount, created_at
Notification	notification_id (PK), account_id (FK), payment_id (FK), channel, recipient, body, status, attempts, last_attempt_atAuditLog	audit_id (PK), actor_id (FK), action, entity_type, entity_id, reason, timestamp
SettlementFile	file_id (PK), file_name, settlement_date, imported_at
SettlementRecord	record_id (PK), file_id (FK), biller_reference, payment_reference, amount, status
ReconciliationReport	report_id (PK), run_date, total_checked, total_differences
ReconciliationDifference	difference_id (PK), report_id (FK), payment_id (FK, nullable), type, paylink_status, biller_status, review_status
AuditLog	audit_id (PK), actor_id (FK), action, entity_type, entity_id, reason, details, created_at

```

- relationships and cardinalities
```
1. User inheritance (ISA relationships)
These are inheritance relationships, not ordinary foreign-key relationships.
Parent	Child	Cardinality	Relationship label
User	Customer	1 : 0..1	User is a Customer
User	Agent	1 : 0..1	User is an Agent
User	Staff	1 : 0..1	User is a Staff member

2. Accounts and Wallet relationships
Only Customers and Agents own wallets. Staff does not own a wallet.
Table 1	Table 2	Cardinality	Relationship label	FK
Customer	Wallet	1 : 0..1	Owns	Wallet.user_id
Agent	Wallet	1 : 0..1	Owns	Wallet.user_id
Wallet	LedgerEntry	1 : 0..*	Records	LedgerEntry.wallet_id
Wallet	Hold	1 : 0..*	Places	Hold.wallet_id
Wallet	TopUp	1 : 0..*	Receives	TopUp.wallet_id

Important implementation note: Since Wallet.user_id references User.user_id, the Customer–Wallet and Agent–Wallet relationships are subtype-specific logical relationships. Each wallet must belong to either a Customer or an Agent, never Staff. Enforce this rule in the database/application.
3. Biller and Service relationships
Table 1	Table 2	Cardinality	Relationship label	FK
Biller	BillerService	1 : 1..*	Offers	BillerService.biller_id

4. Payment relationships
Table 1	Table 2	Cardinality	Relationship label	FK
Customer	Payment	1 : 0..*	Makes	Payment.customer_id
Agent	Payment	1 : 0..*	Processes	Payment.agent_id
BillerService	Payment	1 : 0..*	Receives payment for	Payment.service_id
Payment	PaymentTransition	1 : 1..*	Has history of	PaymentTransition.payment_id
Payment	LedgerEntry	1 : 0..*	Generates	LedgerEntry.payment_id
Payment	Hold	1 : 0..1	Reserves funds through	Hold.payment_id
Payment	IdempotencyRecord	1 : 0..1	Is identified by	IdempotencyRecord.payment_id
Payment	Refund	1 : 0..*	Has refund requests	Refund.payment_id
Payment	Commission	1 : 0..1	Generates	Commission.payment_id
Payment	Notification	1 : 0..*	Triggers	Notification.payment_id
Payment	ReconciliationDifference	1 : 0..*	Has reconciliation differences	ReconciliationDifference.payment_id

Notes:
- Payment.agent_id is nullable because customers can pay without an agent.
- Hold.payment_id should be unique if each payment can have at most one hold.
- PaymentTransition has at least one record if the initial transition into INITIATED is logged.
- Payment.hold_id should be removed because Hold.payment_id already represents the relationship. Keep only one FK to avoid circular references.
- Commission is optional because direct customer payments do not generate agent commissions.
5. Fee and Promotion relationships
Table 1	Table 2	Cardinality	Relationship label	FK
BillerService	FeeRule	1 : 0..*	Has fee rules	FeeRule.service_id
Biller	Promotion	1 : 0..*	Offers promotions	Promotion.biller_id
Agent	Commission	1 : 0..*	Earns	Commission.agent_id

6. Limits relationship
There is no LimitConfig table in your approved list, so we should not introduce one.

The limits depend on the customer's verification level.
Table 1	Table 2	Cardinality	Relationship label
Customer	VerificationLevel (attribute)	Many : 1 (logical)	Determines payment limits

The limits are:
- BASIC: 5,000 EGP daily.
- VERIFIED: 30,000 EGP daily.
These values belong in system configuration, not in a new entity in your current ERD.
7. Refund and Staff relationships
Table 1	Table 2	Cardinality	Relationship label	FK
Staff	Refund	1 : 0..*	Approves	Refund.approved_by

Refund.approved_by is nullable because a refund can exist before a staff member approves it.
8. Notifications relationships
Table 1	Table 2	Cardinality	Relationship label	FK
Customer	Notification	1 : 0..*	Receives	Notification.user_id

The notification is associated with a Customer because the requirements specify customer notifications for payment completion and failure.
9. Audit Log relationships
Table 1	Table 2	Cardinality	Relationship label	FK
User	AuditLog	1 : 0..*	Performs actions recorded in	AuditLog.actor_id

This relationship allows the system to record actions performed by Admins and Support Employees.
10. Reconciliation relationships
Table 1	Table 2	Cardinality	Relationship label	FK
SettlementFile	SettlementRecord	1 : 0..*	Contains	SettlementRecord.file_id
ReconciliationReport	ReconciliationDifference	1 : 0..*	Reports	ReconciliationDifference.report_id
Payment	ReconciliationDifference	1 : 0..*	Has differences	ReconciliationDifference.payment_id

```

Constraints: Do not create more tables or relationships ,and make sure that the (customer, agent, and stuff) all of three tables inherit from (the user table) not the opposite and show the attributes in the ERD and their datatype, 
and exclude any FK attribute that I exclude it's table from the ERD

Output: ONLY the Mermaid code for the ERD, in one code block and put the code in file named ERD.md.
~~~~

<a id="d-4"></a>

### D-4: Design: Sequence Diagram, Pay a Bill (steps)

~~~~text
Context: payLink Ptroject (sequence diagram for pay a bill)
Task: write the steps of of paying a bill what happen and what function do it
Input:
- problem mentioned in functional requirments:
  ```
    2.2 One payment, step by step
    Sara opens the app and pays her electricity bill from her wallet:
    1. Login and limits. The system identifies Sara and checks her verification level (basic
    accounts may pay at most 5,000 EGP per day).
    2. Bill inquiry. Sara enters her meter number. PayLink asks the electricity company
    (ElectroCo) for the bill and shows 350.00 EGP due.
    3. Fee and total. PayLink adds its service fee (2.50 EGP) and shows a total of 352.50 EGP.
    4. Fraud checks. The system checks daily limit, number of payments in the last minute,
    and whether the account is blocked.
    5. Hold the money. 352.50 EGP is moved from Sara's available balance to a held balance.
    It is not spent yet.
    6. Call the biller. PayLink sends the payment to ElectroCo with a unique reference.
    7. Confirmation. ElectroCo answers: paid. PayLink turns the hold into a final charge,
    credits its own fee income, and records the commission if an agent was involved.
    8. Receipt. Sara gets an SMS and a push notification.
    9. Night reconciliation. ElectroCo sends a settlement file listing every payment it
    received. PayLink compares it with its own records and reports any difference.
    Every step can fail. Most of your project is about what the system does when it does.

  2.5 Payment life cycle
  Every payment is in exactly one state. Your design must allow only the transitions below
  (this is the basis of your state diagram and State pattern).
  From | Event | To
  Initiated | Fraud checks pass and wallet has enough funds | FundsHeld
  Initiated | Fraud check fails or funds are insufficient | Rejected
  FundsHeld | Request sent to biller | SentToBiller
  SentToBiller | Biller confirms | Completed
  SentToBiller | Biller refuses | Failed
  SentToBiller | No answer within the timeout | Unknown
  Unknown | Biller later confirms (callback, retry or settlement
  file) | Completed
  Unknown |Biller later refuses, or reconciliation finds no
  payment | Failed
  Failed | Hold released to the wallet | Refunded

  Completed, Rejected and Refunded are final. A payment in Unknown is never refunded
  automatically: money is only returned once the system is sure the biller did not receive it.

  2.6 Business rules
  These numbers are fixed so that every team solves the same problem. Put them in
  configuration, not in code.
  Rule | Value
  Daily payment limit | 5,000 EGP for basic accounts, 30,000 EGP for
  verified accounts
  Minimum and maximum single
  payment | 5 EGP and 10,000 EGP
  Fee for electricity and water | Fixed 2.50 EGP
  Fee for mobile top-up | 1.5% of the amount, minimum 1 EGP
  Fee for internet | Tiered: 2 EGP up to 200 EGP, 4 EGP above
  Promotion | During a promotion period the fee is 0 for one
  chosen biller (configurable start and end dates)
  Agent commission | 40% of the service fee, credited to the agent's
  wallet when the payment completes
  Velocity rule | More than 5 payments in 60 seconds from one
  account is blocked for 10 minutes
  Biller timeout | 10 seconds for live billers; after that the payment
  becomes Unknown
  Retries | A payment in Unknown is re-queried up to 3 times
  (after 1, 5 and 15 minutes) before it waits for
  reconciliation
  Notification retry | An SMS or email that fails is retried 3 times, then
  marked undelivered
  Rounding | All money uses exact decimal types, never floating
  point
  ```
- functional requirements:
```sql
ID Requirement Priority
FR-2A customer can be upgraded to verified, which
raises limits | Should
FR-3A customer can view wallet balance (available and
held) and transaction history | Must
FR-4A customer can top up the wallet (simulated card
or agent cash) | Must
FR-5Every balance change creates a ledger entry;
balances are computed from the ledger | Must
FR-6An admin can add, edit and disable billers and
services | Must
FR-7A customer can see the list of billers and the input
fields each requires | Must
FR-8A customer can run a bill inquiry and see the
amount, fee and total before paying | Must
FR-9A customer can pay a bill from the wallet | Must
FR-10A repeated request with the same idempotency
key returns the original result | Must
FR-11A payment follows the life cycle in section 2.5 and
no other transitions | Must
FR-12Funds are held before the biller is called and
released if the payment fails | Must
FR-13A payment that times out becomes Unknown and
is re-queried by the retry rules | Must
FR-14The system accepts asynchronous callbacks from
TopUpNet and ignores duplicates | Must
FR-15The system supports at least 3 billers with
different formats (ElectroCo, AquaCo, TopUpNet);
NetCo batch is optional | Must
FR-16Fees follow the rules in section 2.6, including the
promotion period | Must
FR-17An agent can pay on behalf of a customer and
earns commission | Should
FR-18Payments above the single-payment limit or the
daily limit are rejected with a clear reason | Must
FR-19More than 5 payments in 60 seconds blocks the
account for 10 minutes | Should
FR-20A support employee can search a payment by
reference and see its full history | Must
FR-21A support employee can block and unblock an
account | Should
FR-22A customer receives an SMS and a push message
on completion and on failure | Must
FR-23Failed notifications are retried 3 times then marked
undelivered | Should
FR-24An admin can edit fee and limit values without
redeploying | Should
FR-25Every money movement and admin action is
written to an audit log | Must
FR-26The system produces a daily reconciliation report
from a settlement file | Should
FR-27A customer can request a refund of a completed
payment; support approves it | Could
FR-28An admin can view daily totals: payments, fees
earned, commissions paid, failures per biller | Could
```

- class Diagram Plant code:

```
@startuml PayLink_Domain_Class_Diagram
skinparam classAttributeIconSize 0
skinparam packageStyle rectangle
hide empty members

enum VerificationLevel {
  BASIC
  VERIFIED
}
enum AccountStatus {
  ACTIVE
  BLOCKED
}
enum StaffRole {
  ADMIN
  SUPPORT
}
enum LedgerEntryType {
  TOPUP
  HOLD
  RELEASE
  CAPTURE
  FEE_INCOME
  COMMISSION
  REFUND
}
enum BalanceBucket {
  AVAILABLE
  HELD
}
enum HoldStatus {
  ACTIVE
  CAPTURED
  RELEASED
}
enum TopUpSource {
  CARD
  AGENT_CASH
}
enum BillerCategory {
  ELECTRICITY
  WATER
  MOBILE
  INTERNET
}
enum BillerProtocol {
  REST_JSON
  SOAP_XML
  ASYNC_REST
  BATCH_CSV
}
enum PaymentStatus {
  INITIATED
  FUNDS_HELD
  SENT_TO_BILLER
  COMPLETED
  FAILED
  UNKNOWN
  REJECTED
  REFUNDED
}
enum BillerResultStatus {
  CONFIRMED
  REFUSED
  ACCEPTED
  TIMEOUT
}
enum NotificationChannelType {
  SMS
  EMAIL
  PUSH
}
enum NotificationStatus {
  PENDING
  SENT
  UNDELIVERED
}
enum RefundStatus {
  REQUESTED
  APPROVED
  REJECTED
  DONE
}
enum DifferenceType {
  MISSING_IN_PAYLINK
  MISSING_IN_BILLER
  STATUS_MISMATCH
  AMOUNT_MISMATCH
}
enum ReviewStatus {
  OPEN
  REVIEWED
}

package "Accounts and Wallet" as AccountsAndWallet {
  abstract class Account {
    - id: UUID
    - name: String
    - phone: String
    - email: String
    - createdAt: DateTime
  }
  class Customer {
    - verificationLevel: VerificationLevel
    - status: AccountStatus
    - blockedUntil: DateTime
    + upgradeToVerified(): void
    + block(until: DateTime): void
    + unblock(): void
    + isBlocked(now: DateTime): boolean
  }
  class Agent {
    - agentCode: String
    - terminalId: String
  }
  class StaffUser {
    - role: StaffRole
  }
  class Wallet {
    - id: UUID
    - currency: String
    + getAvailableBalance(): Money
    + getHeldBalance(): Money
  }
  class LedgerEntry {
    - id: UUID
    - type: LedgerEntryType
    - bucket: BalanceBucket
    - amount: Money
    - reason: String
    - createdAt: DateTime
  }
  class Hold {
    - id: UUID
    - amount: Money
    - status: HoldStatus
    - createdAt: DateTime
  }
  class TopUp {
    - id: UUID
    - amount: Money
    - source: TopUpSource
    - createdAt: DateTime
  }
  class Money <<value object>> {
    - amount: BigDecimal
    - currency: String
    + add(m: Money): Money
    + subtract(m: Money): Money
    + multiply(f: BigDecimal): Money
    + compareTo(m: Money): int
  }
  class WalletService <<service>> {
    + createWallet(owner: Account): Wallet
    + topUp(w: Wallet, amt: Money, src: TopUpSource): TopUp
    + hold(w: Wallet, amt: Money, p: Payment): Hold
    + release(h: Hold): void
    + capture(h: Hold): void
    + credit(w: Wallet, amt: Money, reason: String): LedgerEntry
    + getHistory(w: Wallet): LedgerEntry[]
  }
  class AccountService <<service>> {
    + register(name: String, phone: String): Customer
    + upgrade(c: Customer): void
    + block(c: Customer): void
    + unblock(c: Customer): void
  }
}

Account <|-- Customer
Account <|-- Agent
Account <|-- StaffUser
Account "1" --> "0..1" Wallet : owns
Wallet "1" *-- "0..*" LedgerEntry : records
Wallet "1" --> "0..*" Hold : tracks
Wallet "1" --> "0..*" TopUp : logs
WalletService ..> Wallet : manages
AccountService ..> Customer : manages

package "Biller Catalog" as BillerCatalog {
  class Biller {
    - id: UUID
    - code: String
    - name: String
    - category: BillerCategory
    - protocol: BillerProtocol
    - active: boolean
    + enable(): void
    + disable(): void
  }
  class BillerService {
    - id: UUID
    - name: String
    - minAmount: Money
    - maxAmount: Money
    - active: boolean
    + isAmountAllowed(m: Money): boolean
  }
  class InputField {
    - name: String
    - label: String
    - dataType: String
    - required: boolean
    - regex: String
    + validate(value: String): boolean
  }
  class CatalogService <<service>> {
    + addBiller(b: Biller): void
    + editBiller(b: Biller): void
    + disableBiller(id: UUID): void
    + listBillers(): Biller[]
    + getRequiredFields(serviceId: UUID): InputField[]
  }
}

Biller "1" *-- "1..*" BillerService : offers
BillerService "1" *-- "0..*" InputField : requires
CatalogService ..> Biller : manages

package "Payment Processing" as PaymentProcessing {
  class Payment {
    - id: UUID
    - reference: String
    - idempotencyKey: String
    - billerAccountRef: String
    - amount: Money
    - fee: Money
    - total: Money
    - status: PaymentStatus
    - failureReason: String
    - createdAt: DateTime
    - updatedAt: DateTime
    + changeState(s: PaymentState): void
    + fraudPassed(): void
    + fraudFailed(): void
    + requestSent(): void
    + billerConfirmed(): void
    + billerRefused(): void
    + timeout(): void
    + holdReleased(): void
  }
  interface PaymentState {
    + onFraudPassed(p: Payment): void
    + onFraudFailed(p: Payment): void
    + onRequestSent(p: Payment): void
    + onBillerConfirmed(p: Payment): void
    + onBillerRefused(p: Payment): void
    + onTimeout(p: Payment): void
    + onLateConfirmation(p: Payment): void
    + onLateRefusal(p: Payment): void
    + onHoldReleased(p: Payment): void
    + getStatus(): PaymentStatus
  }
  class InitiatedState
  class FundsHeldState
  class SentToBillerState
  class UnknownState
  class CompletedState
  class FailedState
  class RejectedState
  class RefundedState
  class PaymentTransition {
    - id: UUID
    - fromStatus: PaymentStatus
    - toStatus: PaymentStatus
    - event: String
    - at: DateTime
  }
  class IdempotencyRecord {
    - key: String
    - requestHash: String
    - responseSnapshot: String
    - createdAt: DateTime
  }
  class Refund {
    - id: UUID
    - amount: Money
    - reason: String
    - status: RefundStatus
    - requestedAt: DateTime
    - approvedBy: UUID
  }
  class PaymentRequest <<DTO>> {
    - customerId: UUID
    - agentId: UUID
    - serviceId: UUID
    - billerAccountRef: String
    - amount: Money
    - idempotencyKey: String
  }
  class BillInquiryResult <<DTO>> {
    - billAmount: Money
    - fee: Money
    - total: Money
    - billerRef: String
  }
  class PaymentOrchestrator <<service>> {
    + inquire(serviceId: UUID, ref: String): BillInquiryResult
    + pay(req: PaymentRequest): Payment
    + handleBillerResult(p: Payment, r: BillerResult): void
    + handleCallback(ref: String, r: BillerResult): void
  }
  class IdempotencyService <<service>> {
    + find(key: String): IdempotencyRecord
    + save(r: IdempotencyRecord): void
  }
  class RefundService <<service>> {
    + requestRefund(p: Payment, reason: String): Refund
    + approve(r: Refund, staff: StaffUser): void
    + refundFailedPayment(p: Payment): void
  }
}

note top of PaymentState
  <<pattern>> State
  Payment delegates lifecycle events
  to its active PaymentState.
end note

PaymentState <|.. InitiatedState
PaymentState <|.. FundsHeldState
PaymentState <|.. SentToBillerState
PaymentState <|.. UnknownState
PaymentState <|.. CompletedState
PaymentState <|.. FailedState
PaymentState <|.. RejectedState
PaymentState <|.. RefundedState
Payment "1" o-- "1" PaymentState : current state
Payment "1" *-- "0..*" PaymentTransition : logs
Payment "0..*" --> "1" Customer : paid by
Payment "0..*" --> "0..1" Agent : via
Payment "0..*" --> "1" BillerService : for
Payment "1" --> "0..1" Hold : reserves
Payment "1" --> "0..*" LedgerEntry : posts
IdempotencyRecord "0..1" --> "1" Payment : tracks
Refund "0..*" --> "1" Payment : refunds
RefundService ..> Refund : processes
IdempotencyService ..> IdempotencyRecord : manages
PaymentOrchestrator ..> PaymentRequest : accepts
PaymentOrchestrator ..> BillInquiryResult : returns
PaymentOrchestrator ..> IdempotencyService : uses
PaymentOrchestrator ..> AccountsAndWallet.WalletService : uses

package "Biller Integration" as BillerIntegration {
  interface BillerAdapter {
    + inquire(req: InquiryRequest): BillInfo
    + pay(req: BillerPaymentRequest): BillerResult
    + queryStatus(ref: String): BillerResult
  }
  class ElectroCoAdapter {
    - baseUrl: String
    - timeoutSec: int
  }
  class ElectroCoV2Adapter {
    - baseUrl: String
    - signingKey: String
    - timeoutSec: int
  }
  class AquaCoAdapter {
    - endpoint: String
  }
  class TopUpNetAdapter {
    - baseUrl: String
    - callbackUrl: String
  }
  class NetCoBatchAdapter <<optional>> {
    - uploadDir: String
    - resultDir: String
  }
  class BillerAdapterFactory <<Factory>> {
    + getAdapter(billerCode: String): BillerAdapter
  }
  class BillerResult <<DTO>> {
    - status: BillerResultStatus
    - billerReference: String
    - errorCode: String
    - message: String
  }
  class CallbackHandler <<service>> {
    + handleTopUpNetCallback(payload: String): void
  }
  class CallbackLog {
    - id: UUID
    - billerReference: String
    - payload: String
    - receivedAt: DateTime
    - duplicate: boolean
  }
  interface RetryCommand {
    + execute(): void
    + getDelay(): Duration
  }
  class QueryUnknownPaymentCommand {
    - paymentId: UUID
    - attempt: int
    + execute(): void
    + getDelay(): Duration
  }
  class RetryScheduler <<service>> {
    + schedule(cmd: RetryCommand): void
    + runDue(): void
  }
}

note top of BillerAdapterFactory
  <<pattern>> Adapter / Factory
  Factory resolves billerCode to a
  unified BillerAdapter implementation.
end note

note top of RetryCommand
  <<pattern>> Command
  Encapsulates deferred status queries
  scheduled by RetryScheduler.
end note

BillerAdapter <|.. ElectroCoAdapter
BillerAdapter <|.. ElectroCoV2Adapter
BillerAdapter <|.. AquaCoAdapter
BillerAdapter <|.. TopUpNetAdapter
BillerAdapter <|.. NetCoBatchAdapter
BillerAdapterFactory ..> BillerAdapter : creates
BillerAdapter ..> BillerResult : produces
CallbackHandler ..> PaymentOrchestrator : notifies
CallbackHandler ..> CallbackLog : records
RetryCommand <|.. QueryUnknownPaymentCommand
RetryScheduler "1" --> "0..*" RetryCommand : schedules
PaymentOrchestrator ..> BillerAdapterFactory : uses

package "Fees and Commissions" as FeesAndCommissions {
  interface FeeStrategy {
    + calculate(amount: Money): Money
  }
  class FixedFeeStrategy {
    - fee: Money
  }
  class PercentageFeeStrategy {
    - rate: BigDecimal
    - minimum: Money
  }
  class TieredFeeStrategy {
    - threshold: Money
    - lowFee: Money
    - highFee: Money
  }
  class FeeRule <<config>> {
    - id: UUID
    - strategyType: String
    - params: JSON
  }
  class Promotion <<config>> {
    - id: UUID
    - startDate: Date
    - endDate: Date
    + isActive(d: Date): boolean
  }
  class FeeCalculator <<service>> {
    + calculate(s: BillerService, amt: Money, d: Date): Money
  }
  class Commission {
    - id: UUID
    - amount: Money
    - createdAt: DateTime
  }
  class CommissionCalculator <<service>> {
    - ratePercent: BigDecimal = 40
    + calculate(fee: Money): Money
    + credit(a: Agent, p: Payment): Commission
  }
}

note top of FeeStrategy
  <<pattern>> Strategy
  Interchangeable fee algorithms selected
  at runtime by FeeCalculator.
end note

FeeStrategy <|.. FixedFeeStrategy
FeeStrategy <|.. PercentageFeeStrategy
FeeStrategy <|.. TieredFeeStrategy
FeeCalculator --> "1" FeeStrategy : applies
FeeCalculator --> "0..*" Promotion : checks
FeeRule "1" --> "1" BillerService : configures
Promotion "0..*" --> "1" Biller : discounts
Commission "0..1" --> "1" PaymentProcessing.Payment : earned on
Commission "0..*" --> "1" Agent : credited to
CommissionCalculator ..> Commission : creates
PaymentOrchestrator ..> FeeCalculator : uses
PaymentOrchestrator ..> CommissionCalculator : uses

package "Notifications" as Notifications {
  interface PaymentObserver {
    + onPaymentEvent(e: PaymentEvent): void
  }
  class PaymentEvent <<DTO>> {
    - paymentId: UUID
    - type: String
    - occurredAt: DateTime
  }
  class PaymentEventPublisher <<Subject>> {
    + subscribe(o: PaymentObserver): void
    + unsubscribe(o: PaymentObserver): void
    + publish(e: PaymentEvent): void
  }
  class NotificationService <<service>> {
    - maxRetries: int = 3
    + onPaymentEvent(e: PaymentEvent): void
    + notify(a: Account, templateCode: String): void
    + retry(n: Notification): void
  }
  interface NotificationChannel {
    + send(n: Notification): boolean
  }
  class SmsChannel
  class EmailChannel
  class PushChannel
  class Notification {
    - id: UUID
    - channel: NotificationChannelType
    - recipient: String
    - body: String
    - status: NotificationStatus
    - attempts: int
    - lastAttemptAt: DateTime
    + markSent(): void
    + markFailedAttempt(): void
    + markUndelivered(): void
  }
  class MessageTemplate {
    - code: String
    - channel: NotificationChannelType
    - body: String
    + render(params: Map): String
  }
}

note top of PaymentEventPublisher
  <<pattern>> Observer
  Decouples payment lifecycle events
  from notification delivery.
end note

PaymentObserver <|.. NotificationService
PaymentEventPublisher "1" o-- "0..*" PaymentObserver : notifies
PaymentEventPublisher ..> PaymentEvent : publishes
NotificationChannel <|.. SmsChannel
NotificationChannel <|.. EmailChannel
NotificationChannel <|.. PushChannel
NotificationService ..> NotificationChannel : dispatches via
NotificationService ..> MessageTemplate : renders
NotificationService ..> Notification : manages
Notification "0..*" --> "1" Account : sent to
PaymentOrchestrator ..> PaymentEventPublisher : uses

package "Fraud Checks" as FraudChecks {
  interface FraudRule {
    + setNext(r: FraudRule): FraudRule
    + check(ctx: FraudContext): FraudResult
  }
  abstract class AbstractFraudRule {
    # next: FraudRule
    + setNext(r: FraudRule): FraudRule
    + check(ctx: FraudContext): FraudResult
    # evaluate(ctx: FraudContext): FraudResult
  }
  class AmountLimitRule {
    - min: Money
    - max: Money
  }
  class DailyLimitRule {
    - basicLimit: Money
    - verifiedLimit: Money
  }
  class VelocityRule {
    - maxPayments: int = 5
    - windowSec: int = 60
    - blockMinutes: int = 10
  }
  class BlockedAccountRule
  class FraudContext <<DTO>> {
    - customer: Customer
    - amount: Money
    - now: DateTime
  }
  class FraudResult <<DTO>> {
    - passed: boolean
    - reason: String
  }
  class FraudCheckService <<service>> {
    + runChain(ctx: FraudContext): FraudResult
  }
}

note top of FraudRule
  <<pattern>> Chain of Responsibility
  Passes FraudContext sequentially through
  linked validation rules.
end note

FraudRule <|.. AbstractFraudRule
AbstractFraudRule <|-- AmountLimitRule
AbstractFraudRule <|-- DailyLimitRule
AbstractFraudRule <|-- VelocityRule
AbstractFraudRule <|-- BlockedAccountRule
AbstractFraudRule "1" --> "0..1" FraudRule : next
FraudCheckService "1" --> "1" FraudRule : chain head
FraudCheckService ..> FraudContext : evaluates
FraudCheckService ..> FraudResult : returns
PaymentOrchestrator ..> FraudCheckService : uses

package "Reconciliation" as Reconciliation {
  class SettlementFile {
    - id: UUID
    - fileName: String
    - settlementDate: Date
    - importedAt: DateTime
  }
  class SettlementRecord {
    - billerReference: String
    - paymentReference: String
    - amount: Money
    - status: String
  }
  class ReconciliationReport {
    - id: UUID
    - runDate: Date
    - totalChecked: int
    - totalDifferences: int
  }
  class ReconciliationDifference {
    - id: UUID
    - type: DifferenceType
    - paylinkStatus: String
    - billerStatus: String
    - review: ReviewStatus
  }
  class ReconciliationService <<service>> {
    + importFile(f: File): SettlementFile
    + reconcile(f: SettlementFile): ReconciliationReport
    + generateReport(date: Date): ReconciliationReport
  }
}

SettlementFile "1" *-- "0..*" SettlementRecord : contains
ReconciliationReport "1" *-- "0..*" ReconciliationDifference : reports
ReconciliationDifference "0..*" --> "0..1" PaymentProcessing.Payment : references
ReconciliationService ..> SettlementFile : imports
ReconciliationService ..> ReconciliationReport : generates

package "Cross-cutting" as CrossCutting {
  class AuditLog {
    - id: UUID
    - actorId: UUID
    - action: String
    - entityType: String
    - entityId: String
    - reason: String
    - details: String
    - at: DateTime
  }
  class AuditService <<service>> {
    + record(actor: UUID, action: String, entity: String, reason: String): void
  }
  class ConfigService <<service>> {
    + getLimit(key: String): Money
    + getFeeRule(serviceId: UUID): FeeRule
    + update(key: String, value: String): void
  }
}

AuditService "1" --> "0..*" AuditLog : writes
@enduml
```
Constraints: Do not make over steps and do not use functions not in the class diagram

output:
only the steps of making the (pay a bill)
~~~~

<a id="d-5"></a>

### D-5: Design: Sequence Diagram, Pay a Bill (Mermaid code)

~~~~text
Context: PayLink, use case: Pay a Bill (Electricity Bill).



Participants:
Customer, PaymentOrchestrator, Payment, IdempotencyService, AccountService, WalletService, FeeCalculator, FraudCheckService, BillerAdapterFactory, ElectroCoAdapter, BillerResult, Hold, CommissionCalculator, Agent, PaymentEventPublisher, NotificationService, SmsChannel, PushChannel, RetryScheduler, QueryUnknownPaymentCommand.



Task: Write a Mermaid `sequenceDiagram` describing the complete process of paying an electricity bill using the customer's wallet.

### Input

1. Customer initiates the payment by calling `PaymentOrchestrator.pay(req)`.
2. PaymentOrchestrator checks whether the request has already been processed using `IdempotencyService.find(key)`.
   - If an existing record is found, return its original `responseSnapshot` without processing the payment again.
   - Otherwise, continue.
3. PaymentOrchestrator checks the customer's account status using `Customer.isBlocked(now)` and reads the customer's `verificationLevel`.
   - If the account is blocked, reject the payment.
   - Otherwise, continue.
4. PaymentOrchestrator calculates the service fee using `FeeCalculator.calculate(s, amt, d)`.
   - Electricity normally has a fixed fee of 2.50 EGP.
   - If an active promotion applies, the fee is 0 EGP.
   - The total is the bill amount plus the calculated fee.
5. PaymentOrchestrator creates a Payment instance with the `INITIATED` status and runs fraud checks using `FraudCheckService.runChain(ctx)`.
   - The fraud chain checks:
     - Minimum and maximum single-payment limits.
     - Daily payment limit according to verification level.
     - Velocity rule (maximum 5 payments in 60 seconds).
     - Blocked account status.
   - If fraud checks fail, call `Payment.fraudFailed()` and return the rejection reason.
   - If fraud checks pass, continue.
6. PaymentOrchestrator calls `WalletService.hold(w, amt, p)` to move the total amount from the available balance to the held balance.
   - If funds are insufficient, transition the payment to `REJECTED` using the existing state-management mechanism.
   - Otherwise, call `Payment.fraudPassed()` to transition to `FUNDS_HELD`.
   - The hold operation must create the corresponding ledger entries.
7. PaymentOrchestrator obtains the appropriate adapter using `BillerAdapterFactory.getAdapter(billerCode)`.
   - The factory returns the ElectroCoAdapter.
   - PaymentOrchestrator calls `Payment.requestSent()` to transition to `SENT_TO_BILLER`.
   - Then ElectroCoAdapter receives the payment through `ElectroCoAdapter.pay(req)`.
8. ElectroCoAdapter returns a `BillerResult`.\
   Handle the three possible outcomes using `alt / else`:
   - CONFIRMED:
     - PaymentOrchestrator calls `PaymentOrchestrator.handleBillerResult(p, r)`.
     - Payment calls `Payment.billerConfirmed()` and transitions to `COMPLETED`.
     - PaymentOrchestrator calls `WalletService.capture(h)` to finalize the held amount.
     - Record the service fee income through the wallet ledger mechanism.
     - If an agent is involved, call `CommissionCalculator.calculate(fee)` and `CommissionCalculator.credit(a, p)`.
   - REFUSED:
     - PaymentOrchestrator calls `PaymentOrchestrator.handleBillerResult(p, r)`.
     - Payment calls `Payment.billerRefused()` and transitions to `FAILED`.
     - PaymentOrchestrator calls `WalletService.release(h)`.
     - After the hold is released, call `Payment.holdReleased()` to transition to `REFUNDED`.
   - TIMEOUT:
     - PaymentOrchestrator calls `Payment.timeout()` and transitions to `UNKNOWN`.
     - The held amount must remain held. Do not refund automatically.
     - Create a `QueryUnknownPaymentCommand` and schedule it using `RetryScheduler.schedule(cmd)`.
9. Unknown payment recovery:
   - RetryScheduler executes scheduled commands using `RetryScheduler.runDue()`.
   - QueryUnknownPaymentCommand executes using `QueryUnknownPaymentCommand.execute()`.
   - It queries ElectroCo using `ElectroCoAdapter.queryStatus(ref)`.
   - The retry delays are 1, 5, and 15 minutes, up to 3 attempts.
   - If ElectroCo confirms the payment, call `PaymentOrchestrator.handleBillerResult(p, r)` and transition to `COMPLETED` using the appropriate payment state method.
   - If ElectroCo refuses the payment, call `PaymentOrchestrator.handleBillerResult(p, r)` and transition to `FAILED`, release the hold using `WalletService.release(h)`, then call `Payment.holdReleased()` to transition to `REFUNDED`.
   - If all retries fail to establish the result, keep the payment in `UNKNOWN` and wait for reconciliation. Never release the hold automatically.
10. Payment notifications:
    - PaymentOrchestrator publishes the payment event using `PaymentEventPublisher.publish(e)`.
    - NotificationService receives the event through `NotificationService.onPaymentEvent(e)`.
    - NotificationService sends SMS and push notifications through `SmsChannel.send(n)` and `PushChannel.send(n)`.
    - If a notification fails, use `NotificationService.retry(n)` up to 3 times.
    - Use `Notification.markSent()`, `Notification.markFailedAttempt()`, and `Notification.markUndelivered()` to represent notification status changes.
11. PaymentOrchestrator saves the idempotency record using `IdempotencyService.save(r)` and returns the payment result to Customer.

Strict Constraints – Must Follow:

1. Use ONLY methods that actually exist in the supplied PlantUML class diagram.



Do not invent methods, even if they seem logically necessary.



Use the following exact method names and signatures:

| Class                      | Allowed methods                                                                                                                            |
| -------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------ |
| Customer                   | `isBlocked(now)`                                                                                                                           |
| PaymentOrchestrator        | `pay(req)`, `inquire(serviceId, ref)`, `handleBillerResult(p, r)`, `handleCallback(ref, r)`                                                |
| Payment                    | `changeState(s)`, `fraudPassed()`, `fraudFailed()`, `requestSent()`, `billerConfirmed()`, `billerRefused()`, `timeout()`, `holdReleased()` |
| IdempotencyService         | `find(key)`, `save(r)`                                                                                                                     |
| AccountService             | `register(name, phone)`, `upgrade(c)`, `block(c)`, `unblock(c)`                                                                            |
| WalletService              | `createWallet(owner)`, `topUp(w, amt, src)`, `hold(w, amt, p)`, `release(h)`, `capture(h)`, `credit(w, amt, reason)`, `getHistory(w)`      |
| Wallet                     | `getAvailableBalance()`, `getHeldBalance()`                                                                                                |
| FeeCalculator              | `calculate(s, amt, d)`                                                                                                                     |
| FraudCheckService          | `runChain(ctx)`                                                                                                                            |
| BillerAdapterFactory       | `getAdapter(billerCode)`                                                                                                                   |
| ElectroCoAdapter           | `inquire(req)`, `pay(req)`, `queryStatus(ref)`                                                                                             |
| CommissionCalculator       | `calculate(fee)`, `credit(a, p)`                                                                                                           |
| PaymentEventPublisher      | `subscribe(o)`, `unsubscribe(o)`, `publish(e)`                                                                                             |
| NotificationService        | `onPaymentEvent(e)`, `notify(a, templateCode)`, `retry(n)`                                                                                 |
| SmsChannel / PushChannel   | `send(n)`                                                                                                                                  |
| Notification               | `markSent()`, `markFailedAttempt()`, `markUndelivered()`                                                                                   |
| RetryScheduler             | `schedule(cmd)`, `runDue()`                                                                                                                |
| QueryUnknownPaymentCommand | `execute()`, `getDelay()`                                                                                                                  |

2. Important restrictions:

- Do not use `AccountService.verify()` because it does not exist.
- Do not use `WalletService.getBalance()`; use `Wallet.getAvailableBalance()` and `Wallet.getHeldBalance()`.
- Do not use `Payment.create()` because it does not exist.
- Do not use `PaymentOrchestrator.getAdapter()`; use `BillerAdapterFactory.getAdapter(billerCode)`.
- Do not use `WalletService.recordFeeIncome()`; use the existing `WalletService.credit(w, amt, reason)` method where applicable.
- Do not use `Payment.processResult()` or any other invented method.
- Do not show `Customer.payBill()` because Customer has no such method in the class diagram.
- Do not represent attributes, constructors, or enum values as method calls.
- Do not invent methods for classes that have no declared operations.
- Object creation and internal state changes can be represented as internal actions or notes, not as invented method calls.

3. Diagram notation:

- Use Mermaid `sequenceDiagram` syntax.
- Use `alt / else / end` for alternative scenarios.
- Use dashed arrows (`-->>`) for responses and return messages.
- Use solid arrows (`->>`) for method calls.
- Use self-messages when an object calls one of its own declared methods.
- Use `Note over` to explain business rules and important constraints.
- Show payment lifecycle transitions explicitly:\
  `INITIATED → FUNDS_HELD → SENT_TO_BILLER → COMPLETED / FAILED / UNKNOWN`.
- Show the transition `FAILED → REFUNDED` only after releasing the hold.
- Show `INITIATED → REJECTED` when fraud checks fail or funds are insufficient.
- Keep the diagram readable and avoid unnecessary complexity.
- Include successful, rejected, failed, and timeout scenarios.
- Keep asynchronous recovery logically separate within the same diagram using a `Note` or `opt` block.
- Do not include the night reconciliation process.
- Do not include methods or participants that contradict the supplied class diagram.
4. Class diagram is the single source of truth.



If a required operation is missing from the class diagram, do not invent it. Represent the behavior as an internal action or note instead.

Output:
Generate ONLY the Mermaid sequence diagram code, inside one code block.
Save the generated output in a Markdown file named:sequenceDiagramPay_A_Bill.md
~~~~

<a id="d-6"></a>

### D-6: Design: Sequence Diagram, Refund a Failed Payment (steps)

~~~~text
Context: payLink Ptroject (sequence diagram for refund a failed payment)
Task: write the steps of of refund a failed payment what happen and what function do it
Input:
- problem mentioned in functional requirments:'
```
RefundReturning held or charged money to the wallet
after a failed or cancelled payment
2.5 Payment life cycle
Every payment is in exactly one state. Your design must allow only the transitions below
(this is the basis of your state diagram and State pattern).
FromEventTo
InitiatedFraud checks pass and wallet has enough fundsFundsHeld
InitiatedFraud check fails or funds are insufficientRejected
FundsHeldRequest sent to billerSentToBiller
SentToBillerBiller confirmsCompleted
SentToBillerBiller refusesFailed
SentToBillerNo answer within the timeoutUnknown
UnknownBiller later confirms (callback, retry or settlement
file)Completed
UnknownBiller later refuses, or reconciliation finds no
paymentFailed
FailedHold released to the walletRefunded
Completed, Rejected and Refunded are final. A payment in Unknown is never refunded
automatically: money is only returned once the system is sure the biller did not receive it.
Accounts and Wallet Customers, agents, verification levels, wallets,
ledger entries, holds, top-ups, refunds
```
  verified accounts
  Minimum and maximum single
  payment | 5 EGP and 10,000 EGP
  Fee for electricity and water | Fixed 2.50 EGP
  Fee for mobile top-up | 1.5% of the amount, minimum 1 EGP
  Fee for internet | Tiered: 2 EGP up to 200 EGP, 4 EGP above
  Promotion | During a promotion period the fee is 0 for one
  chosen biller (configurable start and end dates)
  Agent commission | 40% of the service fee, credited to the agent's
  wallet when the payment completes
  Velocity rule | More than 5 payments in 60 seconds from one
  account is blocked for 10 minutes
  Biller timeout | 10 seconds for live billers; after that the payment
  becomes Unknown
  Retries | A payment in Unknown is re-queried up to 3 times
  (after 1, 5 and 15 minutes) before it waits for
  reconciliation
  Notification retry | An SMS or email that fails is retried 3 times, then
  marked undelivered
  Rounding | All money uses exact decimal types, never floating
  point
  ```
- functional requirements:
```sql
ID Requirement Priority
FR-2A customer can be upgraded to verified, which
raises limits | Should
FR-3A customer can view wallet balance (available and
held) and transaction history | Must
FR-4A customer can top up the wallet (simulated card
or agent cash) | Must
FR-5Every balance change creates a ledger entry;
balances are computed from the ledger | Must
FR-6An admin can add, edit and disable billers and
services | Must
FR-7A customer can see the list of billers and the input
fields each requires | Must
FR-8A customer can run a bill inquiry and see the
amount, fee and total before paying | Must
FR-9A customer can pay a bill from the wallet | Must
FR-10A repeated request with the same idempotency
key returns the original result | Must
FR-11A payment follows the life cycle in section 2.5 and
no other transitions | Must
FR-12Funds are held before the biller is called and
released if the payment fails | Must
FR-13A payment that times out becomes Unknown and
is re-queried by the retry rules | Must
FR-14The system accepts asynchronous callbacks from
TopUpNet and ignores duplicates | Must
FR-15The system supports at least 3 billers with
different formats (ElectroCo, AquaCo, TopUpNet);
NetCo batch is optional | Must
FR-16Fees follow the rules in section 2.6, including the
promotion period | Must
FR-17An agent can pay on behalf of a customer and
earns commission | Should
FR-18Payments above the single-payment limit or the
daily limit are rejected with a clear reason | Must
FR-19More than 5 payments in 60 seconds blocks the
account for 10 minutes | Should
FR-20A support employee can search a payment by
reference and see its full history | Must
FR-21A support employee can block and unblock an
account | Should
FR-22A customer receives an SMS and a push message
on completion and on failure | Must
FR-23Failed notifications are retried 3 times then marked
undelivered | Should
FR-24An admin can edit fee and limit values without
redeploying | Should
FR-25Every money movement and admin action is
written to an audit log | Must
FR-26The system produces a daily reconciliation report
from a settlement file | Should
FR-27A customer can request a refund of a completed
payment; support approves it | Could
FR-28An admin can view daily totals: payments, fees
earned, commissions paid, failures per biller | Could
```

- class Diagram Plant code:

```
@startuml PayLink_Domain_Class_Diagram
skinparam classAttributeIconSize 0
skinparam packageStyle rectangle
hide empty members

enum VerificationLevel {
  BASIC
  VERIFIED
}
enum AccountStatus {
  ACTIVE
  BLOCKED
}
enum StaffRole {
  ADMIN
  SUPPORT
}
enum LedgerEntryType {
  TOPUP
  HOLD
  RELEASE
  CAPTURE
  FEE_INCOME
  COMMISSION
  REFUND
}
enum BalanceBucket {
  AVAILABLE
  HELD
}
enum HoldStatus {
  ACTIVE
  CAPTURED
  RELEASED
}
enum TopUpSource {
  CARD
  AGENT_CASH
}
enum BillerCategory {
  ELECTRICITY
  WATER
  MOBILE
  INTERNET
}
enum BillerProtocol {
  REST_JSON
  SOAP_XML
  ASYNC_REST
  BATCH_CSV
}
enum PaymentStatus {
  INITIATED
  FUNDS_HELD
  SENT_TO_BILLER
  COMPLETED
  FAILED
  UNKNOWN
  REJECTED
  REFUNDED
}
enum BillerResultStatus {
  CONFIRMED
  REFUSED
  ACCEPTED
  TIMEOUT
}
enum NotificationChannelType {
  SMS
  EMAIL
  PUSH
}
enum NotificationStatus {
  PENDING
  SENT
  UNDELIVERED
}
enum RefundStatus {
  REQUESTED
  APPROVED
  REJECTED
  DONE
}
enum DifferenceType {
  MISSING_IN_PAYLINK
  MISSING_IN_BILLER
  STATUS_MISMATCH
  AMOUNT_MISMATCH
}
enum ReviewStatus {
  OPEN
  REVIEWED
}

package "Accounts and Wallet" as AccountsAndWallet {
  abstract class Account {
    - id: UUID
    - name: String
    - phone: String
    - email: String
    - createdAt: DateTime
  }
  class Customer {
    - verificationLevel: VerificationLevel
    - status: AccountStatus
    - blockedUntil: DateTime
    + upgradeToVerified(): void
    + block(until: DateTime): void
    + unblock(): void
    + isBlocked(now: DateTime): boolean
  }
  class Agent {
    - agentCode: String
    - terminalId: String
  }
  class StaffUser {
    - role: StaffRole
  }
  class Wallet {
    - id: UUID
    - currency: String
    + getAvailableBalance(): Money
    + getHeldBalance(): Money
  }
  class LedgerEntry {
    - id: UUID
    - type: LedgerEntryType
    - bucket: BalanceBucket
    - amount: Money
    - reason: String
    - createdAt: DateTime
  }
  class Hold {
    - id: UUID
    - amount: Money
    - status: HoldStatus
    - createdAt: DateTime
  }
  class TopUp {
    - id: UUID
    - amount: Money
    - source: TopUpSource
    - createdAt: DateTime
  }
  class Money <<value object>> {
    - amount: BigDecimal
    - currency: String
    + add(m: Money): Money
    + subtract(m: Money): Money
    + multiply(f: BigDecimal): Money
    + compareTo(m: Money): int
  }
  class WalletService <<service>> {
    + createWallet(owner: Account): Wallet
    + topUp(w: Wallet, amt: Money, src: TopUpSource): TopUp
    + hold(w: Wallet, amt: Money, p: Payment): Hold
    + release(h: Hold): void
    + capture(h: Hold): void
    + credit(w: Wallet, amt: Money, reason: String): LedgerEntry
    + getHistory(w: Wallet): LedgerEntry[]
  }
  class AccountService <<service>> {
    + register(name: String, phone: String): Customer
    + upgrade(c: Customer): void
    + block(c: Customer): void
    + unblock(c: Customer): void
  }
}

Account <|-- Customer
Account <|-- Agent
Account <|-- StaffUser
Account "1" --> "0..1" Wallet : owns
Wallet "1" *-- "0..*" LedgerEntry : records
Wallet "1" --> "0..*" Hold : tracks
Wallet "1" --> "0..*" TopUp : logs
WalletService ..> Wallet : manages
AccountService ..> Customer : manages

package "Biller Catalog" as BillerCatalog {
  class Biller {
    - id: UUID
    - code: String
    - name: String
    - category: BillerCategory
    - protocol: BillerProtocol
    - active: boolean
    + enable(): void
    + disable(): void
  }
  class BillerService {
    - id: UUID
    - name: String
    - minAmount: Money
    - maxAmount: Money
    - active: boolean
    + isAmountAllowed(m: Money): boolean
  }
  class InputField {
    - name: String
    - label: String
    - dataType: String
    - required: boolean
    - regex: String
    + validate(value: String): boolean
  }
  class CatalogService <<service>> {
    + addBiller(b: Biller): void
    + editBiller(b: Biller): void
    + disableBiller(id: UUID): void
    + listBillers(): Biller[]
    + getRequiredFields(serviceId: UUID): InputField[]
  }
}

Biller "1" *-- "1..*" BillerService : offers
BillerService "1" *-- "0..*" InputField : requires
CatalogService ..> Biller : manages

package "Payment Processing" as PaymentProcessing {
  class Payment {
    - id: UUID
    - reference: String
    - idempotencyKey: String
    - billerAccountRef: String
    - amount: Money
    - fee: Money
    - total: Money
    - status: PaymentStatus
    - failureReason: String
    - createdAt: DateTime
    - updatedAt: DateTime
    + changeState(s: PaymentState): void
    + fraudPassed(): void
    + fraudFailed(): void
    + requestSent(): void
    + billerConfirmed(): void
    + billerRefused(): void
    + timeout(): void
    + holdReleased(): void
  }
  interface PaymentState {
    + onFraudPassed(p: Payment): void
    + onFraudFailed(p: Payment): void
    + onRequestSent(p: Payment): void
    + onBillerConfirmed(p: Payment): void
    + onBillerRefused(p: Payment): void
    + onTimeout(p: Payment): void
    + onLateConfirmation(p: Payment): void
    + onLateRefusal(p: Payment): void
    + onHoldReleased(p: Payment): void
    + getStatus(): PaymentStatus
  }
  class InitiatedState
  class FundsHeldState
  class SentToBillerState
  class UnknownState
  class CompletedState
  class FailedState
  class RejectedState
  class RefundedState
  class PaymentTransition {
    - id: UUID
    - fromStatus: PaymentStatus
    - toStatus: PaymentStatus
    - event: String
    - at: DateTime
  }
  class IdempotencyRecord {
    - key: String
    - requestHash: String
    - responseSnapshot: String
    - createdAt: DateTime
  }
  class Refund {
    - id: UUID
    - amount: Money
    - reason: String
    - status: RefundStatus
    - requestedAt: DateTime
    - approvedBy: UUID
  }
  class PaymentRequest <<DTO>> {
    - customerId: UUID
    - agentId: UUID
    - serviceId: UUID
    - billerAccountRef: String
    - amount: Money
    - idempotencyKey: String
  }
  class BillInquiryResult <<DTO>> {
    - billAmount: Money
    - fee: Money
    - total: Money
    - billerRef: String
  }
  class PaymentOrchestrator <<service>> {
    + inquire(serviceId: UUID, ref: String): BillInquiryResult
    + pay(req: PaymentRequest): Payment
    + handleBillerResult(p: Payment, r: BillerResult): void
    + handleCallback(ref: String, r: BillerResult): void
  }
  class IdempotencyService <<service>> {
    + find(key: String): IdempotencyRecord
    + save(r: IdempotencyRecord): void
  }
  class RefundService <<service>> {
    + requestRefund(p: Payment, reason: String): Refund
    + approve(r: Refund, staff: StaffUser): void
    + refundFailedPayment(p: Payment): void
  }
}

note top of PaymentState
  <<pattern>> State
  Payment delegates lifecycle events
  to its active PaymentState.
end note

PaymentState <|.. InitiatedState
PaymentState <|.. FundsHeldState
PaymentState <|.. SentToBillerState
PaymentState <|.. UnknownState
PaymentState <|.. CompletedState
PaymentState <|.. FailedState
PaymentState <|.. RejectedState
PaymentState <|.. RefundedState
Payment "1" o-- "1" PaymentState : current state
Payment "1" *-- "0..*" PaymentTransition : logs
Payment "0..*" --> "1" Customer : paid by
Payment "0..*" --> "0..1" Agent : via
Payment "0..*" --> "1" BillerService : for
Payment "1" --> "0..1" Hold : reserves
Payment "1" --> "0..*" LedgerEntry : posts
IdempotencyRecord "0..1" --> "1" Payment : tracks
Refund "0..*" --> "1" Payment : refunds
RefundService ..> Refund : processes
IdempotencyService ..> IdempotencyRecord : manages
PaymentOrchestrator ..> PaymentRequest : accepts
PaymentOrchestrator ..> BillInquiryResult : returns
PaymentOrchestrator ..> IdempotencyService : uses
PaymentOrchestrator ..> AccountsAndWallet.WalletService : uses

package "Biller Integration" as BillerIntegration {
  interface BillerAdapter {
    + inquire(req: InquiryRequest): BillInfo
    + pay(req: BillerPaymentRequest): BillerResult
    + queryStatus(ref: String): BillerResult
  }
  class ElectroCoAdapter {
    - baseUrl: String
    - timeoutSec: int
  }
  class ElectroCoV2Adapter {
    - baseUrl: String
    - signingKey: String
    - timeoutSec: int
  }
  class AquaCoAdapter {
    - endpoint: String
  }
  class TopUpNetAdapter {
    - baseUrl: String
    - callbackUrl: String
  }
  class NetCoBatchAdapter <<optional>> {
    - uploadDir: String
    - resultDir: String
  }
  class BillerAdapterFactory <<Factory>> {
    + getAdapter(billerCode: String): BillerAdapter
  }
  class BillerResult <<DTO>> {
    - status: BillerResultStatus
    - billerReference: String
    - errorCode: String
    - message: String
  }
  class CallbackHandler <<service>> {
    + handleTopUpNetCallback(payload: String): void
  }
  class CallbackLog {
    - id: UUID
    - billerReference: String
    - payload: String
    - receivedAt: DateTime
    - duplicate: boolean
  }
  interface RetryCommand {
    + execute(): void
    + getDelay(): Duration
  }
  class QueryUnknownPaymentCommand {
    - paymentId: UUID
    - attempt: int
    + execute(): void
    + getDelay(): Duration
  }
  class RetryScheduler <<service>> {
    + schedule(cmd: RetryCommand): void
    + runDue(): void
  }
}

note top of BillerAdapterFactory
  <<pattern>> Adapter / Factory
  Factory resolves billerCode to a
  unified BillerAdapter implementation.
end note

note top of RetryCommand
  <<pattern>> Command
  Encapsulates deferred status queries
  scheduled by RetryScheduler.
end note

BillerAdapter <|.. ElectroCoAdapter
BillerAdapter <|.. ElectroCoV2Adapter
BillerAdapter <|.. AquaCoAdapter
BillerAdapter <|.. TopUpNetAdapter
BillerAdapter <|.. NetCoBatchAdapter
BillerAdapterFactory ..> BillerAdapter : creates
BillerAdapter ..> BillerResult : produces
CallbackHandler ..> PaymentOrchestrator : notifies
CallbackHandler ..> CallbackLog : records
RetryCommand <|.. QueryUnknownPaymentCommand
RetryScheduler "1" --> "0..*" RetryCommand : schedules
PaymentOrchestrator ..> BillerAdapterFactory : uses

package "Fees and Commissions" as FeesAndCommissions {
  interface FeeStrategy {
    + calculate(amount: Money): Money
  }
  class FixedFeeStrategy {
    - fee: Money
  }
  class PercentageFeeStrategy {
    - rate: BigDecimal
    - minimum: Money
  }
  class TieredFeeStrategy {
    - threshold: Money
    - lowFee: Money
    - highFee: Money
  }
  class FeeRule <<config>> {
    - id: UUID
    - strategyType: String
    - params: JSON
  }
  class Promotion <<config>> {
    - id: UUID
    - startDate: Date
    - endDate: Date
    + isActive(d: Date): boolean
  }
  class FeeCalculator <<service>> {
    + calculate(s: BillerService, amt: Money, d: Date): Money
  }
  class Commission {
    - id: UUID
    - amount: Money
    - createdAt: DateTime
  }
  class CommissionCalculator <<service>> {
    - ratePercent: BigDecimal = 40
    + calculate(fee: Money): Money
    + credit(a: Agent, p: Payment): Commission
  }
}

note top of FeeStrategy
  <<pattern>> Strategy
  Interchangeable fee algorithms selected
  at runtime by FeeCalculator.
end note

FeeStrategy <|.. FixedFeeStrategy
FeeStrategy <|.. PercentageFeeStrategy
FeeStrategy <|.. TieredFeeStrategy
FeeCalculator --> "1" FeeStrategy : applies
FeeCalculator --> "0..*" Promotion : checks
FeeRule "1" --> "1" BillerService : configures
Promotion "0..*" --> "1" Biller : discounts
Commission "0..1" --> "1" PaymentProcessing.Payment : earned on
Commission "0..*" --> "1" Agent : credited to
CommissionCalculator ..> Commission : creates
PaymentOrchestrator ..> FeeCalculator : uses
PaymentOrchestrator ..> CommissionCalculator : uses

package "Notifications" as Notifications {
  interface PaymentObserver {
    + onPaymentEvent(e: PaymentEvent): void
  }
  class PaymentEvent <<DTO>> {
    - paymentId: UUID
    - type: String
    - occurredAt: DateTime
  }
  class PaymentEventPublisher <<Subject>> {
    + subscribe(o: PaymentObserver): void
    + unsubscribe(o: PaymentObserver): void
    + publish(e: PaymentEvent): void
  }
  class NotificationService <<service>> {
    - maxRetries: int = 3
    + onPaymentEvent(e: PaymentEvent): void
    + notify(a: Account, templateCode: String): void
    + retry(n: Notification): void
  }
  interface NotificationChannel {
    + send(n: Notification): boolean
  }
  class SmsChannel
  class EmailChannel
  class PushChannel
  class Notification {
    - id: UUID
    - channel: NotificationChannelType
    - recipient: String
    - body: String
    - status: NotificationStatus
    - attempts: int
    - lastAttemptAt: DateTime
    + markSent(): void
    + markFailedAttempt(): void
    + markUndelivered(): void
  }
  class MessageTemplate {
    - code: String
    - channel: NotificationChannelType
    - body: String
    + render(params: Map): String
  }
}

note top of PaymentEventPublisher
  <<pattern>> Observer
  Decouples payment lifecycle events
  from notification delivery.
end note

PaymentObserver <|.. NotificationService
PaymentEventPublisher "1" o-- "0..*" PaymentObserver : notifies
PaymentEventPublisher ..> PaymentEvent : publishes
NotificationChannel <|.. SmsChannel
NotificationChannel <|.. EmailChannel
NotificationChannel <|.. PushChannel
NotificationService ..> NotificationChannel : dispatches via
NotificationService ..> MessageTemplate : renders
NotificationService ..> Notification : manages
Notification "0..*" --> "1" Account : sent to
PaymentOrchestrator ..> PaymentEventPublisher : uses

package "Fraud Checks" as FraudChecks {
  interface FraudRule {
    + setNext(r: FraudRule): FraudRule
    + check(ctx: FraudContext): FraudResult
  }
  abstract class AbstractFraudRule {
    # next: FraudRule
    + setNext(r: FraudRule): FraudRule
    + check(ctx: FraudContext): FraudResult
    # evaluate(ctx: FraudContext): FraudResult
  }
  class AmountLimitRule {
    - min: Money
    - max: Money
  }
  class DailyLimitRule {
    - basicLimit: Money
    - verifiedLimit: Money
  }
  class VelocityRule {
    - maxPayments: int = 5
    - windowSec: int = 60
    - blockMinutes: int = 10
  }
  class BlockedAccountRule
  class FraudContext <<DTO>> {
    - customer: Customer
    - amount: Money
    - now: DateTime
  }
  class FraudResult <<DTO>> {
    - passed: boolean
    - reason: String
  }
  class FraudCheckService <<service>> {
    + runChain(ctx: FraudContext): FraudResult
  }
}

note top of FraudRule
  <<pattern>> Chain of Responsibility
  Passes FraudContext sequentially through
  linked validation rules.
end note

FraudRule <|.. AbstractFraudRule
AbstractFraudRule <|-- AmountLimitRule
AbstractFraudRule <|-- DailyLimitRule
AbstractFraudRule <|-- VelocityRule
AbstractFraudRule <|-- BlockedAccountRule
AbstractFraudRule "1" --> "0..1" FraudRule : next
FraudCheckService "1" --> "1" FraudRule : chain head
FraudCheckService ..> FraudContext : evaluates
FraudCheckService ..> FraudResult : returns
PaymentOrchestrator ..> FraudCheckService : uses

package "Reconciliation" as Reconciliation {
  class SettlementFile {
    - id: UUID
    - fileName: String
    - settlementDate: Date
    - importedAt: DateTime
  }
  class SettlementRecord {
    - billerReference: String
    - paymentReference: String
    - amount: Money
    - status: String
  }
  class ReconciliationReport {
    - id: UUID
    - runDate: Date
    - totalChecked: int
    - totalDifferences: int
  }
  class ReconciliationDifference {
    - id: UUID
    - type: DifferenceType
    - paylinkStatus: String
    - billerStatus: String
    - review: ReviewStatus
  }
  class ReconciliationService <<service>> {
    + importFile(f: File): SettlementFile
    + reconcile(f: SettlementFile): ReconciliationReport
    + generateReport(date: Date): ReconciliationReport
  }
}

SettlementFile "1" *-- "0..*" SettlementRecord : contains
ReconciliationReport "1" *-- "0..*" ReconciliationDifference : reports
ReconciliationDifference "0..*" --> "0..1" PaymentProcessing.Payment : references
ReconciliationService ..> SettlementFile : imports
ReconciliationService ..> ReconciliationReport : generates

package "Cross-cutting" as CrossCutting {
  class AuditLog {
    - id: UUID
    - actorId: UUID
    - action: String
    - entityType: String
    - entityId: String
    - reason: String
    - details: String
    - at: DateTime
  }
  class AuditService <<service>> {
    + record(actor: UUID, action: String, entity: String, reason: String): void
  }
  class ConfigService <<service>> {
    + getLimit(key: String): Money
    + getFeeRule(serviceId: UUID): FeeRule
    + update(key: String, value: String): void
  }
}

AuditService "1" --> "0..*" AuditLog : writes
@enduml
```
Constraints: Do not make over steps and do not use functions not in the class diagram

output:
only the steps of making the (refund a failed payment)
~~~~

<a id="d-7"></a>

### D-7: Design: Sequence Diagram, Refund a Failed Payment (Mermaid code)

~~~~text
Context: PayLink, use case: Refund a Failed Payment.

Participants:
PaymentOrchestrator, Payment, BillerResult, RefundService, Refund, WalletService, Hold, Wallet, Customer.

Task: Write a Mermaid sequenceDiagram describing the complete process of refunding a failed payment after the biller refuses the payment.
1. The biller returns REFUSED, or a later query or callback on an UNKNOWN payment returns a refusal. PaymentOrchestrator.handleBillerResult(p, r) receives the result.
2. PaymentOrchestrator calls Payment.billerRefused(). The state changes from SENT_TO_BILLER (or UNKNOWN) to FAILED.
3. PaymentOrchestrator calls RefundService.refundFailedPayment(p). This runs only when the payment status is FAILED. A payment in UNKNOWN is never refunded.
4. RefundService calls WalletService.release(h) on the payment's Hold. The Hold changes from ACTIVE to RELEASED. The amount moves from the held balance back to the available balance, and the matching RELEASE ledger entries are created.
5. RefundService calls Payment.holdReleased(). The state changes from FAILED to REFUNDED, which is final. This happens only after the hold is released.
6. PaymentOrchestrator calls AuditService.record(actor, action, entity, reason) to log the money movement.
7. PaymentOrchestrator calls PaymentEventPublisher.publish(e), which calls NotificationService.onPaymentEvent(e).
8. NotificationService calls SmsChannel.send(n) and PushChannel.send(n). On failure it calls retry(n) up to 3 times and updates the status with markSent(), markFailedAttempt() or markUndelivered().
9. PaymentOrchestrator calls IdempotencyService.save(r), then returns "Payment refused, funds refunded" to the customer.
- A payment must reach the FAILED state before its held funds can be released through this failed-payment refund process.
- A payment in UNKNOWN must NEVER be refunded automatically.
- An UNKNOWN payment must first receive a confirmed refusal from the biller through a callback, retry, or reconciliation result.
- Only after the payment transitions from UNKNOWN to FAILED can the failed-payment refund process begin.
- The payment transitions from FAILED to REFUNDED only after the hold has been successfully released.
- Every balance change must have a corresponding ledger entry.
- The refund must return the original held amount to the customer's available wallet balance.
- Do not confuse this process with a customer-requested refund of a completed payment (RefundService.requestRefund(p, reason)), which is a separate use case requiring staff approval.
1. Use ONLY methods that actually exist in the supplied PlantUML class diagram.

Do not invent methods, even if they seem logically necessary.

Use the following exact method names and signatures:
Class	Allowed methods
PaymentOrchestrator	pay(req), inquire(serviceId, ref), handleBillerResult(p, r), handleCallback(ref, r)
Payment	changeState(s), fraudPassed(), fraudFailed(), requestSent(), billerConfirmed(), billerRefused(), timeout(), holdReleased()
RefundService	requestRefund(p, reason), approve(r, staff), refundFailedPayment(p)
WalletService	createWallet(owner), topUp(w, amt, src), hold(w, amt, p), release(h), capture(h), credit(w, amt, reason), getHistory(w)
Wallet	getAvailableBalance(), getHeldBalance()
Hold	No declared methods
Refund	No declared methods
Customer	isBlocked(now)
2. Important restrictions:
- Do not use Refund.create() because it does not exist.
- Do not use Refund.complete() because it does not exist.
- Do not use Refund.updateStatus() because it does not exist.
- Do not use Hold.release() because it does not exist.
- Do not use Wallet.addBalance() or Wallet.refund() because they do not exist.
- Do not use WalletService.refund() because it does not exist.
- Do not use Payment.refund() because it does not exist.
- Do not invent a method for updating the Refund status to DONE.
- Do not represent attributes, constructors, or enum values as method calls.
- Object creation and internal attribute updates can be represented as internal actions or notes, not as invented method calls.
- Use RefundService.refundFailedPayment(p) as the main entry point for this use case.
3. Diagram notation:
- Use Mermaid sequenceDiagram syntax.
- Use alt / else / end for important alternative scenarios.
- Use dashed arrows (-->>) for responses and return messages.
- Use solid arrows (->>) for method calls.
- Show self-messages when an object calls one of its own declared methods.
- Use Note over to explain important business rules.
- Explicitly show the payment lifecycle transitions:
SENT_TO_BILLER → FAILED → REFUNDED.
- Explicitly show the Hold lifecycle transition:
ACTIVE → RELEASED.
- Explicitly show the Refund status transition:
REQUESTED / APPROVED → DONE only if the class diagram supports the relevant initial refund state.
- Show that the wallet balance is updated through ledger entries, not through direct balance modification.
- Include the failed release scenario.
- Keep the diagram readable and avoid unnecessary complexity.
- Do not include unrelated payment processing, notifications, or night reconciliation steps.
4. Class diagram is the single source of truth.

If an operation is missing from the class diagram, do not invent it. Represent the behavior as an internal action or note instead.

In particular, the Refund class has no declared methods, so its status update must be represented as an internal action performed by RefundService, not as a method call.
Generate ONLY the Mermaid sequence diagram code, inside one code block.

Save the generated output in a Markdown file named:

sequenceDiagramRefund_Failed_Payment.md
~~~~