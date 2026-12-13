# Person 1 design-pattern contribution (review draft)

## Repository Pattern

**Problem:** Accounts and wallet operations require repeated queries, and the payment workflow should not depend on EF Core query details or PostgreSQL table names. A single shared context must still support atomic account creation and wallet writes.

**Before (illustrative alternative, not a claim that this was committed):**

```csharp
var wallet = await db.Wallets.FirstOrDefaultAsync(w => w.Id == walletId);
var entries = await db.LedgerEntries.Where(e => e.WalletId == walletId).ToListAsync();
```

**AI refactoring prompt (reconstructed, not verbatim):** Act as a .NET backend mentor. Given the PayLink modular monolith with a PostgreSQL ledger, propose simple account/wallet repository interfaces and EF Core implementations. Keep balance calculation ledger-derived and preserve atomicity. Explain code and tests step by step.

**Answer summary:** `IAccountRepository`, `IWalletRepository`, `AccountRepository`, `WalletRepository`, scoped DI, and one aggregate query returning both available and held balances.

**Critique:** A repository should not call SaveChanges per row. A generic CRUD repository would expose ledger updates/deletes and hide important transaction semantics. A simple existence check alone is insufficient for concurrent idempotency. The initial repository therefore needs the wallet row lock and unique constraints in addition to the service transaction. The service still depends on EF Core's context for transactions, so this is not full persistence independence.

**Final code locations:** `Features/AccountsWallet/Interfaces/IAccountRepository.cs`, `IWalletRepository.cs`, `Repositories/AccountRepository.cs`, `WalletRepository.cs`, `Services/WalletService.cs` and `Infrastructure/Persistence/PayLinkDbContext.cs`.

## Money Value Object (supporting design pattern)

**Problem:** Represent exact monetary values without floating point arithmetic or arbitrary currencies.

**Before (illustrative):** `double balance = 1000.0 - 352.50;` is a poor representation of exact ledger money.

**AI prompt (reconstructed):** Provide a small immutable C# Money value object using decimal, EGP only, two-decimal rounding and tests. Keep persistence compatible with PostgreSQL.

**Answer summary:** A record containing Amount/Currency with Add, Subtract, Multiply, CompareTo and validation.

**Critique:** Rounding at the boundary is distinct from silently accepting invalid transaction amounts. WalletService rejects amounts with more than two decimal places; persisted ledger entries use decimal rather than a mapped Money type. Do not claim that every service operation uses the Money object. Person 4 should coordinate fee-rounding behavior.

**Final code:** `Features/AccountsWallet/ValueObjects/Money.cs` and `tests/PayLink.Tests/AccountsWallet/MoneyTests.cs`.

| Pattern | Folder | Evidence |
|---|---|---|
| Repository | AccountsWallet/Interfaces and Repositories | Aggregate balance query and explicit lock primitive |
| Value Object | AccountsWallet/ValueObjects | Immutable Money and unit tests |

The project requires five patterns across the team. Confirm whether the instructor counts Value Object among the five; the Repository Pattern is the primary Person 1 contribution. Add actual code excerpts, actual prompts and reviewer verdicts where the report requires them. Do not describe illustrative before-code as real commit history.
