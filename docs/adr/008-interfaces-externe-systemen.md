# ADR 008: Interfaces voor mail, auditlog en betalingen

- **Datum:** 2026-12-15
- **Status:** voorgesteld
- **Auteurs:** Manuel Bormans

## Context

`ReservationService` maakte zijn externe afhankelijkheden zelf aan met `new`:
`new SmtpMailer("smtp.campus.local")` (6 keer), `new FileAuditLogger()`
(6 keer) en `new LegacyPayGateway()` (3 keer). ADR 001 liet deze klassen
bewust buiten beschouwing.

Dat gaf drie problemen:

- De service hing rechtstreeks af van infrastructuurklassen. Een andere
  mailer of betaalprovider vereiste aanpassingen in de service zelf.
- De service was niet te testen zonder echte bestanden (`audit.log`,
  `mail-out/`) en zonder de PayLink-client, die 150 ms wacht en in 3 % van de
  gevallen een `TimeoutException` gooit. Betalen was dus niet te testen.
- De details van PayLink zaten verspreid over `Pay`, `Cancel` en `Return`:
  integer-resultaatcodes, de `LastError`-property, bedragen als string in
  centen en de omzetting `((int)(bedrag * 100)).ToString(...)` die drie keer
  herhaald werd.

`LegacyPayGateway` wordt door de betaalprovider geleverd en mag niet
aangepast worden.

## Overwogen opties

1. **Status quo: `new` in de service houden.**
   - Voordelen: geen werk.
   - Nadelen: niet testbaar, PayLink-details blijven verspreid.
2. **De concrete klassen in de DI-container registreren en injecteren.**
   - Voordelen: geen `new` meer in de service.
   - Nadelen: de service hangt nog steeds af van concrete
     infrastructuurklassen. Testen kan alleen via overerving (`virtual`), en
     `LegacyPayGateway` mogen we niet aanpassen om dat mogelijk te maken.
3. **Interfaces in de applicatielaag, implementaties in `Infrastructure`,
   met een adapter rond `LegacyPayGateway`.**
   - Voordelen: de service kent alleen abstracties (Dependency Inversion);
     fakes in tests; PayLink-details op één plaats.
   - Nadelen: een paar extra bestanden en een extra laag rond PayLink.

## Beslissing

We kiezen optie 3.

- `IMailer`, `IAuditLogger` en `IPaymentGateway` staan in
  `Services/Abstractions`. De applicatielaag bepaalt wat ze nodig heeft; de
  infrastructuur implementeert dat.
- `SmtpMailer` implementeert `IMailer`, `FileAuditLogger` implementeert
  `IAuditLogger`.
- `LegacyPayGatewayWrapper` is een **adapter** rond `LegacyPayGateway`. Die
  vertaalt de resultaatcodes en `LastError` naar een `PaymentResult` met een
  `PaymentStatus`, rekent bedragen om naar centen en vangt de
  `TimeoutException` op als `PaymentStatus.Unavailable`. Omdat
  `LegacyPayGateway` het resultaat van de laatste aanroep in instance-state
  bewaart, maakt de adapter per aanroep een nieuwe instantie.
- `ReservationService` krijgt de drie interfaces via constructor injection.
  De foutmeldingen naar de gebruiker blijven dezelfde.

Registraties in `Program.cs`:

| Registratie | Lifetime | Reden |
| --- | --- | --- |
| `IMailer` → `SmtpMailer` | Singleton | Geen state; maakt per mail een `SmtpClient`. |
| `IAuditLogger` → `FileAuditLogger` | Singleton | Geen state. |
| `IPaymentGateway` → `LegacyPayGatewayWrapper` | Singleton | Geen gedeelde state; per aanroep een nieuwe `LegacyPayGateway`. |

## Gevolgen

- `ReservationService` is te testen met fakes (`TestDoubles.cs`). Er zijn
  tests bijgekomen voor betalen (geslaagd, geweigerd, provider onbereikbaar),
  en de bestaande test schrijft geen `audit.log` of mails meer weg.
- Een andere betaalprovider of mailer vraagt alleen een nieuwe
  implementatie en een andere registratie in `Program.cs`.
- Bedragen worden nu afgerond naar centen in plaats van afgekapt. Omdat
  prijzen al op 2 decimalen afgerond zijn, verandert het verstuurde bedrag in
  de praktijk niet.
- `SmtpMailer.Send` is niet langer `virtual`; tests gebruiken een fake
  `IMailer` in plaats van een subklasse.
- De SMTP-host en de merchant-id worden nog met de hand meegegeven in
  `Program.cs`, en `SmtpMailer`, `FileAuditLogger` en `PriceCalculator`
  lezen nog `AppConfig.Instance`. De overstap naar `IOptions<T>` komt in een
  aparte ADR.

## Gerelateerd

- [ADR 001: dependency injection](001-dependency-injection.md)
- [IPaymentGateway.cs](../../API/src/CampusBook.Api/Services/Abstractions/IPaymentGateway.cs)
- [LegacyPayGatewayWrapper.cs](../../API/src/CampusBook.Api/Infrastructure/LegacyPayGatewayWrapper.cs)
- [Program.cs](../../API/src/CampusBook.Api/Program.cs)
