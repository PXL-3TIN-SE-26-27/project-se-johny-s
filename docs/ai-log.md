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
