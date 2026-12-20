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

## Screenshots

Sample data, not real tenants. The app follows Windows' light or dark mode.

| | |
|---|---|
| ![Dashboard](docs/screenshots/01-dashboard.png) **ড্যাশবোর্ড**: who paid this month | ![Tenant](docs/screenshots/03-tenant-details.png) **ভাড়াটিয়ার বিবরণ**: details, documents, history |
| ![Payment](docs/screenshots/05-record-payment.png) **টাকা জমা**: record a payment | ![Receipt](docs/screenshots/08-receipt-preview.png) **রসিদ**: two-copy A4 receipt |
| ![Contract](docs/screenshots/09-contract-preview.png) **চুক্তিপত্র**: filled-in contract | ![Records](docs/screenshots/06-records.png) **হিসাব**: all payments |
| ![Dark mode](docs/screenshots/01-dashboard-dark.png) **Dark mode** | |

## Status

Version 1 is built and runs; it is being tested against the acceptance checklist in the functional spec. The plan is in [`docs/`](docs):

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

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows.

```powershell
.\build.ps1            # build and run the tests
.\publish.ps1          # make dist\ভাড়ার-হিসাব\bhara.exe (self-contained, one file)
```

If the `dotnet` on your PATH is an older version, set `BHARA_DOTNET` to the full path of a .NET 10 `dotnet.exe` first.

## Project layout

```
src/Bhara.Core     data model, Bangla formatting, rent calculations, Excel read/write, backups, documents
src/Bhara          the WPF app: screens and printing
tests/Bhara.Tests  xUnit tests, including Excel round-trips on real files
docs/              scope, functional spec, technical design
```

## Privacy

Tenant records, NID images and backups are **never** committed to git (see `.gitignore`) and never leave the PC. The app makes no network connections.
