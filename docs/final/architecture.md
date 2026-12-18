# PayLink architecture

## 1. Implemented architecture (current repository)

**Style:** Layered modular monolith. All features run in one ASP.NET Core .NET 10 process. Docker Compose starts three containers: API, PostgreSQL 16, and the mock-biller application. Diagram shows logical components; feature controllers and models are organized by module rather than deployed as separate services.

```mermaid
flowchart TB
    CLIENT["Customers · Agents · Admin / Support<br/>HTTP client or Swagger"]
    subgraph COMPOSE["Docker Compose — local deployment"]
        direction TB
        subgraph API["PayLink.Api — ASP.NET Core .NET 10 (:8080)"]
            direction TB
            CTRL["Presentation layer<br/>Feature controllers, DTOs, JSON, OpenAPI<br/>Authentication, authorization, rate limiting"]
            subgraph DOMAIN["Application / domain layer"]
                direction LR
                A["Accounts & Wallet<br/>AccountService · WalletService<br/>Wallet, holds, ledger, top-ups, audit"]
                C["Biller Catalog<br/>BillerCatalogService"]
                P["Payment Processing<br/>PaymentOrchestrator · FraudCheckService<br/>RefundService · UnknownPaymentRetryWorker"]
                F["Fees & Commissions<br/>FeeCalculator · CommissionService<br/>Fee strategies · Completion handler"]
                I["Biller Integration<br/>IBillerAdapterFactory<br/>ElectroCo · AquaCo · TopUpNet adapters"]
                E["InProcessEventBus<br/>IEventBus · awaited handlers"]
                N["Notifications<br/>Completion / refund handlers<br/>Logging SMS, email, push channels"]
                R["Reconciliation<br/>SettlementIngestionService<br/>ReconciliationService · report / differences"]
                P -->|"IAccountService / IWalletService"| A
                P -->|"IBillerCatalog"| C
                P -->|"IFeeCalculator"| F
                P -->|"IBillerAdapterFactory"| I
                P -.->|"Completed / Refunded events"| E
                E -.->|"Completed"| F
                E -.->|"Completed / Refunded"| N
                F -->|"IWalletService: commission credit"| A
                R -->|"Confirmed settlement resolves Unknown"| P
            end
            DATA["Persistence layer<br/>Feature repositories or direct DbContext access<br/>EF Core / Npgsql · PayLinkDbContext · migrations"]
            CTRL --> A & C & P & F & R
            A & C & P & F & N & R --> DATA
        end
        subgraph MOCK["PayLink.MockBillers (:8081)"]
            EC["ElectroCo<br/>REST / JSON"]
            AC["AquaCo<br/>XML over HTTP"]
            TN["TopUpNet<br/>REST / JSON, async callback"]
        end
        DB[("PostgreSQL 16<br/>Shared relational database")]
        DATA -->|"SQL"| DB
        I -->|"HTTP · v2 mapping and signing inside adapter"| EC
        I -->|"HTTP"| AC
        I -->|"HTTP"| TN
        TN -.->|"Callback to API controller"| CTRL
    end
    CLIENT -->|"HTTP / JSON"| CTRL
    classDef blue fill:#eaf3fc,stroke:#175d9b,color:#142638;
    classDef teal fill:#e9f7f5,stroke:#087f80,color:#142638;
    classDef purple fill:#f5f0fa,stroke:#7553a2,color:#142638;
    classDef orange fill:#fff6e9,stroke:#b96a1a,color:#142638;
    class P,C,R,CTRL,DATA blue;
    class A,DB teal;
    class E,F,N purple;
    class I,EC,AC,TN orange;
```

Solid arrows denote direct service calls or persistence access. Dotted arrows denote events or asynchronous callbacks. The API routes requests to their corresponding feature; dependencies use public service interfaces where available. The existing notification channels log messages rather than connecting to a real provider. The existing reconciliation controller receives normalized records and invokes reconciliation directly. One shared DbContext is used by multiple features; not all database access is behind a repository.

## 2. Proposed Phase 2 event-driven evolution

The assignment (sections 3.4 and 4) requires an explicit event-driven or service-based evolution of **both** notifications and reconciliation. Notification and commission handlers already use the in-process event bus. The following adds a settlement-imported event and a corresponding handler; those additions are **proposed**, not present in the current ZIP.

```mermaid
flowchart TB
    subgraph API["PayLink.Api — same modular monolith"]
        P["Payment Processing<br/>Commit payment / wallet change"]
        S["Settlement Ingestion (extension)<br/>Validate, normalize and persist CSV"]
        BUS["IEventBus<br/>InProcessEventBus (existing)<br/>Awaited handlers; not a durable broker"]
        N["Notifications<br/>Existing completion / refund handlers"]
        F["Fees & Commissions<br/>Existing completion handler<br/>Credit via IWalletService"]
        R["Reconciliation (extension)<br/>New SettlementImportedHandler<br/>Call existing ReconciliationService"]
        P -.->|"PaymentCompletedEvent / PaymentRefundedEvent"| BUS
        S -.->|"SettlementImportedEvent — proposed"| BUS
        BUS -.->|"Completed / Refunded"| N
        BUS -.->|"Completed"| F
        BUS -.->|"SettlementImportedEvent — proposed"| R
    end
    DB[("Shared PostgreSQL database / EF Core")]
    N --> DB
    F --> DB
    R --> DB
    classDef blue fill:#eaf3fc,stroke:#175d9b,color:#142638;
    classDef purple fill:#f5f0fa,stroke:#7553a2,color:#142638;
    classDef proposed fill:#fff6e9,stroke:#b96a1a,stroke-dasharray:5 4,color:#142638;
    classDef teal fill:#e9f7f5,stroke:#087f80,color:#142638;
    class P blue;
    class BUS,N,F purple;
    class S,R proposed;
    class DB teal;
    linkStyle 1,4 stroke:#b96a1a,stroke-width:2px;
```

### Implementation note

Publish the new event only after the settlement batch is persisted, carry its batch identifier (and appropriate actor context), and let the handler load normalized records and invoke the existing reconciliation service. Handle duplicate events and test failures. The current in-process event bus awaits subscribers and is not a durable broker; a durable outbox plus broker is an alternative if reliable asynchronous delivery is required. This is a design proposal, not evidence that it has already been implemented.

**Evidence:** Repository `Program.cs`, `docker-compose.yml`, `Features/`, `Integrations/`, `Infrastructure/Messaging/`, `Infrastructure/Persistence/`; PayLink Year Work Project - Student Brief, §3.4 and Phase 2 §4.
