# Grocery Sense

[![CI](https://github.com/DanVano/Grocery_Sense/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/DanVano/Grocery_Sense/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

Grocery Sense is a receipt-scanning grocery app for Android and iOS. You scan your receipts, it reads
the prices, and over time it learns what you normally pay. From there it builds a shopping list,
catches real flyer deals, plans a trip across a few stores, tracks a budget, and plans meals around
what's actually on sale.

It's a C# rewrite of a Python/Tkinter version I built first. No accounts, no sign-in, no server of
mine in the middle. Two things leave your phone: the receipt and flyer photos you pick go to Azure
Document Intelligence to be read, and your postal code goes to Flipp to look up local flyers.
Everything else stays on the device. Prices are in Canadian dollars (en-CA).

Built with .NET 10, C#, and MAUI Blazor Hybrid (MudBlazor). Android and iOS are the only targets.
There is a Windows build, but it's a dev harness for running tests and checking things fast. I don't
ship it.

## What it does

- **Scan receipts.** One receipt, or a batch of old ones. Azure Document Intelligence pulls the store,
  date, and line items.
- **Learn your prices.** Tracks what you usually pay per item over the last six months and flags when
  something is unusually cheap.
- **Build a shopping list.** Items group by store, tagged buy now, stock up, or wait, with multi-buy
  hints.
- **Find deals.** Pulls current flyer deals and matches them against your list.
- **Plan a trip.** Works out which few stores are worth visiting. It only splits the trip when the
  savings justify the extra stop. There is no distance or gas math in it, on purpose.
- **Plan a week.** Smart Week takes a deal or a budget goal and produces a week of high-protein,
  whole-food meals, then hands off to a pantry review and out to the optimized list and Shop Mode.
  Cook This Deal builds a meal around something that's on sale. Smart Essentials tracks the staples
  you're due to rebuy.
- **Track a budget.** Spending against a monthly budget, year over year. Closing out a trip writes a
  realized-savings row, so the savings number is what you actually banked, not a projection.
- **Plan meals.** Suggestions based on what's cheap and what your household likes, with a per-serving
  cost. You can add your own recipes.
- **Family picks.** Household members pick meals and items, a parent reviews what makes the list.
- **Back up and export.** Share-sheet backup plus CSV and JSON export. No cloud lock-in.

When the data is thin (a store with no flyer, a short receipt history) the app says so instead of
inventing numbers. Errors work the same way. A failed flyer sync tells you it failed. It won't show an
empty list as if that were the answer. The flyer feed is unofficial and can break without warning.
When it does, you can add a flyer photo by hand.

## Status

All feature code is built and merged to `main`: receipt OCR, price intelligence, shopping list, deals,
trip optimizer, budget, meals, family picks, price-drop alerts with local notifications, backup and
export, Smart Week, Cook This Deal, Smart Essentials, and trip close-out with the realized-savings
ledger. **700 tests pass, 0 failed** (verified 2026-08-09).

The Android head builds clean with JDK 17 and Android SDK 36. What's left is on-device and hardware
work, not code:

- Generate a release signing keystore and cap the Azure OCR budget before the first real scan run.
- Build a signed APK and smoke-test every screen on a real phone. Nothing has been driven on a device
  yet. The tests cover services and the database, not the UI.
- Backfill about 50 paper receipts from the last year. This is the linchpin. Most of the smart
  features have nothing to work with until there's real price history behind them.
- iOS needs a Mac with Xcode. Parked until I have the hardware.

The tracker for the rest is kept outside the repo as local working notes.

## Stack

- .NET 10 (SDK pinned in `global.json`), C#, nullable reference types on.
- SQLite via `Microsoft.Data.Sqlite`. Raw ADO.NET, hand-written repositories, no ORM.
  `SQLitePCLRaw.bundle_e_sqlite3` ships one consistent SQLite build for both platforms.
- Schema is a numbered append-only migration ledger, currently through migration 11.
- Azure Document Intelligence for receipt and flyer OCR.
- FuzzySharp for matching messy receipt text to known items.
- xUnit for tests.

One detail worth calling out: money is stored as decimal text, never a float. Floats drop cents, and
this whole app is about cents adding up, so decimal goes end to end.

## Layout

The C# solution lives in `Grocery_Sense/`.

```
Grocery_Sense_Main/            # repo root
  README.md
  Grocery_Sense/               # the C# solution
    GrocerySense.Data/         # SQLite, schema/migrations, repos, domain records
    GrocerySense.Integrations/ # Azure OCR + flyer clients, Flipp provider
    GrocerySense.Core/         # services: price math, planning, ingest, config, recipes
    GrocerySense.App/          # MAUI Blazor UI + dependency-injection setup
    GrocerySense.Tests/        # xUnit tests
```

Dependencies point one way. `Data` depends on nothing, `Core` depends on `Data`, `Integrations`
depends on `Core`, and `App` and `Tests` sit on top. Core never references Integrations: the OCR and
flyer clients bind through interfaces in the App at startup. Domain records live in `Data` so Data
stays dependency-free while Core can still use those types.

## Build and run

The class libraries and tests build without any MAUI workloads:

```powershell
dotnet test Grocery_Sense/GrocerySense.Tests/GrocerySense.Tests.csproj
```

To build the app you need the MAUI workloads installed (`dotnet workload restore
Grocery_Sense/GrocerySense.sln`, run elevated). Then build one head at a time:

```powershell
dotnet build Grocery_Sense/GrocerySense.App/GrocerySense.App.csproj -f net10.0-android
dotnet build Grocery_Sense/GrocerySense.App/GrocerySense.App.csproj -f net10.0-windows10.0.19041.0   # dev harness only, not shipped
```

`dotnet build GrocerySense.sln` works on Windows. The iOS and Mac Catalyst heads are enumerated only
on macOS, so a non-Mac host doesn't try to resolve workload packs it can't have. Building one head at
a time is still the faster loop.

Anything under `Platforms/Android/` needs the Android build to verify. The Windows head doesn't
compile that folder, so it can be green while Android-only source is broken.

## Docs

- `Grocery_Sense/CLAUDE.md` covers conventions for working inside the C# solution.

The planning material (feature plans, decision log, brainstorms, follow-up trackers) is kept as local
working notes and deliberately isn't tracked here. It's a running scratchpad, not documentation of the
shipped code. The retired Python original was deleted on 2026-08-09.

## Azure credentials

OCR needs an Azure Document Intelligence endpoint and key. The app reads them from environment
variables (`GROCERY_SENSE_AZURE_DOCUMENT_INTELLIGENCE_ENDPOINT` and `_API_KEY`) or from MAUI
SecureStorage, set in the app under Preferences → Cloud OCR. Don't commit or hardcode keys.

One limitation left on purpose for a later version: a shipped mobile app can't safely carry a shared
Azure key, because anyone can pull it out of the app and run up the bill. Before any public release,
OCR has to run through a small backend I control (app → my endpoint → Azure) with per-user rate
limiting. It's fine while I'm developing against my own key.

## Flyer data

The flyer provider talks to unofficial Flipp endpoints. There is no API key, no contract, and no
agreement of any kind behind it. Flipp can change or block those endpoints at any time without
notice, and this project is not affiliated with, endorsed by, or connected to Flipp in any way. When
the feed breaks, the app says so and you fall back to importing a flyer photo by hand.

This is fine for personal and friends-and-family use, which is all this currently is. A terms-of-service
review is a hard gate before any store listing or public distribution. Don't ship this to an app store
without doing that first.

## License

MIT. See [LICENSE](LICENSE).
