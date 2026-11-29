# PortfolioApi

Dit is de backend van mijn portfoliosite, gemaakt met ASP.NET Core Web API. De API ondersteunt CRUD (aanmaken, opvragen, wijzigen en verwijderen) voor projecten en blogposts, en slaat de gegevens op in SQL Server via Entity Framework Core. De API is beveiligd met ASP.NET Core Identity (registreren, inloggen met een cookie, rollen) en heeft een apart xUnit-testproject in dezelfde solution.

## Vereisten

- .NET 10
- SQL Server (lokaal)
- `dotnet ef` (zie "Database instellen")
- `sqlcmd` (alleen nodig om lokaal een Editor of Admin aan te maken)

## Structuur

De API is een controller-based Web API, dus ik gebruik geen Minimal API.

De code staat in deze mappen:

- `Controllers`: ontvangen de HTTP-requests en geven de statuscodes terug (`ProjectsController`, `BlogpostsController` en `AuthController` voor registreren en inloggen).
- `Services`: bevatten de logica, praten met de database en zetten entities om naar DTO's.
- `Data`: de DbContext `ProjectDb` (een `IdentityDbContext`) en de `DbSeeder` die de rollen aanmaakt.
- `Models`: de entities `Project`, `Blogpost` en `User`.
- `Dtos`: de request- en response-klassen.
- `Migrations`: de EF Core-migraties.
- `Scripts`: het SQL-script waarmee je lokaal een rol aan een gebruiker geeft.
- `PortfolioApi.Tests`: het xUnit-testproject.

De API geeft nooit de entities zelf terug, alleen DTO's. De solution (`PortfolioApi.slnx`) bevat de API en het testproject.

## Database instellen

De connectionstring staat niet in de repository, maar in user-secrets. Stel hem daarom zelf in:

1. Ga in de map `PortfolioApi` staan.
2. Zet de connectionstring in user-secrets:

   ```
   dotnet user-secrets set "ConnectionStrings:PortfolioDb" "<jouw connectionstring>"
   ```

   Voorbeeld voor een lokale SQL Server:

   ```
   Server=localhost;Database=PortfolioDb;Trusted_Connection=True;TrustServerCertificate=True
   ```

3. Maak de database aan met de migraties (ook de Identity-migraties, zie hieronder):

   ```
   dotnet ef database update
   ```

Hiervoor is `dotnet ef` nodig. Is het niet geïnstalleerd, installeer het dan met:

```
dotnet tool install --global dotnet-ef --version 10.0.0
```

## Waarom migrations

Ik heb migrations gebruikt (de migraties `InitialCreate` en `AddIdentity`), dus de database wordt opgebouwd uit de bestanden in de map `Migrations`. `EnsureCreated` maakt de database alleen aan als hij nog niet bestaat en houdt geen geschiedenis bij. Met migrations kan ik het model later aanpassen, bijvoorbeeld door een kolom toe te voegen, en de database laten meegroeien zonder hem te verwijderen en opnieuw te maken.

## Identity-migraties toepassen

De migratie `AddIdentity` voegt de Identity-tabellen toe (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles` en de andere `AspNet`-tabellen). Je past hem toe met hetzelfde commando als hierboven, vanuit de map `PortfolioApi`:

```
dotnet ef database update
```

Dit voert alle migraties uit die nog niet in de database staan, dus `InitialCreate` en `AddIdentity`. De rollen `Gast`, `Editor` en `Admin` worden bij het starten van de API automatisch aangemaakt als ze nog niet bestaan.

## Starten

Start de API vanuit de map `PortfolioApi`:

```
dotnet run
```

Swagger is daarna te openen op `/swagger`, bij mij `http://localhost:5230/swagger`. De poort kan bij jou afwijken. De juiste poort staat in de terminal na `dotnet run` ("Now listening on: ...") en in `Properties/launchSettings.json`.

In Swagger kun je alle endpoints testen: `/api/Projects` en `/api/Blogposts`, elk met GET, POST, PUT en DELETE, en `/api/Auth/register` en `/api/Auth/login`.

## Beveiliging

- `POST /api/Auth/register` maakt een gebruiker aan met een e-mailadres en wachtwoord (via `UserManager`). Elke nieuwe gebruiker krijgt de rol `Gast`. Registreren geeft nooit de rol Editor of Admin.
- `POST /api/Auth/login` logt in en geeft een authenticatiecookie terug.
- Alle GET-routes van projecten en blogposts zijn publiek.
- POST, PUT en DELETE vereisen de policy `CanEditContent`, dus de rol `Editor` of `Admin`. Zonder inloggen geeft de API 401, ingelogd als `Gast` geeft de API 403.
- Na een wijziging van een rol moet de gebruiker opnieuw inloggen.

## Lokaal een gewone gebruiker, een Editor en een Admin maken

Wachtwoorden staan nergens in de repository. Kies zelf een wachtwoord dat voldoet aan de regels van Identity (minimaal 6 tekens, met een hoofdletter, kleine letter, cijfer en speciaal teken).

1. Start de API en registreer drie gebruikers via `POST /api/Auth/register` in Swagger, bijvoorbeeld `gast1@example.test`, `editor1@example.test` en `admin1@example.test`. Ze hebben nu allemaal de rol `Gast`.
2. Geef de Editor en de Admin hun rol met het script `Scripts/assign-role.sql`. Voer in de map `PortfolioApi` uit:

   ```
   sqlcmd -S localhost -d PortfolioDb -E -v Email="editor1@example.test" Role="Editor" -i Scripts/assign-role.sql
   sqlcmd -S localhost -d PortfolioDb -E -v Email="admin1@example.test" Role="Admin" -i Scripts/assign-role.sql
   ```

   Het script voegt de rol toe aan de gebruiker en doet niets als de gebruiker die rol al heeft.
3. Log daarna opnieuw in via `POST /api/Auth/login`, anders zit de nieuwe rol nog niet in de cookie.

## Tests uitvoeren

Het testproject `PortfolioApi.Tests` staat in dezelfde solution. Voer in de map `PortfolioApi` uit:

```
dotnet test
```

De tests starten de echte API (met de echte Identity-configuratie) in het testproces en sturen HTTP-requests. Elke testrun maakt zijn eigen lege testdatabase `PortfolioDb_Test_<willekeurig>` op `localhost` (met Windows-aanmelding) en verwijdert die daarna weer, dus je gewone database blijft ongemoeid. Hiervoor is dezelfde lokale SQL Server nodig. De wachtwoorden in de tests zijn verzonnen testwachtwoorden die alleen in die tijdelijke database bestaan.

De tests staan in drie bestanden:

- `AuthTests.cs`: registreren en inloggen.
- `ProjectsTests.cs`: de vijf routes voor projecten, met geweigerde en toegestane verzoeken voor niet ingelogd, Gast, Editor en Admin.
- `BlogpostsTests.cs`: dezelfde tests voor de vijf routes voor blogposts.
