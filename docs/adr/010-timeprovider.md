# ADR 010: TimeProvider in plaats van DateTime.Now

- **Datum:** 2026-12-15
- **Status:** voorgesteld
- **Auteurs:** Manuel Bormans

## Context

Een groot deel van de bedrijfsregels hangt af van het huidige tijdstip:
de annuleringskost binnen 24 uur, inchecken vanaf 30 minuten voor de start,
de boete bij te laat terugbrengen, de einddatum van een campagne, de
herinneringen voor morgen en de maandstatistieken. Die regels lazen
rechtstreeks `DateTime.Now` of `DateTime.Today`, op 14 plaatsen in
`ReservationService`, `PriceCalculator`, `StatsService`, `FileAuditLogger`
en `ResourcesController`.

Daardoor waren die regels niet betrouwbaar te testen. Een test kon de tijd
niet vastzetten, dus regels als "te laat teruggebracht" of "binnen 24 uur
geannuleerd" hadden geen tests. De campagnetest moest een einddatum relatief
aan de echte klok kiezen (`DateTime.Now.AddDays(-1)`).

## Overwogen opties

1. **`DateTime.Now` laten staan.**
   - Voordelen: geen werk.
   - Nadelen: tijdsafhankelijke regels blijven ontestbaar.
2. **Een eigen interface, bv. `IClock` met `Now`.**
   - Voordelen: eenvoudig en expliciet.
   - Nadelen: eigen code voor iets wat .NET al heeft, plus een eigen fake.
3. **De ingebouwde `TimeProvider` van .NET.**
   - Voordelen: standaard sinds .NET 8, `TimeProvider.System` voor productie
     en `FakeTimeProvider` (Microsoft-pakket) voor tests; geen eigen code.
   - Nadelen: een extra testpakket.

## Beslissing

We kiezen optie 3.

- `Program.cs` registreert `TimeProvider.System` als singleton.
- Klassen die de tijd nodig hebben, krijgen `TimeProvider` via hun
  constructor. Omdat reservatietijden als lokale tijd bewaard worden,
  vergelijken we met `timeProvider.GetLocalNow().DateTime`, net zoals
  `DateTime.Now` dat deed. `ReservationService` en `PriceCalculator` hebben
  daarvoor een kleine `Now`-property.
- `LegacyPayGateway` blijft ongewijzigd: die code is van de betaalprovider.
- Tests gebruiken `FakeTimeProvider` uit
  `Microsoft.Extensions.TimeProvider.Testing`, via `TestClock` met een vaste
  standaarddatum (2029-12-01).

## Gevolgen

- Tijdsafhankelijke regels zijn nu testbaar. Er zijn tests bijgekomen voor
  de annuleringskost (binnen en buiten 24 uur), te vroeg en op tijd inchecken,
  en te laat en binnen de marge terugbrengen. De campagnetests gebruiken een
  vaste datum in plaats van de echte klok.
- Nieuwe code mag `DateTime.Now` en `DateTime.Today` niet meer gebruiken;
  injecteer `TimeProvider`.
- Constructors van `ReservationService`, `PriceCalculator`, `StatsService`,
  `FileAuditLogger` en `ResourcesController` hebben een extra parameter.
  Branches die deze klassen in tests aanmaken, moeten die meegeven.

## Gerelateerd

- [ADR 001: dependency injection](001-dependency-injection.md)
- [TestClock.cs](../../API/tests/CampusBook.Tests/TestClock.cs)
- Microsoft docs: [TimeProvider](https://learn.microsoft.com/dotnet/standard/datetime/timeprovider-overview)
