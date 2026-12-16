# ADR 007: Nieuwe rol alumnus

- **Datum:** 14-12-2026
- **Status:** voorgesteld
- **Auteurs:** Mathias Beaulen

## Context

Issue #17 vraagt een nieuwe gebruikersrol `alumnus`. Een alumnus betaalt de
studentenprijs voor hetzelfde item en dezelfde periode, plus 50 %. Daarna
gelden weekendtoeslag, extra's en campagnekorting zoals voor iedereen, in
dezelfde volgorde. Een alumnus betaalt geen waarborg, heeft geen maximum aantal
openstaande reservaties, mag een lokaal langer dan 4 uur boeken en mag
bevestigen zonder eerst te betalen. Elif Yilmaz (id 8) komt in de seed data.

Waar zit de bestaande logica?

- `UserRole` (enum, ADR 002) bevat `Staff`, `Student`, `Admin` en `Association`.
- `PriceCalculator.Calculate()` kiest de basisprijs met één switch op
  `user.UserRole` (ADR 006). Na de switch worden toeslag, extra's en korting
  voor elke rol op dezelfde manier toegepast.
- `CalculateStudentPrice()` bevat al het dagplafond (laptop, camera) en de
  opstartkost van de printer.
- In `ReservationService` gelden de waarborg (`CalculateDeposit`), het maximum
  van 3 openstaande reservaties, de limiet van 4 uur voor een lokaal en
  "eerst betalen" bij `Confirm` enkel als `user.UserRole == UserRole.Student`.

## Overwogen opties

1. **Optie A: een case `Alumnus` in de bestaande switch.** De basisprijs is
   `CalculateStudentPrice(...) * 1.5m`.
    - Voordelen:
        - Eén regel extra, de rest van de pipeline (toeslag, extra's, korting)
          loopt automatisch in de juiste volgorde.
        - Studentenprijs wordt hergebruikt, dus dagplafond en opstartkost zitten
          er vanzelf in.
    - Nadelen:
        - Voor elke nieuwe rol moet `PriceCalculator` nog steeds aangepast worden.
2. **Optie B: een prijsstrategie per rol (strategy pattern).**
    - Voordelen:
        - Een nieuwe rol is een nieuwe klasse, zonder bestaande code te wijzigen.
    - Nadelen:
        - Grote refactoring van werkende code voor één nieuwe rol.
        - Raakt veel meer bestanden en verhoogt het risico op regressies.

## Beslissing

We kiezen **optie A**. De switch uit ADR 006 is net gemaakt om een rol op één
plaats toe te voegen.

`ReservationService` passen we **niet** aan: alle beperkingen (waarborg,
maximum reservaties, 4 uur lokaal, eerst betalen) controleren expliciet op
`UserRole.Student`. Een alumnus valt daar dus al buiten.

### Voorspelling: gewijzigde bestanden

| Bestand | Wat |
|---|---|
| `API/src/CampusBook.Api/Models/enums/UserRole.cs` | waarde `Alumnus = 5` |
| `API/src/CampusBook.Api/Services/PriceCalculator.cs` | case `Alumnus` in de switch |
| `API/src/CampusBook.Api/Data/SeedData.cs` | gebruiker 8, Elif Yilmaz |
| `API/tests/CampusBook.Tests/PricingTests.cs` | voorbeelden 1, 2, 4 t.e.m. 8 als test |
| `API/tests/CampusBook.Tests/ReservationTests.cs` | voorbeelden 3 en 5 (waarborg, lokaal > 4 uur) en bevestigen zonder betalen |

### Voorspelling: toegevoegde bestanden

Geen, buiten deze ADR. De nieuwe tests komen in de bestaande testklassen.
Alumni-prijstests horen in `PricingTests`, omdat die klasse een lock gebruikt
rond de gedeelde `AppConfig` (campagnekorting). Een aparte testklasse zou
parallel lopen en die config tegelijk kunnen wijzigen.

### Voorspelling: bestaande tests

We verwachten **geen** bestaande test aan te passen. Er komt enkel een rol en
een seed-gebruiker bij. Bestaande tests gebruiken student-gebruikers of
gebruiker 1 uit de seed data, en die veranderen niet.

### Wat we niet aanraken

- `ReservationService.cs` (zie hierboven).
- De frontend blijft. Elif verschijnt in de gebruikerslijst met het
  standaard-icoontje.
- Geen database-migratie: de database wordt met `EnsureCreated` opgebouwd uit
  de seed data.

## Gevolgen

- Wat wordt makkelijker?
    - De wijziging blijft klein en lokaal: drie productiebestanden.
- Wat wordt moeilijker?
    - Als een alumnus later toch eigen regels krijgt in `ReservationService`,
      moeten die checks per rol uitgebreid worden.
- Wat moeten we in de gaten houden?
    - Afronding: de opslag van 50 % gebeurt op de basisprijs, de afronding op
      2 decimalen blijft op het einde van `Calculate()`.
    - Voor studenten, personeel en verenigingen moet alles hetzelfde blijven:
      de bestaande tests moeten ongewijzigd groen blijven.

## Gerelateerd

- Issue #17 (ALUMNI - URGENT ISSUE)
- ADR 002 (enums), ADR 006 (switch op `UserRole`)