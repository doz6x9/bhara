# ভাড়ার হিসাব: Functional Specification

Status: **draft for review**. This describes *what* the program does and what the landlord sees. How it is built is in `03-technical-design.md`.

Bangla text shown in this document is the actual screen text. English in brackets is only for the reviewer.

---

## 1. Starting and stopping

- **Start:** double-click `bhara.exe`. The program opens as a normal Windows window on the Dashboard.
- **Stop:** close the window. If a form has unsaved typing, the program asks "সংরক্ষণ না করে বন্ধ করবেন?" ("Close without saving?").
- **Already running:** double-clicking again brings the open window to the front. It does not start a second copy.
- **Excel edited while the program is open:** when the landlord saves the file in Excel, the program reloads it by itself within a second or two and refreshes the screen.
- **First start:** if the Excel file doesn't exist, the program creates it with empty sheets, the default contract text, and blank landlord settings, then opens the **Settings** screen so the landlord fills in their details.

## 2. Navigation

A menu on the left side of the window, always visible:

| Menu | Screen |
|---|---|
| ড্যাশবোর্ড (Dashboard) | Monthly overview, the home screen |
| ভাড়াটিয়া (Tenants) | Tenant list |
| হিসাব (Records) | All payments |
| সেটিংস (Settings) | Landlord details and contract text |

The house name (from Settings) appears in the window title. The program notices when the Excel file is saved in Excel and refreshes the screen by itself, so edits made in Excel show up without restarting.

---

## 3. Screens

### 3.1 Dashboard: ড্যাশবোর্ড

Shows the rent status of one month. The default is the current month.

- **Month selector:** a ◀ button for the previous month, the month name (for example ডিসেম্বর ২০২৬), and a ▶ button for the next month.
- **Summary cards:**
  - মোট ভাড়া (total rent due this month)
  - আদায় হয়েছে (collected this month)
  - বাকি আছে (still due this month)
  - Count: X জন পরিশোধিত, Y জন আংশিক, Z জন বাকি (paid, partly paid, unpaid)
- **Table:** one row per tenant who is *active* and whose start date is on or before this month:

| Column | Meaning |
|---|---|
| ফ্ল্যাট | Unit |
| নাম | Name (click to open the tenant) |
| মাসিক ভাড়া | Monthly rent |
| জমা | Paid for this month |
| বাকি | Rent minus paid for this month, never below 0 |
| অবস্থা | Badge: **পরিশোধিত** (green, paid in full), **আংশিক** (amber, partly paid), **বাকি** (red, nothing paid) |
| মোট বকেয়া | Total owed from the start date up to this month (see §6) |
| (button) | **টাকা জমা** opens Record Payment for this tenant and month |

- Sorted by unit, then by name.
- **Empty state:** "এখনো কোনো ভাড়াটিয়া যোগ করা হয়নি" ("No tenants added yet") with a **নতুন ভাড়াটিয়া** (New tenant) button.

### 3.2 Tenant list: ভাড়াটিয়া

- A filter with three options: **বর্তমান** (current, the default), **চলে গেছেন** (moved out), **সবাই** (all).
- A **নতুন ভাড়াটিয়া** (New tenant) button.
- Table columns: ফ্ল্যাট, নাম, ফোন, মাসিক ভাড়া, শুরুর তারিখ, মোট বকেয়া, অবস্থা. Click a row to open that tenant.

### 3.3 Tenant details: ভাড়াটিয়ার বিবরণ

- **Information card:** all tenant fields from §4.1.
- **Buttons:**
  - **টাকা জমা** (record payment)
  - **সম্পাদনা** (edit)
  - **চুক্তিপত্র প্রিন্ট** (print contract)
  - **চলে গেছেন হিসেবে চিহ্নিত করুন** (mark as moved out), or **আবার সক্রিয় করুন** (make active again) for a tenant who has moved out
- **Totals:** মোট জমা (total ever paid), মোট বকেয়া (total owed up to the current month).
- **Payment history**, newest first: রসিদ নং, ভাড়ার মাস, টাকা, জমার তারিখ, মাধ্যম, নোট. Each row has a **রসিদ** (print receipt again) button and a **মুছুন** (delete) button.
- **Documents (কাগজপত্র):** see §3.11.

### 3.4 Add or edit tenant: নতুন ভাড়াটিয়া / তথ্য সম্পাদনা

The form uses the fields in §4.1. On the *add* form, documents can be chosen with the same **আপলোড** (upload) button as in §3.11. They're copied into the tenant's folder when the form is saved.

- **সংরক্ষণ** (save) saves the tenant and opens Tenant details.
- **বাতিল** (cancel) goes back without saving.

### 3.5 Record payment: টাকা জমা

The tenant's name and unit are shown and can't be changed here.

| Field | Default | Rule |
|---|---|---|
| ভাড়ার মাস (rent month) | The oldest month that isn't fully paid, from the start date to now. If every month is paid, the current month. | Required |
| টাকার পরিমাণ (amount) | What is still due for that month. Updates when the month changes. | Required, more than 0 |
| জমার তারিখ (date paid) | Today | Required |
| মাধ্যম (method) | হাতে নগদ (cash) | One of the methods in §4.2 |
| নোট (note) | Empty | Optional, up to 200 characters |

- Paying more than the month's rent is allowed. The extra counts as advance in মোট বকেয়া.
- Paying the same month more than once is allowed, as partial payments.
- **সংরক্ষণ ও রসিদ প্রিন্ট** (save and print receipt) saves the payment and opens the receipt.

### 3.6 Receipt: রসিদ (print)

Opened after saving a payment, or from **রসিদ** in any history list.

- The receipt opens in a **print preview** window. **প্রিন্ট করুন** (print) opens the Windows print dialog, where the landlord can pick a printer or "Microsoft Print to PDF" to save a PDF.
- **Layout:** A4 portrait with **two identical copies**, one on each half of the page, separated by a dashed cut line. The top copy is labelled "বাড়িওয়ালার কপি" (landlord copy), the bottom "ভাড়াটিয়ার কপি" (tenant copy).
- **Each copy contains:**
  - House name, house address, and landlord name and phone (from Settings)
  - The title **ভাড়া আদায়ের রসিদ** (rent receipt)
  - রসিদ নং: ০০০১২ and তারিখ: ২০/১২/২০২৬
  - ভাড়াটিয়ার নাম and ফ্ল্যাট/ইউনিট
  - ভাড়ার মাস: ডিসেম্বর ২০২৬
  - টাকার পরিমাণ: ৳১২,০০০
  - কথায়: বারো হাজার টাকা মাত্র (the amount in Bangla words)
  - পরিশোধের মাধ্যম (payment method)
  - এই মাসের বাকি (still due this month), shown only if more than 0
  - নোট, shown only if there is one
  - Signature lines for ভাড়াটিয়ার স্বাক্ষর (tenant's signature) and বাড়িওয়ালার স্বাক্ষর (landlord's signature)

### 3.7 Contract: চুক্তিপত্র (print)

- The title **বাড়ি ভাড়ার চুক্তিপত্র** (house rental agreement), then the contract paragraphs from Settings with the placeholders (§5) filled in.
- At the bottom, four signature lines: বাড়িওয়ালা (landlord), ভাড়াটিয়া (tenant), সাক্ষী ১ (witness 1), সাক্ষী ২ (witness 2).
- A **প্রিন্ট করুন** (print) button. The page is A4 portrait and can run to several pages.
- If a placeholder's value is empty (for example, no NID entered), a blank line `__________` is printed so it can be filled in by hand.

### 3.8 Records: হিসাব

- **Filters:** month (or "সব মাস", all months) and tenant (or "সবাই", everyone). The default is the current month and everyone.
- **Table:** রসিদ নং, জমার তারিখ, ভাড়াটিয়া, ফ্ল্যাট, ভাড়ার মাস, টাকা, মাধ্যম, নোট, plus the **রসিদ** and **মুছুন** buttons.
- **Footer:** মোট (the total of the rows shown) and the number of payments.
- A **প্রিন্ট করুন** button prints the filtered list.

### 3.9 Settings: সেটিংস

- **Fields:**
  - বাড়িওয়ালার নাম (landlord name)
  - বাড়িওয়ালার ফোন (landlord phone)
  - বাড়ির নাম (house name)
  - বাড়ির ঠিকানা (house address)
- **Contract text:** a large text box with one paragraph per block, and a blank line between paragraphs. The list of placeholders (§5) is shown beside it.
- **Information** (read-only):
  - Where the Excel file is, with an **ফোল্ডার খুলুন** (open folder) button
  - Where the backups are, and how many there are
  - Where the documents folder is, and how much space it uses
- **সংরক্ষণ** (save).
- **সম্পূর্ণ ব্যাকআপ** (full backup): see §3.10.

### 3.10 Full backup: সম্পূর্ণ ব্যাকআপ

The automatic backups (§4.4) cover only the Excel file. The documents (§3.11) can be large, so they're backed up only on request.

- A **সম্পূর্ণ ব্যাকআপ তৈরি করুন** (create full backup) button in Settings makes one `.zip` file containing the Excel file and the whole documents folder.
- It's saved as `backup\সম্পূর্ণ-ব্যাকআপ-2026-12-20_21-30-05.zip`. The landlord can also choose a different place, such as a USB drive.
- When finished, the program shows the file's location and size, with an **ফোল্ডার খুলুন** (open folder) button.
- Full backups are never deleted automatically.

### 3.11 Documents: কাগজপত্র (NID, birth certificate)

A section on the Tenant details screen for scanned or photographed papers.

- **আপলোড** (upload) opens the Windows file picker. The landlord picks one or more files, then chooses a **document type** for them:

  | Type | Bangla |
  |---|---|
  | NID, front side | এনআইডি (সামনে) |
  | NID, back side | এনআইডি (পেছনে) |
  | Birth certificate | জন্ম নিবন্ধন সনদ |
  | Tenant photo | ভাড়াটিয়ার ছবি |
  | Other | অন্যান্য |

- Files can also be **dragged** from Explorer onto the section.
- **Allowed files:** JPG, JPEG, PNG and PDF, up to 10 MB each. Anything else is refused with a message.
- The file is **copied** into the tenant's own folder (§4.5). The original stays where it was.
- **Each document is shown as a card:** a thumbnail (a PDF icon for PDFs), the type, and the date added. Each card has:
  - **দেখুন** (view): opens the file in Windows' default viewer
  - **প্রিন্ট** (print): prints it on A4, scaled to fit
  - **মুছুন** (delete): asks first, then moves the file to the recycle folder (§4.5). Nothing is permanently erased by the program.
- **ফোল্ডার খুলুন** (open folder) opens the tenant's documents folder in Explorer.
- Documents stay when a tenant is marked as moved out.
- **Contract print option:** a tick box in the contract preview, **এনআইডির কপি সংযুক্ত করুন** (attach NID copy), adds a last page with the NID front and back images, if there are any.

---

## 4. Data

### 4.1 Tenant fields

| Field | Bangla label | Required | Notes |
|---|---|---|---|
| ID | আইডি | auto | `T001`, `T002`, … Never reused or changed. |
| Name | নাম | **yes** | |
| Father's name | পিতার নাম | no | Printed in the contract |
| Mother's name | মাতার নাম | no | Printed in the contract |
| Phone | ফোন | no | |
| Email | ইমেইল | no | Stored only. The program never sends email. Must look like an email address (`name@example.com`) if filled in. |
| NID number | এনআইডি নম্বর | no | |
| Unit | ফ্ল্যাট/ইউনিট | no | Free text, for example `৩-বি` or `Ground floor` |
| Monthly rent | মাসিক ভাড়া | **yes** | Whole Taka, 0 or more |
| Deposit | জামানত | no | Whole Taka |
| Start date | শুরুর তারিখ | **yes** | Rent is counted from this month |
| Permanent address | স্থায়ী ঠিকানা | no | |
| Status | অবস্থা | auto | আছেন (active) or চলে গেছেন (moved out) |
| Move-out date | চলে যাওয়ার তারিখ | no | Set when marked as moved out. Rent stops being counted after this month. |
| Note | নোট | no | |

### 4.2 Payment fields

| Field | Bangla label | Notes |
|---|---|---|
| Receipt number | রসিদ নং | Auto, 1, 2, 3, … Never reused, even after a payment is deleted. |
| Tenant ID | ভাড়াটিয়া আইডি | Links the payment to a tenant |
| Tenant name | ভাড়াটিয়ার নাম | A copy for readability in Excel. Updated if the tenant is renamed. |
| Rent month | ভাড়ার মাস | Year and month |
| Amount | টাকার পরিমাণ | Whole Taka, more than 0 |
| Date paid | জমার তারিখ | |
| Method | মাধ্যম | হাতে নগদ (cash), বিকাশ (bKash), নগদ-মোবাইল (Nagad), রকেট (Rocket), ব্যাংক (bank), অন্যান্য (other) |
| Note | নোট | |

### 4.3 The Excel file: what the landlord sees

The file is `ভাড়ার-হিসাব.xlsx`, kept next to `bhara.exe`. It has four sheets:

| Sheet | Contents |
|---|---|
| ভাড়াটিয়া | One row per tenant. Bangla column headers as in §4.1. |
| পেমেন্ট | One row per payment. Bangla column headers as in §4.2. |
| সেটিংস | Two columns: বিষয় (setting) and তথ্য (value). One row per setting. |
| চুক্তিপত্র | One column. One contract paragraph per row. |

Rules for editing the file in Excel:
- Rows and columns can be reordered, cells can be coloured, and columns can be widened. The program finds columns by their **header text**.
- **Do not rename the headers or the sheets.** If a required header is missing, the program shows which one and refuses to save, so nothing is lost.
- Extra columns added by the landlord are kept untouched.
- Dates can be typed as Excel dates or as `20/12/2026`. Amounts can use English or Bangla digits.
- **Close the file in Excel before saving anything in the program.**

### 4.4 Backups

- Before every save, the current file is copied to `backup\ভাড়ার-হিসাব-2026-12-20_21-30-05.xlsx`.
- The newest 200 backups are kept, and older ones are deleted automatically.
- **To restore:** close the program, copy a backup over `ভাড়ার-হিসাব.xlsx`, and start the program again. This is described in the user guide.
- These backups do **not** include documents. Use a full backup (§3.10) for those.

### 4.5 Documents: where files are kept

Documents are stored in folders the program creates **inside its own folder**, next to `bhara.exe`:

```
ভাড়ার-হিসাব\                         ← the program folder
├─ bhara.exe
├─ ভাড়ার-হিসাব.xlsx
├─ backup\
└─ কাগজপত্র\                          ← created automatically
   ├─ T001 - রহিম উদ্দিন\              ← one folder per tenant, created on first upload
   │  ├─ এনআইডি-সামনে_2026-12-20_213005.jpg
   │  ├─ এনআইডি-পেছনে_2026-12-20_213010.jpg
   │  └─ জন্ম-নিবন্ধন_2026-12-21_101500.pdf
   ├─ T002 - করিম মিয়া\
   └─ _মুছে-ফেলা\                     ← deleted documents (recycle folder)
      └─ T001\…
```

- **Folder name:** the tenant ID, then the name. If the tenant is renamed, the folder is renamed too. The program always finds the folder by its **ID**, so the name part can change safely. Characters Windows doesn't allow in folder names (`\ / : * ? " < > |`) are replaced with `-`.
- **File name:** the document type, then the date and time it was added. The original file name isn't kept, but the extension is.
- **The folder is the record.** There's no Excel sheet for documents. Files the landlord copies into a tenant's folder by hand also appear in the program. Their type is read from the start of the file name, and anything unrecognised is listed as অন্যান্য (other).
- **Deleting a document** moves it into `_মুছে-ফেলা`, where it can be recovered by hand. The program never erases it.
- **The NID and birth-certificate images are sensitive.** They aren't encrypted. Anyone who can open the folder can see them, so the PC should have a Windows password.

### 4.6 Where to put the program folder

- Everything is created inside the program's folder: the Excel file, `backup\` and `কাগজপত্র\`. So the folder must be somewhere the landlord can write to, such as `D:\ভাড়ার-হিসাব` or `Documents\ভাড়ার-হিসাব`.
- **Not in `C:\Program Files`.** Windows blocks normal programs from writing there. On start, the program tests that it can write to its folder. If it can't, it shows: "এই ফোল্ডারে লেখা যাচ্ছে না। প্রোগ্রামের ফোল্ডারটি D: ড্রাইভ বা Documents-এ সরিয়ে নিন।" ("Can't write to this folder. Move the program folder to the D: drive or Documents.")
- To move the program to another PC, copy the whole folder. Everything goes with it.

---

## 5. Contract placeholders

These can be used anywhere in the contract text. They are filled in when printing.

| Placeholder | Filled with |
|---|---|
| `{বাড়িওয়ালার নাম}` | Landlord name |
| `{বাড়িওয়ালার ফোন}` | Landlord phone |
| `{বাড়ির নাম}` | House name |
| `{বাড়ির ঠিকানা}` | House address |
| `{ভাড়াটিয়ার নাম}` | Tenant name |
| `{পিতার নাম}` | Tenant's father's name |
| `{মাতার নাম}` | Tenant's mother's name |
| `{ভাড়াটিয়ার ফোন}` | Tenant phone |
| `{ইমেইল}` | Tenant email |
| `{এনআইডি}` | Tenant NID |
| `{স্থায়ী ঠিকানা}` | Tenant permanent address |
| `{ফ্ল্যাট}` | Unit |
| `{মাসিক ভাড়া}` / `{মাসিক ভাড়া কথায়}` | Rent in digits / in words |
| `{জামানত}` / `{জামানত কথায়}` | Deposit in digits / in words |
| `{শুরুর তারিখ}` | Start date |
| `{আজকের তারিখ}` | Date of printing |

### Default contract text

This is a sample only and **not legal advice**. The landlord should check it and edit it in Settings.

1. এই চুক্তিপত্র {আজকের তারিখ} তারিখে বাড়িওয়ালা {বাড়িওয়ালার নাম} (ফোন: {বাড়িওয়ালার ফোন}) এবং ভাড়াটিয়া {ভাড়াটিয়ার নাম}, পিতা: {পিতার নাম}, মাতা: {মাতার নাম} (এনআইডি: {এনআইডি}, ফোন: {ভাড়াটিয়ার ফোন}, স্থায়ী ঠিকানা: {স্থায়ী ঠিকানা})-এর মধ্যে সম্পাদিত হলো।
2. ১. ভাড়ার সম্পত্তি: {বাড়ির নাম}, {বাড়ির ঠিকানা}-এর {ফ্ল্যাট} নম্বর ফ্ল্যাট/ইউনিট।
3. ২. চুক্তির মেয়াদ: {শুরুর তারিখ} তারিখ থেকে এই চুক্তি কার্যকর হবে।
4. ৩. মাসিক ভাড়া: {মাসিক ভাড়া} টাকা (কথায়: {মাসিক ভাড়া কথায়} টাকা মাত্র)। প্রতি মাসের ভাড়া সেই মাসের ১০ তারিখের মধ্যে পরিশোধ করতে হবে।
5. ৪. জামানত: ভাড়াটিয়া {জামানত} টাকা (কথায়: {জামানত কথায়} টাকা মাত্র) জামানত হিসেবে প্রদান করেছেন, যা বাসা ছাড়ার সময় বকেয়া ও ক্ষয়ক্ষতি সমন্বয় করে ফেরত দেওয়া হবে।
6. ৫. বিদ্যুৎ, গ্যাস ও পানির বিল ভাড়াটিয়া নিজে পরিশোধ করবেন।
7. ৬. বাড়িওয়ালার লিখিত অনুমতি ছাড়া ভাড়াটিয়া বাসার কোনো কাঠামোগত পরিবর্তন করতে বা অন্য কাউকে সাবলেট দিতে পারবেন না।
8. ৭. বাসা ছাড়তে চাইলে যেকোনো পক্ষকে কমপক্ষে দুই মাস আগে লিখিত নোটিশ দিতে হবে।
9. ৮. ভাড়াটিয়া বাসা পরিষ্কার-পরিচ্ছন্ন রাখবেন এবং কোনো অবৈধ কাজে বাসা ব্যবহার করবেন না।
10. উপরোক্ত শর্তাবলি পড়ে ও বুঝে উভয় পক্ষ স্বেচ্ছায় এই চুক্তিপত্রে স্বাক্ষর করলেন।

---

## 6. Calculations

- **Paid for a month** is the sum of the tenant's payments whose ভাড়ার মাস is that month.
- **Due for a month** is the monthly rent minus the amount paid for that month, never below 0.
- **Total owed (মোট বকেয়া) up to month M** is:
  `monthly rent × number of months from the start month to M (inclusive)` minus `all payments for months up to M`.
  - For a tenant who moved out, the months stop at the move-out month.
  - A negative result is shown as **অগ্রিম** (advance), for example "অগ্রিম ৳২,০০০".
- **Known limitation:** the *current* monthly rent is used for all past months. If rent was raised, past months are counted at the new rate, so the total owed is too high. Work-around: when raising rent, record the change in the tenant's note. Proper rent history is a possible version 2 feature.
- **Amount in words:** Bangla number words using কোটি, লক্ষ, হাজার and শত, for example ১,২৫,৫০০ is "এক লক্ষ পঁচিশ হাজার পাঁচশত".

## 7. Number and date display

| Item | Shown as |
|---|---|
| Money | ৳১,২৫,০০০ (Bangla digits, lakh-style grouping) |
| Date | ২০/১২/২০২৬ |
| Month | ডিসেম্বর ২০২৬ |
| Receipt number | ০০০১২ (5 digits) |

In form fields, the landlord can type English or Bangla digits. Both are accepted.

## 8. Messages

| Situation | Message (Bangla) | Meaning |
|---|---|---|
| Saved | সংরক্ষণ করা হয়েছে | Saved |
| Excel file open in Excel | এক্সেল ফাইলটি এখন খোলা আছে। ফাইলটি বন্ধ করে আবার "সংরক্ষণ" চাপুন। | Close the file in Excel and press save again. The form keeps what was typed. |
| Required field empty | "{field}" পূরণ করুন | Fill in {field} |
| Email not valid | সঠিক ইমেইল ঠিকানা লিখুন | Enter a valid email address |
| Amount not valid | সঠিক টাকার পরিমাণ লিখুন | Enter a valid amount |
| Delete payment | রসিদ নং {n} মুছে ফেলবেন? এটি আর ফেরানো যাবে না। | Delete receipt n? It can't be undone. The only way back is a backup. |
| Header missing in Excel | এক্সেল ফাইলের "{sheet}" শিটে "{header}" কলামটি পাওয়া যায়নি। | Column not found. Nothing is saved until it's fixed. |
| File unreadable | এক্সেল ফাইলটি পড়া যাচ্ছে না। ব্যাকআপ ফোল্ডার থেকে আগের ফাইলটি ফিরিয়ে আনুন। | Restore from a backup |
| Wrong document file type | শুধু JPG, PNG বা PDF ফাইল আপলোড করা যাবে। | Only JPG, PNG or PDF |
| Document too large | ফাইলটি ১০ MB-এর বেশি বড়। | File is over 10 MB |
| Delete document | এই কাগজটি মুছে ফেলবেন? এটি "_মুছে-ফেলা" ফোল্ডারে সরানো হবে। | It's moved to the recycle folder |
| Program folder not writable | এই ফোল্ডারে লেখা যাচ্ছে না। প্রোগ্রামের ফোল্ডারটি D: ড্রাইভ বা Documents-এ সরিয়ে নিন। | Move the folder (§4.6) |
| Full backup done | সম্পূর্ণ ব্যাকআপ তৈরি হয়েছে: {path} ({size}) | Shows where and how big |

## 9. Acceptance tests

The landlord should be able to do each of these. They become the test checklist.

1. Start the program for the first time. The Excel file and Settings screen appear.
2. Add three tenants. All three show on the Dashboard as বাকি.
3. Record a full payment for one tenant. The receipt shows two copies and the amount in words, and the Dashboard shows পরিশোধিত.
4. Record a partial payment for another tenant. The Dashboard shows আংশিক with the correct বাকি.
5. Print a contract. All placeholders are filled, and blanks print as lines.
6. Open the Excel file, change a phone number, and save. The program shows the new number.
7. With the Excel file open in Excel, try to save a payment. The "close the file" message appears and nothing is lost. Close Excel, save again, and it works.
8. Delete a payment. It disappears, and the receipt number is not reused.
9. Mark a tenant as moved out. They leave the Dashboard and stay in the "চলে গেছেন" list with their history.
10. Restore yesterday's backup by following the guide.
11. Upload an NID front image and a birth-certificate PDF for a tenant. A `কাগজপত্র\T001 - name\` folder appears next to `bhara.exe` with both files, and both show as cards. **দেখুন** opens them.
12. Rename that tenant. The folder is renamed and the documents still show.
13. Delete a document. It moves to `_মুছে-ফেলা` and disappears from the tenant.
14. Print a contract with **এনআইডির কপি সংযুক্ত করুন** ticked. The last page shows the NID images.
15. Create a full backup. The `.zip` contains the Excel file and the `কাগজপত্র` folder.
