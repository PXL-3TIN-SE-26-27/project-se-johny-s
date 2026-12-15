# ADR 009: Options pattern voor de bedrijfsparameters

- **Datum:** 2026-12-15
- **Status:** voorgesteld
- **Auteurs:** Manuel Bormans

## Context

De bedrijfsparameters in `campus.config.json` werden gelezen via
`AppConfig.Instance`, een zelfgeschreven statische singleton. Die werd
rechtstreeks gebruikt in `PriceCalculator`, `ReservationService`,
`SmtpMailer` en `FileAuditLogger`, en in `Program.cs` voor de merchant-id.

Dat gaf deze problemen:

- **Verborgen afhankelijkheid.** Uit de constructor van een klasse was niet
  af te lezen dat ze configuratie nodig had. Dat is het service-locator-
  patroon dat ADR 001 afwijst.
- **Gedeelde, wijzigbare state in tests.** De prijstests pasten
  `AppConfig.Instance` aan om een campagne te testen, en moesten daarom een
  `lock` en een `ResetCampaignConfig()` gebruiken om elkaar niet te storen.
- **Fouten werden verzwegen.** `AppConfig.Load()` ving elke fout op en viel
  stil terug op standaardwaarden. Een typfout in het bestand gaf dus geen
  foutmelding, maar wel andere prijzen.
- **Eén klasse voor alles.** Mail, audit, betalingen, prijzen en
  reservatieregels zaten in één object; elke klasse kreeg toegang tot alle
  instellingen.
- De SMTP-host stond hard gecodeerd in `Program.cs`.

## Overwogen opties

1. **`AppConfig` behouden, maar als singleton injecteren.**
   - Voordelen: kleine wijziging, afhankelijkheid zichtbaar in de constructor.
   - Nadelen: nog steeds één klasse voor alles, eigen laadcode, geen
     validatie en geen overrides via omgevingsvariabelen.
2. **`IConfiguration` rechtstreeks injecteren.**
   - Voordelen: geen extra klassen.
   - Nadelen: sleutels als strings verspreid over de code, geen types, geen
     validatie; moeilijk te testen.
3. **Options pattern (`IOptions<T>`) met een klasse per onderwerp.**
   - Voordelen: frameworkconventie, sterk getypeerd, elke klasse krijgt alleen
     wat ze nodig heeft, validatie bij het opstarten, overrides via
     omgevingsvariabelen, eenvoudig te testen met `Options.Create(...)`.
   - Nadelen: een paar kleine extra klassen; de structuur van
     `campus.config.json` verandert.

## Beslissing

We kiezen optie 3. `AppConfig` is verwijderd.

| Klasse | Sectie | Gebruikt door |
| --- | --- | --- |
| `MailOptions` | `Mail` | `SmtpMailer` (host, afzender, pickup-map) |
| `AuditOptions` | `Audit` | `FileAuditLogger` |
| `PaymentOptions` | `Payment` | `LegacyPayGatewayWrapper` (merchant-id) |
| `PricingOptions` | `Pricing` | `PriceCalculator` (weekendtoeslag, campagne) |
| `ReservationOptions` | `Reservations` | `ReservationService` (maximale duur) |

- De klassen staan in `Options/` en hebben standaardwaarden gelijk aan de
  vroegere waarden, zodat de toepassing ook zonder bestand werkt.
- `campus.config.json` blijft het bestand met de bedrijfsparameters, maar is
  opgedeeld in secties. Omgevingsvariabelen en command-line-argumenten
  worden erna opnieuw toegevoegd, zodat die voorrang houden (bv.
  `Payment__MerchantId=...`).
- Elke klasse wordt gevalideerd met data annotations en `ValidateOnStart()`.
  Een ongeldige waarde (bv. een weekendtoeslag van 5) laat de toepassing
  meteen bij het opstarten falen, in plaats van stil verkeerde prijzen te
  berekenen.
- We gebruiken `IOptions<T>` en niet `IOptionsMonitor<T>`: de waarden worden
  bij het opstarten gelezen, net zoals vroeger. Een wijziging aan het bestand
  vraagt dus een herstart.

## Gevolgen

- Elke klasse toont in haar constructor welke instellingen ze nodig heeft,
  en krijgt alleen die.
- `IMailer` en `IPaymentGateway` worden nu gewoon als type geregistreerd;
  de lambda's met hard gecodeerde waarden in `Program.cs` zijn weg.
- De prijstests geven hun eigen `PricingOptions` mee. De `lock` en
  `ResetCampaignConfig()` zijn weg, en de tests kunnen parallel lopen. Er zijn
  tests bijgekomen voor een weekendtoeslag uit de options, een afgelopen
  campagne en de maximale duur.
- **Let op:** de sleutels in `campus.config.json` zijn veranderd (bv.
  `CurrentCampaignDiscount` → `Pricing:CampaignDiscount`, `SmtpFrom` →
  `Mail:From`). Een oud bestand wordt niet meer gelezen; de standaardwaarden
  worden dan gebruikt.
- `MailOptions.AdminEmail` wordt nog nergens gebruikt. We hebben het laten
  staan omdat het in de overdracht als instelling vermeld staat.

## Gerelateerd

- [ADR 001: dependency injection](001-dependency-injection.md)
- [ADR 008: interfaces voor mail, auditlog en betalingen](008-interfaces-externe-systemen.md)
- [campus.config.json](../../API/src/CampusBook.Api/campus.config.json)
- [Program.cs](../../API/src/CampusBook.Api/Program.cs)
- Microsoft docs: [Options pattern in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options)
