# ভাড়ার হিসাব: Technical Design (C# .NET)

Status: **draft for review**. This describes *how* the program in `02-functional-spec.md` is built.
It replaces the earlier Rust design.

## 1. Summary

A Windows desktop app, `bhara.exe`, written in **C# on .NET 10 (LTS)** with **WPF** for the screens.

- It opens as a normal Windows window: a menu on the left, the screen on the right.
- All data is in the Excel file `ভাড়ার-হিসাব.xlsx`, read and written with **ClosedXML**.
- Receipts and contracts are printed with WPF's own printing: Print Preview, then any printer or "Microsoft Print to PDF".
- It ships as **one self-contained `.exe`**, so nothing needs installing on the landlord's PC and no internet is used.

```
┌──────────────── Landlord's PC (offline) ────────────────┐
│                                                         │
│  bhara.exe  (C# / .NET 10 / WPF)                        │
│  ├ Views (XAML)          screens, in Bangla             │
│  ├ ViewModels (MVVM)     screen logic, validation       │
│  ├ Services              calculations, Bangla, contract │
│  ├ Printing              receipt + contract documents   │
│  └ ExcelStore (ClosedXML) read / safe-save / backup     │
│                     ⇅                                   │
│         ভাড়ার-হিসাব.xlsx      backup\*.xlsx              │
└─────────────────────────────────────────────────────────┘
```

## 2. Why this design

| Choice | Reason |
|---|---|
| **C# / .NET** | Microsoft's own platform for Windows apps. Free tools and long-term support. |
| **WPF** (not WinForms or WinUI 3) | Draws text with DirectWrite, so Bangla conjuncts (ক্ষ, ন্ত, র্ত) render correctly. Has a mature printing system (paginated documents, Print Preview). Very stable, with simple deployment. WinForms is weaker at both text and printing. WinUI 3 is newer, harder to deploy as a single `.exe`, and has weak printing. |
| **ClosedXML** | The most-used free (MIT) .NET library for *editing* existing `.xlsx` files. It keeps other sheets, extra columns and formatting, and doesn't need Excel installed. |
| **.NET 10 LTS** | Supported until November 2028. .NET 8 is already out of support. |
| **Self-contained single file** | The landlord installs nothing. Copy the folder, double-click, done. |

## 3. Libraries

All are free and open source, from NuGet, and pinned to exact versions in the project file.

| Need | Library | Licence |
|---|---|---|
| Excel read and write | `ClosedXML` | MIT |
| MVVM helpers (commands, observable properties) | `CommunityToolkit.Mvvm` | MIT |
| Tests | `xunit` | Apache-2.0 |

Everything else comes with .NET itself: WPF, printing, file I/O and logging to a text file.

## 4. Solution layout

```
bhara/
├─ Bhara.slnx
├─ src/Bhara.Core/               class library (net10.0), no UI: everything the tests cover
│  ├─ Models/                    Tenant, Payment, Settings, YearMonth, Book, Labels (Bangla status/method words)
│  ├─ Excel/
│  │  ├─ Schema.cs               sheet names, Bangla headers, column types
│  │  ├─ Cells.cs                reads cells the way they may have been typed in Excel
│  │  ├─ ExcelReader.cs          workbook → Book (finds columns by header text)
│  │  ├─ ExcelWriter.cs          Book → workbook (rows updated in place)
│  │  └─ ExcelStore.cs           load, cache, lock check, safe save
│  ├─ Documents/DocumentStore.cs per-tenant folders under কাগজপত্র\, types, add / list / rename / recycle
│  ├─ AppPaths.cs                program folder, Excel, backup\, কাগজপত্র\, write-permission check
│  ├─ BackupService.cs           copy before save, keep newest 200; full backup .zip
│  ├─ RentCalculator.cs          paid, due, total owed, advance, status badge
│  ├─ Bangla.cs                  digits, ৳ money, dates, month names, number → words, parsing
│  ├─ ContractFiller.cs          placeholders and the sample contract
│  └─ Log.cs                     bhara.log
├─ src/Bhara/                    the WPF app (net10.0-windows10.0.19041.0, single-file publish)
│  ├─ App.xaml(.cs)              start-up, single instance, write check, global error handler
│  ├─ MainWindow.xaml            left menu + content area + status bar
│  ├─ ViewModels/                MainViewModel (navigation, file watching) + one per screen
│  ├─ Views/                     one XAML view per screen
│  ├─ Printing/                  receipt, contract, records and document printing; preview window; image/PDF loading
│  ├─ Resources/Theme.xaml       colours, font, button, form and table styles
│  ├─ Dialogs.cs, DocumentTypeDialog.cs, Converters.cs
├─ tests/Bhara.Tests/            xUnit: Bangla, calculations, Excel round-trip, lock, documents, backups
├─ scripts/dotnet.ps1            finds a .NET 10 SDK for build.ps1 and publish.ps1
└─ docs/                         these documents and screenshots
```

**Pattern:** MVVM. Views contain only layout. ViewModels hold screen state and commands. All logic lives in `Bhara.Core`, which has no UI, so it is unit-tested without opening windows. Bangla screen text is written directly in the views and view models.

## 5. Data model

```csharp
readonly record struct YearMonth(int Year, int Month) : IComparable<YearMonth>;  // "2026-12"

enum TenantStatus  { Active, MovedOut }                          // আছেন / চলে গেছেন
enum PaymentMethod { Cash, Bkash, Nagad, Rocket, Bank, Other }   // Bangla labels in Strings.bn.xaml

sealed class Tenant {
    string Id;                  // "T001"
    string Name;
    string FatherName, MotherName;
    string Phone, Email;        // Email: stored only, checked for a basic name@domain shape
    string Nid, Unit;
    long   Rent, Deposit;       // whole Taka
    DateOnly Start;
    string Address;
    TenantStatus Status;
    DateOnly? MovedOut;
    string Note;
}

sealed class Payment {
    int ReceiptNo;
    string TenantId, TenantName;   // name copied for reading in Excel
    YearMonth Month;
    long Amount;
    DateOnly PaidOn;
    PaymentMethod Method;
    string Note;
}

sealed class Settings { string LandlordName, LandlordPhone, HouseName, HouseAddress; int NextReceiptNo; }
sealed class Book { List<Tenant> Tenants; List<Payment> Payments; Settings Settings; List<string> Contract; }
```

Money is whole Taka in `long`, never `double`.

## 6. Excel file handling

### 6.1 Layout

| Sheet | Headers in row 1 (exactly as in the functional spec §4) |
|---|---|
| ভাড়াটিয়া | আইডি, নাম, পিতার নাম, মাতার নাম, ফোন, ইমেইল, এনআইডি নম্বর, ফ্ল্যাট/ইউনিট, মাসিক ভাড়া, জামানত, শুরুর তারিখ, স্থায়ী ঠিকানা, অবস্থা, চলে যাওয়ার তারিখ, নোট |
| পেমেন্ট | রসিদ নং, ভাড়াটিয়া আইডি, ভাড়াটিয়ার নাম, ভাড়ার মাস, টাকার পরিমাণ, জমার তারিখ, মাধ্যম, নোট |
| সেটিংস | বিষয়, তথ্য. The rows are the four landlord fields plus `পরবর্তী রসিদ নং` (next receipt number). |
| চুক্তিপত্র | অনুচ্ছেদ (one paragraph per row) |

A new file gets a bold, shaded header row, frozen top row, column widths, a `dd/mm/yyyy` format on date columns, and `#,##0` on money columns.

### 6.2 Reading

- The file is opened with `FileShare.ReadWrite`, so it can be **read even while Excel has it open**.
- Columns are found by **header text**, so column order doesn't matter. A missing *required* header is an error that names the sheet and header. Missing *optional* headers mean empty values.
- Empty rows are skipped. Rows with errors (for example, a payment for an unknown tenant ID) are kept in the file, listed as warnings on the Dashboard, and left out of the calculations.
- **Cell parsing:**
  - **Numbers:** an Excel number, or text with English or Bangla digits. Commas and `৳` are removed.
  - **Dates:** an Excel date, or text in `dd/mm/yyyy`, `dd-mm-yyyy` or `yyyy-mm-dd`, in English or Bangla digits.
  - **Month:** text `yyyy-mm` or `mm/yyyy`, or an Excel date (its year and month are used).
  - **Method and status:** matched to the Bangla labels. Unknown text becomes `Other` for method, and `Active` for status.

### 6.3 Cache and live updates

- The parsed `Book` is kept in memory with the file's last-write time and size.
- A `FileSystemWatcher` watches the file. When the landlord saves in Excel, the app re-reads it about 1 second later and **refreshes the current screen by itself**. A status-bar message says "এক্সেল ফাইল থেকে নতুন তথ্য নেওয়া হয়েছে" ("new data loaded from the Excel file").
- Every screen change also checks the time and size, as a safety net in case the watcher misses an event.

### 6.4 Saving: the safe write

All saves run one at a time, through a `SemaphoreSlim`. For each save:

1. **Reload** the file if it changed since the cache, then apply the change to that fresh copy. This way, edits made in Excel are never overwritten with old data.
2. **Lock check:** try to open the file with `FileAccess.ReadWrite, FileShare.None`. If Excel has it open, Windows refuses with a "sharing violation". The app shows the Bangla message, keeps the form exactly as filled in, and changes nothing.
3. **Back up:** copy the file to `backup\ভাড়ার-হিসাব-YYYY-MM-DD_HH-mm-ss.xlsx`, then delete all but the newest 200 backups.
4. **Write** the workbook to `ভাড়ার-হিসাব.xlsx.tmp` in the same folder.
5. **Replace** the real file in one step with `File.Replace(tmp, real, null)`. If anything fails, the original file is untouched and the temp file is deleted.
6. Update the cache. The app's own write doesn't trigger a reload from the watcher.

Only the sheets that changed are rewritten. Rows are written by header position, so columns the landlord added, and their cells, are kept.

### 6.5 Receipt numbers

The next number comes from the larger of `পরবর্তী রসিদ নং` in Settings and the highest receipt number + 1. It's saved after every payment, so numbers are never reused, even after a deletion.

### 6.6 Documents (`DocumentStore`)

The functional spec §3.11 and §4.5 describe the behaviour. Implementation:

- **Root:** `AppPaths.Documents` = `<program folder>\কাগজপত্র\`, created on first use. Recycle folder: `কাগজপত্র\_মুছে-ফেলা\<TenantId>\`.
- **Tenant folder lookup:** the first sub-folder whose name equals `<Id>` or starts with `<Id> - `. If there's none, create `"<Id> - <SafeName>"`. `SafeName` replaces `\ / : * ? " < > |` and control characters with `-`, trims trailing dots and spaces, and is cut to 60 characters.
- **Rename:** after a tenant's name is saved, move the folder to the new `"<Id> - <SafeName>"`. If that fails (for example, a file in it is open), keep the old name, log it, and try again next time. Lookup is by ID, so nothing breaks.
- **Add:**
  1. Check the extension (`.jpg .jpeg .png .pdf`), the size (≤ 10 MB) and the file signature (JPEG `FF D8`, PNG `89 50 4E 47`, PDF `%PDF`), so a renamed `.exe` is refused.
  2. Copy to `<type-prefix>_<yyyy-MM-dd_HHmmss>.<ext>`, adding `-2`, `-3` and so on if the name is taken.
  3. Copy to a `.tmp` name first, then rename, so a half-copied file never appears.
- **Type prefixes:** `এনআইডি-সামনে`, `এনআইডি-পেছনে`, `জন্ম-নিবন্ধন`, `ছবি`, `অন্যান্য`. Files without a known prefix are listed as *অন্যান্য*.
- **List:** enumerate the folder (skipping `_মুছে-ফেলা` and `.tmp` files), sorted by date added.
- **Thumbnails:**
  - Images: `BitmapImage` with `DecodePixelWidth=240` and `BitmapCacheOption.OnLoad`, so the file isn't kept locked and memory stays small.
  - PDFs: the first page is rendered with the built-in Windows PDF API (`Windows.Data.Pdf`), so no extra library is needed. This requires the target `net10.0-windows10.0.19041.0`, which runs on Windows 10 version 2004 and later.
- **View:** `Process.Start` with `UseShellExecute=true` opens the file in the default Windows viewer.
- **Print:** images go on an A4 `FixedPage`, scaled to fit with the aspect ratio kept. PDF pages are rendered with `Windows.Data.Pdf` at 200 DPI, one page per sheet.
- **Delete:** move the file to the recycle folder, adding a suffix if the name is taken. It's never erased.
- **Drag and drop:** the documents panel accepts `DataFormats.FileDrop` and uses the same checks as **আপলোড**.

### 6.7 Full backup

`BackupService.CreateFullBackup(targetPath)` writes a `.zip` with `System.IO.Compression.ZipFile` (built into .NET):
- the Excel file, read with `FileShare.ReadWrite` so it works even while Excel has it open,
- the whole `কাগজপত্র\` folder, including `_মুছে-ফেলা`.

It runs in the background with a progress bar. The zip is written to a `.tmp` name and renamed when finished.

## 7. User interface

### 7.1 Window

- **Main window:** title "ভাড়ার হিসাব — {বাড়ির নাম}", minimum size 1000×650, and it remembers its size and position.
- **Look:** a teal frame with a large rounded light panel; the selected menu item takes the panel's colour so it flows into it. Pill-shaped buttons, rounded inputs and cards, coloured initial avatars for tenants, status pills, icons from the Windows icon font (Segoe Fluent Icons / Segoe MDL2 Assets). All colours, shapes and fonts live in `Resources/Theme.xaml`, so the look can change without touching any logic.
- **Title bar:** drawn by the app (`WindowChrome`), with its own minimise, maximise and close buttons; the window still drags, snaps and resizes normally. The top bar holds a tenant search (Ctrl+F, Enter opens the matching tenants), today's date and the landlord's avatar.
- **Dashboard extras:** a bar chart of the money collected in each of the last 12 months (click a bar to open that month), a highlight card for what is still owed, and the five most recent payments.
- **Left menu:** ড্যাশবোর্ড, ভাড়াটিয়া, হিসাব, সেটিংস, plus a "ব্যাকআপ নিন" card that makes the full backup.
- **Content area:** the current screen. Back navigation works with the **Alt+←** key and a "← ফিরে যান" (go back) button.
- **Status bar:** the Excel file path, the last-saved time, and messages.
- **Font:** *Nirmala UI*, the Bangla font that ships with every copy of Windows 10 and 11, so screens and printouts look the same on any PC without bundling a font. The base size is 15 px for easy reading.
- **Keyboard:** Enter saves a form, Esc cancels, Ctrl+P prints on the receipt and contract screens.

### 7.2 Screens (behaviour as in the functional spec §3)

| Screen | Main WPF controls |
|---|---|
| Dashboard | Month selector (◀ ▶ buttons), 4 summary cards, `DataGrid` with coloured status badges, a **টাকা জমা** (record payment) button per row |
| Tenant list | Filter (`ComboBox`), search box (name, phone or unit), `DataGrid`. Double-click a row to open the tenant. |
| Tenant details | Info panel, action buttons, payment-history `DataGrid` with receipt and delete buttons, a **documents panel** (`ItemsControl` of thumbnail cards in a `WrapPanel`, with **আপলোড** and **ফোল্ডার খুলুন**, and drag and drop) |
| Tenant add/edit | Form with validation messages beside each field (`INotifyDataErrorInfo`) and a date picker. On *add*, picked documents are held in a list and copied after the tenant is saved and has an ID. |
| Record payment | Month picker, amount (pre-filled), date, method, note |
| Records | Filters, `DataGrid`, total row, Print |
| Settings | Landlord fields, a multi-line contract editor with a placeholder list, file, backup and documents-folder info, **ফোল্ডার খুলুন** (open folder), **সম্পূর্ণ ব্যাকআপ** (full backup) with a progress bar |

**Input:** number fields accept English or Bangla digits. Dates use a `DatePicker` that shows `dd/MM/yyyy`.

### 7.3 Printing

- **Receipt:** a `FixedDocument` with one A4 `FixedPage` holding **two identical copies**, top and bottom, with a dashed cut line between them. The copies are labelled বাড়িওয়ালার কপি (landlord copy) and ভাড়াটিয়ার কপি (tenant copy). The content is listed in the functional spec §3.6.
- **Contract:** a `FlowDocument` with the title, the filled-in paragraphs and the signature block. It's paginated to A4 with 15 mm margins, so long contracts flow onto more pages and the signature block stays together.
- **NID copy with the contract:** if **এনআইডির কপি সংযুক্ত করুন** is ticked, one more A4 page is added after the contract, with the NID front and back images stacked and scaled to fit.
- **Records list:** a `FlowDocument` table.
- **A single document:** see §6.6.
- **Preview:** `PrintPreviewWindow` shows the document in a `DocumentViewer`, with **প্রিন্ট করুন** (print), which opens the standard Windows `PrintDialog`. Choosing "Microsoft Print to PDF" saves a PDF.
- Printed text uses the same built-in Bangla font, so printouts look the same on any PC.

## 8. Bangla formatting (`Bangla.cs`)

| Method | Example |
|---|---|
| `Digits("2026")` | `২০২৬` |
| `Money(125000)` | `৳১,২৫,০০০` (lakh grouping) |
| `Date(2026-12-20)` | `২০/১২/২০২৬` |
| `Month(2026-12)` | `ডিসেম্বর ২০২৬` |
| `Words(125500)` | `এক লক্ষ পঁচিশ হাজার পাঁচশত` (a 0–99 word table, plus শত, হাজার, লক্ষ, কোটি) |
| `ParseNumber("১২,০০০")` | `12000` |

These are covered by unit tests, including 0, 1, 99, 100, 101, 1000, 1 lakh and 1 crore.

## 9. Start-up and shutdown

1. **Single instance:** a named `Mutex`. If the app is already running, the new copy signals the running one to bring its window to the front, then exits.
2. **Paths:** the Excel file, `backup\`, `কাগজপত্র\` and `bhara.log` sit **next to `bhara.exe`**, so copying the folder moves everything.
   **Write check:** create and delete a small test file in the program folder. If that fails (for example, it's under `C:\Program Files`), show the "can't write to this folder" message (functional spec §4.6) and close.
3. If the Excel file is missing, create it (functional spec §1) and open the Settings screen.
4. Load the Excel file. If it's unreadable or a required header is missing, show an error screen explaining how to restore a backup. The app doesn't save anything in this state.
5. **Close the window** to quit. Nothing is ever unsaved, because each save completes before the screen returns. If a form has typed but unsaved changes, the app asks "সংরক্ষণ না করে বন্ধ করবেন?" ("Close without saving?").

## 10. Errors and logging

| Error | What the landlord sees |
|---|---|
| Excel file open in Excel | The Bangla message from the functional spec §8, as a dialog. The form keeps its values. |
| Validation | A red message under the field. Save stays disabled until it's fixed. |
| Missing header or unreadable file | An error screen naming the sheet and column, with backup-restore steps |
| Unexpected error | A Bangla dialog: "একটি সমস্যা হয়েছে" ("a problem occurred"). Full details go to `bhara.log`, and the app keeps running. |

`bhara.log` is plain text, holds errors and warnings only, and is cut back when it passes 1 MB.

## 11. Security and privacy

- **No network access at all.** The app never opens a connection. Tenant data, including NID, phone, email and parents' names, stays in the Excel file on the landlord's PC.
- There are no logins, which matches the scope: anyone using the PC can use the app. The landlord can protect the PC with their Windows password.
- **The Excel file isn't encrypted.** Anyone with the file can read it. Advise keeping backup copies (USB drive, Google Drive) somewhere private.
- **NID and birth-certificate images** in `কাগজপত্র\` aren't encrypted either. They're the most sensitive data the app holds. A full backup `.zip` contains them too, so it should be kept somewhere private.
- Uploaded files are checked by extension, size and file signature (§6.6), and are only ever opened in the default Windows viewer. The app never runs them.

## 12. Building and delivery

**Developer PC (one-time, needs internet):**
- **.NET 10 SDK.** If the `dotnet` on the PATH is older, set `BHARA_DOTNET` to a .NET 10 `dotnet.exe`; the scripts use it.
- Optional: Visual Studio 2026 Community (free) for designing the screens. The SDK alone is enough to build.

**Build:** `.\build.ps1` (build and tests), `.\publish.ps1` (the delivered `.exe`), which runs:
```
dotnet publish src/Bhara -c Release -r win-x64 --self-contained true
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
  -p:EnableCompressionInSingleFile=true -p:DebugType=None
```

This produces **one `bhara.exe` of about 67 MB**, which includes the .NET runtime, so the landlord installs nothing.

**Decided (2026-12-20): self-contained.** The landlord installs nothing.

**Delivered folder:**
```
ভাড়ার-হিসাব\
├─ bhara.exe
├─ ভাড়ার-হিসাব.xlsx        (created on first run if missing)
├─ backup\                (Excel backups, and full-backup .zip files)
├─ কাগজপত্র\              (tenant documents, created on first upload)
└─ ব্যবহার-নির্দেশিকা.pdf   (one-page guide in Bangla)
```

The folder must live somewhere writable, such as `D:\ভাড়ার-হিসাব` or `Documents\ভাড়ার-হিসাব`, **not** `C:\Program Files` (functional spec §4.6).

```
```

Windows SmartScreen may warn about the unsigned `.exe` the first time. Click "More info", then "Run anyway". Code signing costs money and is out of scope.

## 13. Testing

- **Unit (xUnit):** `Bangla`, `RentCalculator` (paid, due, total owed, advance, moved-out cut-off), every accepted date and number form, email check, and contract placeholder filling (including blanks printing as `__________`).
- **Integration**, on a temp folder:
  - create a new file, then add a tenant and a payment, then reload and compare,
  - change the file outside the app, then confirm the app reloads it,
  - hold the file open with `FileShare.Read`, as Excel does, then confirm saving reports the lock and leaves the file unchanged,
  - confirm extra columns and colours survive a save,
  - confirm backups are created and pruned at 200,
  - documents: add JPG, PNG and PDF; refuse a renamed `.exe` and an 11 MB file; rename the tenant and confirm the folder follows; delete moves the file to `_মুছে-ফেলা`,
  - full backup: the `.zip` contains the Excel file and `কাগজপত্র\`, even while the Excel file is held open.
- **Manual:** the 15 acceptance tests in the functional spec §9, done with you, including a real print and a "Print to PDF".

## 14. Build order (once approved)

1. Install the .NET 10 SDK, then create the solution. Spike: ClosedXML round-trip with Bangla sheet names, dates and extra columns.
2. Models, `Bangla`, `RentCalculator`, with unit tests.
3. `ExcelStore`: read, safe save, backup, watcher, plus integration tests.
4. Main window and navigation, then Dashboard and Tenants (list, details, add/edit).
5. Record payment, Receipt, then print preview and printing.
6. Contract, Records, Settings.
7. Documents (upload, thumbnails, view, print, delete, folder rename), the NID page with the contract, and full backup.
8. Single-file publish, user guide, and the acceptance tests with you.

## 15. Open questions for the landlord

1. **Program and file name:** is "ভাড়ার হিসাব" fine?
2. **Payment methods:** is the list in the functional spec §4.2 right? Add or remove any.
3. **Rent due day** in the contract: the 10th of each month?
4. **Receipt:** is two copies on one A4 page right, or would you rather have one copy on a smaller page (A5)?
5. **Utility bills:** fine to leave them in the note for version 1?
6. **Rent increases:** fine with the known limitation in the functional spec §6 for version 1?

Answered: app size: self-contained, with nothing to install (2026-12-20).
