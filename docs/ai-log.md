<!--
AI-log

Noteer een item telkens wanneer een AI-voorstel een beslissing beïnvloed heeft:
een refactoring, een test, een pipelinestap, een review. Ook (en vooral) als je
het voorstel verworpen hebt.

- Elk teamlid heeft een eigen sectie. Voeg je items toe onder je eigen naam,
  nieuwste bovenaan.
- Plak geen lappen code. Verwijs naar de commit of PR.
- Kort is prima: een item is meestal 5 tot 10 regels.

Deze log telt niet mee voor je punten. Het is wel een bron voor de vragen
op de verdediging.

Kopieer voor elk nieuw item het blok "Template" hieronder.
-->

# AI-log

## Template

## Joran Vanwesemael

- **Tool:** claude opus 5.5
- **Context:** Refactoren van de PriceCalculator in de backend.
- **Vraag:** Eerst hebben we gevraagd om onze backend te scannen op slechte design keuzes.
- **Voorstel:** Claude gaf ons enkele voorstellen met een code fragment en een uitleg over waarom dit slecht is + waarom het voorstel een oplossing daarvoor zou zijn.
- **Beslissing:** overgenomen
- **Waarom:** De oorspronkelijke oplossing werkte. Het probleem is dat dit niet bestemt is voor uitbreidingen. Ook werden er nergens constanten vast gelegt. Nieuwe mensen die aan je project gezet worden, gebruiken mogelijk andere waardes.
- **Herformulering:** Er ontbrak eigenlijk geen context. Als je de AI in je codebase laat redeneren heeft die eigenlijk de context die die nodig heeft.
- **Link:** https://github.com/PXL-3TIN-SE-26-27/project-se-johny-s/commit/6dbbe2c412f451ce0e46b31a5ab78ccd2058bf21

---

## Manuel Bormans

- **Tool:** claude opus 5.5
- **Context:** Tijdsafhankelijke regels (annuleringskost, inchecken, te laat terugbrengen, campagne) lazen rechtstreeks `DateTime.Now` en waren daardoor niet te testen.
- **Vraag:** 'lets add timeprovider to DI'
- **Voorstel:** De ingebouwde `TimeProvider` injecteren in plaats van `DateTime.Now`, met `FakeTimeProvider` in de tests. Claude stelde voor `ReservationService` over te slaan omdat een teamgenoot daaraan werkt.
- **Beslissing:** deels overgenomen
- **Waarom:** `TimeProvider` is de standaard in .NET, dus geen eigen klok-interface nodig. `ReservationService` heb ik er toch bij genomen: de meeste tijdsregels zitten daar, en de wijziging is klein (een constructorparameter en `DateTime.Now` → `Now`). Er zijn nu tests voor de annuleringskost, inchecken en te laat terugbrengen.
- **Herformulering:** /
- **Link:** branch `refactor/time-provider`, ADR 010

- **Tool:** claude opus 5.5
- **Context:** De bedrijfsparameters werden gelezen via `AppConfig.Instance`, een statische singleton die overal rechtstreeks gebruikt werd en fouten in het configbestand stil negeerde.
- **Vraag:** 'replace AppConfig with the options pattern'
- **Voorstel:** `AppConfig` vervangen door het options pattern (`IOptions<T>`) met een klasse per onderwerp (`Mail`, `Audit`, `Payment`, `Pricing`, `Reservations`), `campus.config.json` opdelen in secties, validatie bij het opstarten en overrides via omgevingsvariabelen. De prijstests krijgen hun eigen options in plaats van de gedeelde `lock` en `ResetCampaignConfig()`.
- **Beslissing:** overgenomen
- **Waarom:** Elke klasse toont nu in haar constructor welke instellingen ze nodig heeft, de tests delen geen state meer, en een ongeldige waarde laat de API meteen falen bij het opstarten in plaats van stil verkeerde prijzen te berekenen. Claude heeft dat ook nagekeken door de API te starten met een override en met een ongeldige waarde.
- **Herformulering:** /
- **Link:** branch `refactor/options-pattern`, ADR 009

- **Tool:** claude opus 5.5
- **Context:** `ReservationService` maakte `SmtpMailer`, `FileAuditLogger` en `LegacyPayGateway` zelf aan met `new`.
- **Vraag:** 'our scope will be smtp, audit and the legacypaygateway, turn them into interfaces'
- **Voorstel:** `IMailer`, `IAuditLogger` en `IPaymentGateway` in `Services/Abstractions`, een adapter rond de (niet aan te passen) `LegacyPayGateway`, injectie via DI en tests voor `Pay`.
- **Beslissing:** deels overgenomen
- **Waarom:** De interfaces maken de service testbaar en houden de PayLink-details op één plaats. Na de merge van dev (overstap naar Moq) heb ik de zelfgeschreven fakes van Claude laten vervangen door Moq-mocks, zodat alle tests dezelfde stijl volgen. De adapter heb ik zelf hernoemd van `PayLinkPaymentGateway` naar `LegacyPayGatewayWrapper`, omdat dat duidelijker zegt wat hij doet.
- **Herformulering:** /
- **Link:** branch `refactor/external-service-interfaces`, ADR 008

- **Tool:** claude opus 5.5
- **Context:** backend algemeen, nagaan wat beter kan volgens clean architecture
- **Vraag:** 'check the backend, based on clean code architecture check if anything here can be optimized'
- **Voorstel:** Een review met 10 punten, onder meer: `ReservationService` doet te veel, services maken hun afhankelijkheden zelf aan, `IReservationRepository` is te breed, magic numbers en een paar bugs (bv. een teruggebrachte reservatie kan nog geannuleerd worden).
- **Beslissing:** deels overgenomen
- **Waarom:** We pakken eerst de afhankelijkheden aan (interfaces), omdat de andere punten (de service opsplitsen, regels naar het domein verplaatsen) daarna veel makkelijker en testbaar worden. De rest staat nog open.
- **Herformulering:** /
- **Link:** zie item hierboven

- **Tool:** claude opus 5.5
- **Context:** backend algemeen
- **Vraag:** 'op dit moment word bij elke controller functie een try catch gebruikt, dit lijkt me extreem, maak een global exception handler die alle exceptions afvangt en een nette response teruggeeft'
- **Voorstel:** alle try catch blocks zijn verwijderd en er is een global exception handler toegevoegd die alle exceptions afvangt en een nette response teruggeeft
- **Beslissing:** overgenomen
- **Waarom:** alles werkt naar behoren, en ziet er veel netter uit
- **Herformulering:** /
- **Link:** https://github.com/PXL-3TIN-SE-26-27/project-se-johny-s/pull/12

## Naam teamlid 2

## Naam teamlid 3

## Naam teamlid 4
