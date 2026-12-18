# Person 3 design-pattern contribution

## Adapter Pattern

**Problem:** ElectroCo uses REST/JSON, AquaCo uses XML-over-HTTP and TopUpNet uses asynchronous JSON callbacks. Payment workflow code must not contain provider-specific HTTP or serialization logic.

**Before (illustrative alternative, not a claim about committed code):**

```csharp
if (billerCode == "ELECTROCO")
    await http.PostAsJsonAsync(electroUrl, request);
else if (billerCode == "AQUACO")
    await http.PostAsync(aquaUrl, xmlContent);
else if (billerCode == "TOPUPNET")
    await http.PostAsJsonAsync(topUpUrl, request);
```

**AI refactoring prompt (summary):** Keep a stable `IBillerAdapter` contract and implement one adapter per provider. Keep provider DTOs, endpoint paths, response parsing and version mapping inside the relevant adapter. Use `decimal` for domain amounts and return a common result.

**Answer applied:** `ElectroCoAdapter`, `AquaCoAdapter` and `TopUpNetAdapter` implement the supplied `IBillerAdapter`; `BillerAdapterFactory` resolves a biller code to the correct adapter.

**Critique:** A generic adapter that accepts arbitrary dictionaries would weaken compile-time contracts. Retrying every POST without a provider idempotency guarantee can duplicate a payment. The implementation therefore retries only transient HTTP errors in a bounded manner; the payment reference is stable across retries, and the payment workflow still owns idempotency and Unknown handling. Provider response formats remain private to each adapter.

**Final code:** `Integrations/Billers/{ElectroCo,AquaCo,TopUpNet}` and `Integrations/Billers/BillerAdapterFactory.cs`.

## Factory Pattern

**Problem:** The payment workflow needs the correct adapter without knowing which concrete class or provider URL to instantiate.

**Before (illustrative):**

```csharp
var adapter = billerCode switch
{
    "ELECTROCO" => new ElectroCoAdapter(...),
    "AQUACO" => new AquaCoAdapter(...),
    _ => throw new NotSupportedException()
};
```

**AI prompt (summary):** Replace construction branches in callers with a small factory using ASP.NET Core dependency injection. Unknown biller codes should fail clearly; do not instantiate adapters manually.

**Answer applied:** `BillerAdapterFactory` resolves registered typed clients from DI and throws `KeyNotFoundException` for an unconfigured biller.

**Critique:** Reflection-based assembly scanning and dynamic plugin loading would add complexity not needed for three integrations. A small explicit mapping is easier to review. A new biller requires one adapter, its DI registration, and one factory mapping; the payment workflow contract stays unchanged.

**Final code:** `Integrations/Billers/BillerAdapterFactory.cs` and `Program.cs`.

## ElectroCo API v2 isolation

The v2 request mapper converts EGP to piasters using `decimal` multiplication and a checked integer conversion. HMAC-SHA256 signing is also isolated in `ElectroCoV2Mapper`/`ElectroCoAdapter`. Person 2 continues to send the same `BillerPaymentCommand` in EGP and receives the same `BillerPaymentResult`. No AccountsWallet or Payment workflow files are changed by the v2 mapping.
