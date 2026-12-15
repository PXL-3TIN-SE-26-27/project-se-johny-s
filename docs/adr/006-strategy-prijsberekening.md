# ADR 006: Strategy pattern voor de basisprijs per resourcetype

- **Datum:** 2026-12-01
- **Status:** voorgesteld
- **Auteurs:** Joran Vanwesemael

## Context

`PriceCalculator.Calculate` berekende de basisprijs met een `switch` op de rol
van de gebruiker (`Student`, `Association`) met daarin telkens een `switch` op
het type resource (`Room`, `Laptop`, `Camera`, `Printer`). De regels per type
stonden verspreid over `CalculateStudentPrice`, `CalculateAssociationPrice`,
`CalculateHourlyOrDailyPrice` en `CalculateAssociationRoomPrice`.

Dat gaf deze problemen:

- **Open/Closed geschonden.** Een nieuw itemtype (bv. een drone) vraagt een
  nieuwe tak in beide switches. `PriceCalculator` moet dus opengebroken worden
  voor elke uitbreiding, en je vergeet makkelijk een van de twee plaatsen.
- **Regels per type zijn niet samen te vinden.** Wie wil weten hoe een camera
  geprijsd wordt, moet in twee methodes en een hulpmethode zoeken.
- **Magische getallen.** De drempels (24 u voor laptops, 8 u voor camera's),
  de opstartkost van de printer (2,50 €) en de weekdagkorting voor
  verenigingen (factor 0,8) stonden als losse waarden in de code.
- **Moeilijk afzonderlijk te testen.** De prijsregels van één type konden
  enkel via de volledige `Calculate` getest worden.

Een nieuw itemtype of een gewijzigd tarief is ook precies het soort
aanpassing dat we verwachten van de opdrachtgever.

## Overwogen opties

1. **Niets doen:** de geneste switches laten staan.
   - Voordelen: geen werk, geen extra klassen; alle prijslogica in één
     bestand.
   - Nadelen: elke nieuwe resource of rol vraagt een wijziging in
     `PriceCalculator`; de regels per type blijven verspreid.
2. **Strategy per rol:** een `IPricingStrategy` voor student, vereniging en
   personeel, elk met een `switch` op het type.
   - Voordelen: volgt de oorspronkelijke structuur (rol buiten, type binnen);
     een nieuwe rol is één nieuwe klasse.
   - Nadelen: een nieuw itemtype raakt nog steeds elke strategie; de
     switch op type blijft bestaan, alleen verplaatst.
3. **Strategy per resourcetype:** een `IResourcePricingStrategy` per type met
   een methode per betalende rol.
   - Voordelen: een nieuw itemtype is één nieuwe klasse plus een registratie;
     `PriceCalculator` verandert niet; alle regels van één type staan samen.
   - Nadelen: een nieuwe betalende rol vraagt een extra methode in elke
     strategie.
4. **Strategy combineren met een Decorator voor de toeslagen** (weekend,
   verzekering, levering, ...).
   - Voordelen: ook de toeslagen worden afzonderlijk uitbreidbaar.
   - Nadelen: veel extra klassen; de volgorde van de toeslagen bepaalt de
     prijs en wordt minder zichtbaar. De toeslagen gelden voor alle types en
     staan al leesbaar in aparte `Apply...`-methodes, dus er is geen concreet
     probleem dat dit oplost.

## Beslissing

We kiezen **optie 3: Strategy per resourcetype.**

Nieuwe itemtypes zijn de uitbreiding die we het meest verwachten. Met
optie 3 is dat een lokale wijziging; met optie 2 zou elke strategie mee
moeten veranderen. Optie 4 voegt complexiteit toe zonder een probleem op te
lossen dat we nu hebben.

Concreet:

- `Services/Pricing/IResourcePricingStrategy` met `Type`, `StudentPrice` en
  `AssociationPrice`.
- Vier implementaties: `RoomPricingStrategy`, `LaptopPricingStrategy`,
  `CameraPricingStrategy` en `PrinterPricingStrategy`. De vroegere magische
  getallen zijn benoemde constanten in de strategie waar ze bij horen.
- `PriceCalculator` krijgt via constructor injection alle strategieën
  (`IEnumerable<IResourcePricingStrategy>`), zet ze in een dictionary op
  `Type` en kiest per berekening de juiste. Een type zonder strategie geeft,
  net als vroeger, `InvalidOperationException("Unknown resource type ...")`.
- De strategieën zijn geregistreerd als singleton in `Program.cs`: ze zijn
  stateless.

Bewust **niet** in de strategieën:

- **Personeel betaalt niets.** Die regel hangt niet af van het type en blijft
  een controle in `PriceCalculator`, vóór de strategie gekozen wordt. Zo
  blijft ook het bestaande gedrag behouden dat personeel geen fout krijgt bij
  bv. levering van een lokaal.
- **De toeslagen** (weekend, verzekering, levering, technieker, schoonmaak,
  verlengde teruggave, campagnekorting). Die gelden voor alle types en blijven
  in `PriceCalculator` (zie optie 4).
- **Een gemeenschappelijke basisklasse voor laptop en camera.** Beide rekenen
  een uurprijs met een maximum per dag, maar met een andere drempel. De
  gedeelde code is drie regels; een basisklasse maakt het minder leesbaar
  voor weinig winst.

## Gevolgen

- **Makkelijker:**
  - Een nieuw itemtype toevoegen: een waarde in `ResourceTypes`, een nieuwe
    klasse die `IResourcePricingStrategy` implementeert en één registratie in
    `Program.cs`. `PriceCalculator` blijft ongewijzigd.
  - Een tarief van één type aanpassen gebeurt in één kleine klasse.
  - Elke strategie is afzonderlijk te testen.
- **Moeilijker:**
  - Een nieuwe betalende rol vraagt een extra methode in de interface en in
    elke strategie.
  - Wie `PriceCalculator` leest, moet in `Program.cs` kijken welke
    strategieën er zijn.
- **In de gaten houden:**
  - Een type waarvoor geen strategie geregistreerd is, faalt pas bij de eerste
    berekening voor dat type, niet bij het opstarten.
  - Twee strategieën voor hetzelfde type laten `ToDictionary` falen wanneer
    `PriceCalculator` aangemaakt wordt.
  - Typeafhankelijke regels in de toeslagen (verzekering voor camera en
    laptop, geen levering of andere schoonmaakprijs voor lokalen) staan nog in
    `PriceCalculator`. Een nieuw type krijgt daar het standaardgedrag; kijk na
    of dat klopt bij elk nieuw type.
  - Het gedrag bij technieker én schoonmaak samen wijkt sinds PR #9 af van de
    startcode. Dat valt buiten deze refactoring en wordt in een aparte
    bugfix-PR behandeld.

### Hoe we controleerden dat het gedrag behouden bleef

- `PricingTests.BasePrice_PerRoleAndResourceType` legt de basisprijs vast voor
  elke combinatie van betalende rol en type, inclusief de drempels van laptop
  (30 u) en camera (10 u) en de weekend- en weekdagprijs van een lokaal voor
  verenigingen. De verwachte bedragen zijn berekend uit de oorspronkelijke
  startcode.
- `Staff_PaysNothing_EvenWithExtrasThatWouldOtherwiseFail` en
  `UnknownRole_Throws` leggen de randgevallen vast.
- De bestaande prijstests slagen ongewijzigd; enkel de manier waarop de
  calculator aangemaakt wordt, is aangepast (`TestPricing.CreateCalculator`).

## Gerelateerd

- Branch `Feature/StrategyPattern`
- [ADR 001: dependency injection](001-dependency-injection.md)
- [ADR 002: enums](002-using-enums.md)
- [ADR 000: template](000-template.md)
