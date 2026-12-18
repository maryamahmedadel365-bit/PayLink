# Design-pattern evidence register

The existing module pattern notes are useful handoffs, but this register
consolidates five patterns for the final submission. “Before” examples are
illustrative alternatives, not claims about committed history. Prompts are
reconstructed summaries where the exact historical transcript is unavailable.

## 1. Repository pattern

- **Problem:** Keep account and wallet queries/locking out of payment callers.
- **Before:** Call `db.Wallets` and `db.LedgerEntries` directly from every
  workflow.
- **Prompt/answer:** Propose small EF Core account/wallet repositories while
  preserving ledger-derived balances and transaction boundaries. The answer
  produced `IAccountRepository`, `IWalletRepository`, and implementations.
- **Critique:** A generic CRUD repository would hide monetary transaction
  semantics; the final design keeps explicit lock and transaction operations.
- **Final mapping:** `Features/AccountsWallet/Repositories/`,
  `Features/AccountsWallet/Interfaces/`, `WalletService`.

## 2. Value Object pattern

- **Problem:** Represent EGP amounts without floating-point arithmetic.
- **Before:** Use `double` for balances and fee calculations.
- **Prompt/answer:** Design an immutable decimal-based EGP `Money` value object
  with validation, arithmetic and tests.
- **Critique:** Persistence still uses decimal columns and service boundaries
  validate scale; the project does not claim every operation is converted to
  the value object.
- **Final mapping:** `Features/AccountsWallet/ValueObjects/Money.cs` and
  `MoneyTests.cs`.

## 3. Adapter pattern

- **Problem:** ElectroCo, AquaCo and TopUpNet use different protocols and
  response formats.
- **Before:** Put provider URL and serialization branches in payment workflow
  code.
- **Prompt/answer:** Keep a stable `IBillerAdapter`, one provider adapter per
  biller, and a common result. The final code isolates HTTP and protocol DTOs.
- **Critique:** A dictionary-based generic adapter would remove compile-time
  safety; retries remain bounded and use the stable payment reference.
- **Final mapping:** `Integrations/Billers/{ElectroCo,AquaCo,TopUpNet}` and
  `IBillerAdapter`.

## 4. Factory pattern

- **Problem:** Resolve the correct biller adapter without constructing it in
  payment orchestration.
- **Before:** A switch in the payment service creates each concrete adapter.
- **Prompt/answer:** Use dependency injection and a small explicit factory with
  a clear error for an unknown biller.
- **Critique:** Reflection scanning would add complexity without benefit for
  the mandatory three billers.
- **Final mapping:** `Integrations/Billers/BillerAdapterFactory.cs` and its DI
  registration in `Program.cs`.

## 5. Strategy pattern

- **Problem:** Fee rules differ by service category and may change at runtime.
- **Before:** A single conditional block selects fixed, percentage and tiered
  fee calculations.
- **Prompt/answer:** Represent each fee algorithm as an `IFeeStrategy` and let
  `FeeCalculator` select the applicable strategy.
- **Critique:** Strategy selection must remain deterministic and validate the
  resulting decimal amount; runtime settings update the configured rules but
  do not allow arbitrary code execution.
- **Final mapping:** `Features/FeesCommissions/Strategies/`,
  `FeeCalculator.cs`, `FeeCalculatorTests.cs`.

## Review conclusion

The five patterns are present in production code and have focused tests or
contract tests. The pattern write-up still needs the team's final screenshots
or exact transcript attachments if the instructor requires them as separate
submission artifacts.
