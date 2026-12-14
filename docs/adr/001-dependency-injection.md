# ADR 001: Dependency injection voor controllers en services

- **Datum:** 2026-11-17
- **Status:** aanvaard
- **Auteurs:** Manuel Bormans

## Context

Controllers en services hadden hun afhankelijkheden eerder zelf met `new`
aangemaakt. Daardoor moesten controllers weten hoe services en repositories
werden opgebouwd, en stond die constructielogica op meerdere plaatsen.

De toepassing gebruikt nu de ingebouwde dependency-injection-container van
ASP.NET Core. De controllerafhankelijkheden worden in `Program.cs` geregistreerd
en via constructor injection aangeleverd. De registraties moeten elk maar één
keer voorkomen, zodat duidelijk blijft welke implementatie en lifetime gebruikt
worden.

## Overwogen opties

1. **Objecten zelf aanmaken met `new`.**
   - Voordeel: de constructie staat direct bij de aanroep.
   - Nadeel: constructielogica wordt herhaald en controllers kennen de
     implementatiedetails van hun afhankelijkheden.
2. **Een eigen factory gebruiken.**
   - Voordeel: constructielogica kan op één plaats staan.
   - Nadeel: de factory en de lifetimes moeten zelf onderhouden worden, terwijl
     ASP.NET Core hiervoor al een container heeft.
3. **De ingebouwde ASP.NET Core-container gebruiken.**
   - Voordeel: frameworkconventie, centrale registratie en constructoren die
     hun afhankelijkheden expliciet tonen.
   - Nadeel: registratiefouten worden pas bij het opbouwen of gebruiken van de
     serviceprovider zichtbaar.
4. **Een service locator gebruiken.**
   - Voordeel: services kunnen vanuit een actie worden opgevraagd.
   - Nadeel: afhankelijkheden zijn niet zichtbaar in de constructor en worden
     lastiger afzonderlijk te testen.

## Beslissing

We gebruiken de ingebouwde ASP.NET Core-container en constructor injection.
`Program.cs` bevat één registratie per service of interface-implementatie.
Databasegerelateerde services zijn scoped, zodat ze binnen een request dezelfde
scoped `CampusDbContext` en repository kunnen gebruiken.

De huidige registraties zijn:

| Registratie | Lifetime | Reden |
| --- | --- | --- |
| `CampusDbContext` | Scoped (`AddDbContext`-standaard) | Eén context per request. |
| `IReservationRepository` → `ReservationRepository` | Scoped | De repository gebruikt de scoped context. |
| `ReservationService` | Scoped | De service gebruikt de repository. |
| `ResourceService` | Scoped | De service gebruikt de repository. |
| `UserService` | Scoped | De service gebruikt de scoped context. |
| `StatsService` | Scoped | De service gebruikt de repository. |
| `ExportService` | Scoped | De service gebruikt de repository. |
| `PriceCalculator` | Singleton | De calculator heeft geen instance-state of scoped afhankelijkheden. |

We kiezen scoped voor de services en repository, niet transient, zodat
afhankelijkheden binnen hetzelfde request de context delen. `PriceCalculator`
wordt singleton geregistreerd omdat die zelf geen scoped services gebruikt. De
calculator leest momenteel wel de statische `AppConfig.Instance`; die
configuratie valt buiten deze beslissing.

## Gevolgen

- Controllers beschrijven hun vereiste services in hun constructor; ze bouwen
  die services niet zelf op.
- De implementaties en lifetimes zijn centraal terug te vinden in
  `Program.cs`.
- Elke registratie staat één keer in `Program.cs`; bij een nieuwe service moet
  de registratie daar worden toegevoegd.
- Een ontbrekende registratie of onjuiste lifetime kan pas bij het starten of
  afhandelen van een request zichtbaar worden.
- `SmtpMailer`, `FileAuditLogger`, `LegacyPayGateway` en `AppConfig.Instance`
  worden nog rechtstreeks of statisch gebruikt. Hun abstractie of configuratie
  valt buiten deze ADR.

## Gerelateerd

- [ADR 000: template](000-template.md)
- [ADR 003: database-aanroepen via services en repositories](003-db-to-service-calls.md)
- [Program.cs](../../API/src/CampusBook.Api/Program.cs)
- Microsoft docs: [Dependency injection in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/dependency-injection)
