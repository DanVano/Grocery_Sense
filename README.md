# Grocery Sense

[![CI](https://github.com/DanVano/Grocery_Sense/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/DanVano/Grocery_Sense/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

A receipt-scanning grocery app for Android and iOS. You scan your receipts, it learns what you
normally pay, and then it tells you which flyer "deals" are actually cheaper and plans a trip and a
week of meals around them. No accounts and no server of mine in the middle.

**Type:** Personal project, open source (MIT) · **Tests:** 700 passing, CI on every push ·
**Status:** All features built and merged. A signed Android build and on-phone testing are next.

## Key features

- **Receipt scanning.** One receipt or a batch of old ones. Azure Document Intelligence pulls the
  store, date and line items.
- **Price memory.** Tracks what you usually pay per item over six months and flags unusually cheap
  prices.
- **Real deal finder.** Pulls local flyer deals and matches them against your shopping list.
- **Trip planner.** Picks the few stores worth visiting and only splits the trip when the savings
  justify the extra stop.
- **Smart Week meal planning.** Builds a week of meals around what's on sale or a budget goal, then
  hands off to a pantry check and the shopping list.
- **Budget tracking.** Spending against a monthly budget, plus a record of what you actually saved
  on each trip.
- **Backup and export.** Share-sheet backup plus CSV and JSON export. No cloud lock-in.

## Engineering highlights

- **One-way layers.** Data depends on nothing, Core on Data, Integrations on Core. The OCR and flyer
  clients plug in through interfaces at startup, so the core logic stays testable.
- **Money is exact.** Prices are stored as decimals end to end, never floats, because this whole
  app is about cents adding up.
- **Honest when data is thin.** A store with no flyer or a short receipt history says so instead of
  inventing numbers, and a failed flyer sync reports the failure instead of an empty list.
- **Fuzzy matching.** FuzzySharp ties messy, abbreviated receipt text to known items.
- **Hand-written SQLite migrations.** A numbered, append-only migration ledger with raw ADO.NET and
  no ORM.

## Why it's useful

- Shows whether a flyer price is really a deal compared to what you normally pay.
- Cuts wasted trips by only adding a store when it saves enough to be worth it.
- Keeps your data on your phone. Only receipt photos and a postal code ever leave it.

## Tech stack

- **Language:** C#
- **Frameworks:** .NET 10, .NET MAUI Blazor Hybrid, MudBlazor
- **Data:** SQLite (Microsoft.Data.Sqlite)
- **Integrations:** Azure Document Intelligence (OCR), Flipp flyer data, FuzzySharp
- **Testing and CI:** xUnit, GitHub Actions

## Core competencies

C#, .NET, .NET MAUI, Blazor, mobile development (Android, iOS), SQLite, database migrations, Azure
AI services, OCR, REST APIs, fuzzy matching, clean architecture, dependency injection, unit testing,
xUnit, CI/CD, GitHub Actions

---

Build steps, Azure credentials and the flyer data disclaimer are in the
[developer guide](docs/DEVELOPER_GUIDE.md). This is a full C# rewrite of a
[Python prototype](https://github.com/DanVano/Grocery_Sense_prototype_python) I built first.
Screenshots will be added once the Android build is running on a phone.
