# ভাড়ার হিসাব (Bhara Hisab)

An offline Windows app for a landlord to keep tenant and rent records **in Bangla**, with all data stored in an **Excel file** next to the program.

- Add tenants (with father's and mother's name, phone, email, NID, unit, rent, deposit)
- Record rent payments, full or partial, and print a two-copy A4 receipt with the amount in Bangla words
- See who has paid, partly paid or not paid each month, and each tenant's total owed
- Print a rental contract with the tenant's details filled in
- Upload NID pictures and birth certificates into a folder per tenant
- Everything is saved in `ভাড়ার-হিসাব.xlsx`, which you can also open and edit in Excel
- An automatic backup before every save, plus a full backup `.zip` on request
- No internet, no install, no account

## Status

In development. The plan is in [`docs/`](docs):

| Document | What it covers |
|---|---|
| [01-scope.md](docs/01-scope.md) | What is in and out of version 1 |
| [02-functional-spec.md](docs/02-functional-spec.md) | Screens, fields, Excel layout, receipts, contract, calculations |
| [03-technical-design.md](docs/03-technical-design.md) | C# / .NET 10 / WPF architecture, safe Excel saving, printing |

## Using it

1. Put the `ভাড়ার-হিসাব` folder somewhere you can write to, such as `D:\` or `Documents`. **Not** `C:\Program Files`.
2. Double-click `bhara.exe`. On first start it creates the Excel file and asks for your details.
3. **Close the Excel file in Excel before saving anything in the app.** The app tells you if you forget.

Your data stays in that folder:

```
ভাড়ার-হিসাব\
├─ bhara.exe
├─ ভাড়ার-হিসাব.xlsx      all records
├─ backup\               automatic backups
└─ কাগজপত্র\             documents, one folder per tenant
```

## Building

Needs the .NET 10 SDK. On the original development PC it lives at `E:\dotnet`, so the scripts use that path.

```powershell
.\build.ps1            # build and run the tests
.\publish.ps1          # make dist\ভাড়ার-হিসাব\bhara.exe (self-contained, one file)
```

## Project layout

```
src/Bhara.Core     data model, Bangla formatting, rent calculations, Excel read/write, backups, documents
src/Bhara          the WPF app: screens and printing
tests/Bhara.Tests  xUnit tests, including Excel round-trips on real files
docs/              scope, functional spec, technical design
```

## Privacy

Tenant records, NID images and backups are **never** committed to git (see `.gitignore`) and never leave the PC. The app makes no network connections.
