# PortfolioApi

Dit is de backend van mijn portfoliosite, gemaakt met ASP.NET Core Web API. De API ondersteunt CRUD (aanmaken, opvragen, wijzigen en verwijderen) voor projecten en blogposts, en slaat de gegevens op in SQL Server via Entity Framework Core.

## Vereisten

- .NET 10
- SQL Server (lokaal)

## Structuur

De API is een controller-based Web API, dus ik gebruik geen Minimal API.

De code staat in deze mappen:

- `Controllers`: ontvangen de HTTP-requests en geven de statuscodes terug.
- `Services`: bevatten de logica, praten met de database en zetten entities om naar DTO's.
- `Data`: de DbContext `ProjectDb`.
- `Models`: de entities `Project` en `Blogpost`.
- `Dtos`: de request- en response-klassen.
- `Migrations`: de EF Core-migraties.

De API geeft nooit de entities zelf terug, alleen DTO's.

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

3. Maak de database aan met de migraties:

   ```
   dotnet ef database update
   ```

Hiervoor is `dotnet ef` nodig. Is het niet geïnstalleerd, installeer het dan met:

```
dotnet tool install --global dotnet-ef --version 10.0.0
```

## Waarom migrations

Ik heb migrations gebruikt (de migratie `InitialCreate`), dus de database wordt opgebouwd uit de bestanden in de map `Migrations`. `EnsureCreated` maakt de database alleen aan als hij nog niet bestaat en houdt geen geschiedenis bij. Met migrations kan ik het model later aanpassen, bijvoorbeeld door een kolom toe te voegen, en de database laten meegroeien zonder hem te verwijderen en opnieuw te maken.

## Starten

Start de API vanuit de map `PortfolioApi`:

```
dotnet run
```

Swagger is daarna te openen op `/swagger`, bij mij `http://localhost:5230/swagger`. De poort kan bij jou afwijken. De juiste poort staat in de terminal na `dotnet run` ("Now listening on: ...") en in `Properties/launchSettings.json`.

In Swagger kun je alle endpoints testen: `/api/Projects` en `/api/Blogposts`, elk met GET, POST, PUT en DELETE.