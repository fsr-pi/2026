# Events.Tests.UITests

This project contains Playwright-based UI tests for `Events-MVC`.

## Prerequisites

- .NET SDK 10.0
- Playwright CLI
- Playwright browser binaries

## Playwright Installation

Install the Playwright CLI once:

```powershell
dotnet tool install --global Microsoft.Playwright.CLI
```

Install browser binaries:

```powershell
playwright install
```

## Running the UI Tests

Run the full UI test project:

```powershell
dotnet test Events-MVC\Tests\Events.Tests.UITests\Events.Tests.UITests.csproj
```

Run a single test:

```powershell
dotnet test Events-MVC\Tests\Events.Tests.UITests\Events.Tests.UITests.csproj --filter HomeAndSportsPageTests.HomePageShouldDisplayEnglishDescription
```

## Notes

- The UI test harness starts the MVC application automatically (`dotnet run -c UITest`); the separate `UITest` configuration (own `bin`/`obj`) avoids touching a running Debug instance. `Events.MVC` defines `POSTGRES`, so the PostgreSQL variant is used
- UI tests connect the MVC application to the PostgreSQL test database on port `5433` from `ConnectionStrings:EventsPostgres-Test`
- The browser is currently configured in headless mode
