```mermaid
erDiagram
    User {
        UUID user_id PK
        VARCHAR name
        VARCHAR phone
        VARCHAR email
        DATETIME created_at
    }

    Customer {
        UUID customer_id PK, FK
        VARCHAR verification_level
        VARCHAR status
        DATETIME blocked_until
    }

    Agent {
        UUID agent_id PK, FK
        VARCHAR agent_code
        VARCHAR terminal_id
    }

    Staff {
        UUID staff_id PK, FK
        VARCHAR role
    }

    Wallet {
        UUID wallet_id PK
        UUID user_id FK
        CHAR currency
    }

    LedgerEntry {
        UUID entry_id PK
        UUID wallet_id FK
        UUID payment_id FK "nullable"
        VARCHAR type
        VARCHAR bucket
        DECIMAL amount
        VARCHAR reason
        DATETIME created_at
    }

    Hold {
        UUID hold_id PK
        UUID wallet_id FK
        UUID payment_id FK
        DECIMAL amount
        VARCHAR status
        DATETIME created_at
    }

    TopUp {
        UUID topup_id PK
        UUID wallet_id FK
        DECIMAL amount
        VARCHAR source
        DATETIME created_at
    }

    Biller {
        UUID biller_id PK
        VARCHAR code
        VARCHAR name
        VARCHAR category
        VARCHAR protocol
        BOOLEAN active
    }

    BillerService {
        UUID service_id PK
        UUID biller_id FK
        VARCHAR name
        DECIMAL min_amount
        DECIMAL max_amount
    }

    Payment {
        UUID payment_id PK
        VARCHAR reference
        UUID customer_id FK
        UUID agent_id FK "nullable"
        UUID service_id FK
        UUID wallet_id FK
        VARCHAR biller_code
        VARCHAR biller_account_ref
        DECIMAL amount
        DECIMAL fee
        DECIMAL total
        VARCHAR status
        VARCHAR failure_reason
        DATETIME created_at
        DATETIME updated_at
    }

    PaymentTransition {
        UUID transition_id PK
        UUID payment_id FK
        VARCHAR from_status
        VARCHAR to_status
        VARCHAR event
        DATETIME at
    }

    IdempotencyRecord {
        UUID idempotency_id PK
        VARCHAR key UK
        VARCHAR request_hash
        UUID payment_id FK
        JSON response_snapshot
        DATETIME created_at
    }

    UnknownPaymentRetry {
        UUID retry_id PK
        UUID payment_id FK, UK
        INTEGER attempts
        DATETIME next_attempt_at
        BOOLEAN exhausted
    }

    Refund {
        UUID refund_id PK
        UUID payment_id FK
        DECIMAL amount
        VARCHAR reason
        VARCHAR status
        DATETIME requested_at
        UUID approved_by FK "nullable"
    }

    CallbackLog {
        UUID callback_id PK
        VARCHAR biller_reference
        JSON payload
        DATETIME received_at
        BOOLEAN duplicate
    }

    FeeRule {
        UUID fee_rule_id PK
        UUID service_id FK
        VARCHAR strategy_type
        JSON parameters
        BOOLEAN active
    }

    Promotion {
        UUID promotion_id PK
        UUID biller_id FK
        DATETIME start_date
        DATETIME end_date
        BOOLEAN active
    }

    Commission {
        UUID commission_id PK
        UUID payment_id FK
        UUID agent_id FK
        DECIMAL amount
        DATETIME created_at
    }

    Notification {
        UUID notification_id PK
        UUID account_id FK
        UUID payment_id FK
        VARCHAR channel
        VARCHAR recipient
        TEXT body
        VARCHAR status
        INTEGER attempts
        DATETIME last_attempt_at
    }

    AuditLog {
        UUID audit_id PK
        UUID actor_id FK
        VARCHAR action
        VARCHAR entity_type
        UUID entity_id
        VARCHAR reason
        TEXT details
        DATETIME created_at
    }

    SettlementFile {
        UUID file_id PK
        VARCHAR file_name
        DATE settlement_date
        DATETIME imported_at
    }

    SettlementRecord {
        UUID record_id PK
        UUID file_id FK
        VARCHAR biller_reference
        VARCHAR payment_reference
        DECIMAL amount
        VARCHAR status
        DATE settlement_date
    }

    ReconciliationReport {
        UUID report_id PK
        DATETIME run_date
        INTEGER total_checked
        INTEGER total_differences
    }

    ReconciliationDifference {
        UUID difference_id PK
        UUID report_id FK
        UUID payment_id FK "nullable"
        VARCHAR type
        VARCHAR paylink_status
        VARCHAR biller_status
        VARCHAR review_status
    }

    User ||--o| Customer : "ISA"
    User ||--o| Agent : "ISA"
    User ||--o| Staff : "ISA"

    Customer ||--o| Wallet : "owns"
    Agent ||--o| Wallet : "owns"
    Wallet ||--o{ LedgerEntry : "records"
    Wallet ||--o{ Hold : "places"
    Wallet ||--o{ TopUp : "receives"

    Biller ||--|{ BillerService : "offers"

    Customer ||--o{ Payment : "makes"
    Agent o|--o{ Payment : "processes"
    BillerService ||--o{ Payment : "receives payment for"
    Payment ||--|{ PaymentTransition : "has history"
    Payment o|--o{ LedgerEntry : "generates"
    Payment ||--o| Hold : "reserves funds through"
    Payment ||--o| IdempotencyRecord : "is identified by"
    Payment ||--o| UnknownPaymentRetry : "schedules Unknown queries"
    Payment ||--o{ Refund : "has refund requests"
    Wallet ||--o{ Payment : "funds"
    Payment ||--o| Commission : "generates"
    Payment ||--o{ Notification : "triggers"
    Payment o|--o{ ReconciliationDifference : "has differences"

    BillerService ||--o{ FeeRule : "has fee rules"
    Biller ||--o{ Promotion : "offers"
    Agent ||--o{ Commission : "earns"

    Staff o|--o{ Refund : "approves"
    Customer ||--o{ Notification : "receives"
    User ||--o{ AuditLog : "performs actions recorded in"

    SettlementFile ||--o{ SettlementRecord : "contains"
    ReconciliationReport ||--o{ ReconciliationDifference : "reports"
