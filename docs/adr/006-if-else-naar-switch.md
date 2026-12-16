# ADR 006: If-else vervangen door switch

- **Datum:** 17-11-2026
- **Status:** voorgesteld
- **Auteurs:** Mathias Beaulen

## Context

Op een aantal plaatsen in de API wordt één waarde vergeleken met meerdere mogelijke waarden via een keten van `if` / `else if` / `else`. We hebben de code doorzocht en vonden twee plaatsen waar dit nog het geval is:

1. **`PriceCalculator.Calculate()`**: de prijsberekening hangt af van `user.UserRole`. In het startproject was dit een if-else-keten op strings (`"staff"`, `"student"`, `"association"`). Na ADR 002 (enums) is dit deels omgezet, maar de logica is versnipperd geraakt:
   - `Staff` wordt eerst afgehandeld met een aparte `if (user.UserRole == UserRole.Staff) return 0;`.
   - Daarna volgt een switch-expressie die enkel `Student` als echte case heeft. `Association` en de foutmelding voor een onbekende rol zitten verstopt in een ternary-operator in de default-case (`_ => user.UserRole == UserRole.Association ? ... : throw ...`).

   Je ziet daardoor niet in één oogopslag welke rollen welke prijs krijgen.

2. **`ReservationService.Pay()`**: het resultaat van `gateway.Charge()` wordt nagekeken met een if-else-keten op de constanten `LegacyPayGateway.OK`, `DECLINED` en `BAD_AMOUNT`, met een `else` voor alle andere foutcodes.

De switches op `resource.Type` in `PriceCalculator` (`CalculateStudentPrice`, `CalculateAssociationPrice`) en in `ReservationService.CalculateDeposit()` zijn al switch-expressies. Die vallen buiten deze ADR.

## Overwogen opties

1. **Optie A: De bestaande if-else-structuren behouden.** De code blijft zoals ze is.
   - Voordelen:
      - Geen aanpassingen nodig, dus geen risico op ander gedrag.
      - Eenvoudig te begrijpen voor één of twee voorwaarden.
   - Nadelen:
      - In `Calculate()` blijft de rollogica verspreid over een `if`, een switch en een ternary.
      - Een keten wordt minder leesbaar wanneer er waarden bijkomen.

2. **Optie B: If-else op één waarde vervangen door een switch.** In `PriceCalculator.Calculate()` komen alle rollen samen in één switch op `user.UserRole`, met een aparte case voor `Staff`, `Student` en `Association` en een default-case die de bestaande exception gooit. In `ReservationService.Pay()` wordt de if-else-keten op de gateway-code een `switch` op `code`.
   - Voordelen:
      - Elke rol of elke gateway-code staat in een eigen, duidelijk afgebakende case.
      - Onbekende waarden worden centraal afgehandeld in de default-case.
      - Het past bij de bestaande switches op `resource.Type`.
      - Een kleine refactoring die de architectuur niet verandert.
   - Nadelen:
      - Voor een nieuwe rol moet de switch nog steeds aangepast worden.
      - De prijsberekeningen per rol blijven in dezelfde klasse staan.

3. **Optie C: Elke if-statement op een enum omzetten naar een switch.** Ook guard clauses, zoals de statuscontroles in `ReservationService.CheckOut()` en `ReservationService.Cancel()`, zouden een switch worden.
   - Voordelen:
      - Eén consistente stijl in de hele codebase.
   - Nadelen:
      - Guard clauses controleren één voorwaarde en stoppen dan meteen. Een switch maakt die eerder langer dan duidelijker.
      - Meer wijzigingen, dus meer kans op regressies, zonder duidelijke winst.

## Beslissing

We kiezen voor **optie B**.

- In `PriceCalculator.Calculate()` vervangen we de aparte `Staff`-check en de ternary in de default-case door één switch op `user.UserRole` met de cases `Staff` (prijs 0), `Student` en `Association`. Alle andere rollen, waaronder `Admin`, komen in de default-case terecht en gooien zoals vandaag `InvalidOperationException("Unknown role ...")`.
- In `ReservationService.Pay()` vervangen we de if-else-keten op `code` door een switch met de cases `LegacyPayGateway.OK`, `DECLINED` en `BAD_AMOUNT` en een default voor alle andere foutcodes.

We gebruiken alleen een switch wanneer één waarde vergeleken wordt met drie of meer mogelijke waarden. Guard clauses en eenvoudige voorwaarden blijven gewone `if`-statements.

De logica voor toeslagen, verzekering, levering, extra diensten, verlengde teruggave en kortingen in `PriceCalculator` blijft ongewijzigd.

## Gevolgen

- Wat wordt makkelijker?
   - Zien welke gebruikersrollen welke prijsberekening krijgen.
   - Zien hoe elke antwoordcode van de betaalprovider afgehandeld wordt.
   - Een nieuwe case toevoegen aan een bestaande switch.
   - De code onderhouden en begrijpen.
- Wat wordt moeilijker?
   - Voor een nieuwe gebruikersrol moet de switch nog steeds aangepast worden.
   - De prijsberekeningen blijven per gebruikersrol in dezelfde klasse.
- Wat moeten we in de gaten houden?
   - Het gedrag moet hetzelfde blijven. `PricingTests` moet blijven slagen en voor dezelfde invoer dezelfde prijs opleveren.
   - Een ongeldige periode moet voor alle rollen, ook `Staff`, een `ArgumentException` blijven geven. De controle `hours <= 0` blijft dus vóór de switch staan.
   - `Admin` en onbekende rollen moeten dezelfde `InvalidOperationException` blijven gooien.
   - In `Pay()` moeten dezelfde exceptions gegooid worden voor `DECLINED` (`InvalidOperationException`), `BAD_AMOUNT` (`ArgumentException`) en andere foutcodes (`InvalidOperationException` met `gateway.LastError`).

## Gerelateerd

- Bestanden:
   - `API/src/CampusBook.Api/Services/PriceCalculator.cs`
   - `API/src/CampusBook.Api/Services/ReservationService.cs`
- Gerelateerde ADR's: ADR 002 (enums voor vaste waarden; de switch op `user.UserRole` bouwt hierop verder)
