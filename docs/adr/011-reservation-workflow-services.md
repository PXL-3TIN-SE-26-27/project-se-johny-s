# ADR 011: ReservationService opsplitsen per workflow

- **Datum:** 2026-12-15
- **Status:** voorgesteld
- **Auteurs:** Wout Verhemeldonck

## Context

`ReservationService` combineerde meerdere verantwoordelijkheden: reservaties
aanmaken en beschikbaarheid opvragen, statusovergangen en betalingen uitvoeren,
reservaties opvragen en herinneringen versturen. Daardoor groeide de service
uit tot een brede klasse met veel afhankelijkheden. Tests voor één workflow
moesten ook de afhankelijkheden van andere workflows opbouwen.

De applicatie had al ondersteunende services voor validatie, prijsberekening,
notificaties en betalingen. De use-cases bleven echter samen in
`ReservationService` staan.

## Overwogen opties

1. **Alle workflows in `ReservationService` laten.**
   - Voordeel: de controllers hebben één reservation-service nodig.
   - Nadeel: de service blijft meerdere verantwoordelijkheden en
     afhankelijkheden combineren.
2. **Een aparte service voor elke methode maken.**
   - Voordeel: elke klasse heeft een kleine scope.
   - Nadeel: methodes die bij dezelfde workflow horen raken verspreid over
     veel kleine services, wat extra indirection oplevert.
3. **Services per samenhangende workflow maken.**
   - Voordeel: use-cases die bij elkaar horen blijven samen en workflows zijn
     afzonderlijk te testen.
   - Nadeel: controllers injecteren de workflowservices die ze gebruiken.

## Beslissing

We kiezen optie 3. Reservation-use-cases worden gegroepeerd per workflow:

- `ReservationBookingService` behandelt `Create` en het opvragen van
  beschikbaarheid.
- `ReservationLifecycleService` behandelt bevestigen, uitchecken,
  retourneren, annuleren en betalen.
- `ReservationQueryService` behandelt het opvragen van gebruikers- en
  achterstallige reservaties en het versturen van herinneringen.

De services behouden expliciete constructorafhankelijkheden via dependency
injection. We voegen geen algemene dependency-container of pass-through
facade toe om de constructoren korter te laten lijken. De bestaande
ondersteunende services voor validatie, prijzen, notificaties en betalingen
blijven verantwoordelijk voor hun eigen taken.

## Gevolgen

- De verantwoordelijkheid van elke reservation-service is duidelijker en
  workflows kunnen afzonderlijk worden getest.
- Controllers injecteren de services die bij hun endpoints horen; de
  services worden scoped geregistreerd in `Program.cs`.
- Nieuwe use-cases moeten worden toegevoegd aan de workflow waar ze
  inhoudelijk bij horen, niet automatisch aan een centrale service of aan
  een nieuwe service per methode.
- Afhankelijkheden die nodig zijn voor een workflow blijven zichtbaar in
  diens constructor. De refactor verbergt ze niet om alleen het aantal
  constructorparameters te verlagen.

## Gerelateerd

- [ADR 001: dependency injection](001-dependency-injection.md)
- [ADR 010: TimeProvider in plaats van DateTime.Now](010-timeprovider.md)
- [ReservationBookingService.cs](../../API/src/CampusBook.Api/Services/Reservations/ReservationBookingService.cs)
- [ReservationLifecycleService.cs](../../API/src/CampusBook.Api/Services/Reservations/ReservationLifecycleService.cs)
- [ReservationQueryService.cs](../../API/src/CampusBook.Api/Services/Reservations/ReservationQueryService.cs)
