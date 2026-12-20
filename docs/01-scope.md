# ভাড়ার হিসাব (Bhara Hisab): Scope

Status: **draft for review**. Nothing is built until this is approved.

## 1. Purpose

A small **offline** program for one landlord to keep tenant and rent records on their own Windows PC, in **Bangla**, with the data stored in an **Excel file** that the landlord can also open and edit directly.

It replaces MicroRealEstate, which was too heavy for these needs: 10 Docker containers, about 1.5 GB of RAM and 6 GB of disk, and English only.

## 2. Users

| User | What they do |
|---|---|
| Landlord (one person) | Uses the program on their own PC. The only user. |
| Tenant | Never uses the program. Receives printed receipts and a printed contract. |

There are no logins, accounts or passwords. Whoever can use the PC can use the program.

## 3. In scope (version 1)

1. **Tenants:** add, edit, view, and mark as "moved out". Tenants are never deleted, so their history is kept.
2. **Rent payments:** record a payment (full or partial) against a tenant and a month. Delete a payment entered by mistake.
3. **Records:**
   - A monthly overview of who paid, who paid partly, who hasn't paid, and the totals.
   - Each tenant's full payment history and total amount owed.
   - A list of all payments, filtered by month and/or tenant.
4. **Printed receipt:** generated for each payment on A4, with two copies on one page (landlord copy and tenant copy). The amount is written in Bangla words.
5. **Printed contract:** a fixed rental agreement with the tenant's details filled in automatically. The contract text can be edited.
6. **Excel file as the only data store:** the program reads it on every screen and writes to it on every save. The landlord can open and edit it in Excel, and the program picks up those changes.
7. **Automatic backup** of the Excel file before every change.
8. **Bangla everywhere:** screens, receipts, contract, dates (২০/১২/২০২৬), month names (ডিসেম্বর ২০২৬), Taka amounts (৳১২,০০০) and Bangla digits.
9. **Fully offline:** no internet needed to install or run. A single self-contained `.exe` plus the Excel file, with nothing to install.
10. **Tenant documents:** upload NID pictures (front and back), birth certificates, a tenant photo, or other papers (JPG, PNG or PDF). They're stored in a separate folder per tenant, inside a `কাগজপত্র` folder that the program creates next to `bhara.exe`. They can be viewed, printed or deleted (deleted files go to a recycle folder), and the NID can be attached to the printed contract.
11. **Full backup:** one `.zip` with the Excel file and all documents, made on request.

## 4. Out of scope (version 1)

These are deliberately left out. Each could be added later.

- Tenant portal, tenant logins, or any use by tenants
- Email, SMS or WhatsApp reminders
- Online payments (bKash API, cards). bKash or Nagad can still be recorded as the *method* of a payment.
- Multiple landlords, multiple users, or user permissions
- Use from a phone or another computer, and cloud sync
- Utility bills (electricity, gas, water) as separate charges. They can be written in a payment's note.
- Rent changes with history. When rent changes, the new amount is used from then on. See the known limitation in the functional spec, §6.
- Expenses, repairs and maintenance tracking
- Reports exported as PDF or Excel. Printing to PDF from the print dialog covers this.
- Languages other than Bangla
- Scanning straight from a scanner or webcam. Scan or photograph with the phone or scanner's own app first, then upload the file.
- Encrypting the Excel file or the documents

## 5. Constraints

| Constraint | Decision |
|---|---|
| Platform | Windows 10/11, 64-bit |
| Language | C# on .NET 10 (LTS), WPF desktop app (decided by the landlord; replaces the earlier Rust plan) |
| Internet | Not needed to run. Only needed once by the developer to download build tools and libraries. |
| Data | One `.xlsx` file on the landlord's PC. No database. |
| Install | None for the landlord. Copy the folder and double-click `bhara.exe`. |
| Printer | Any printer Windows can use, or "Save as PDF" |

## 6. Success criteria

Version 1 is done when the landlord can do all of this with no help:

1. Double-click `bhara.exe` and see the Bangla home screen within 3 seconds.
2. Add a tenant, record their rent, and print a two-copy receipt.
3. See at a glance who has and hasn't paid for any month.
4. Print a filled-in contract for any tenant.
5. Open the Excel file in Excel, change a tenant's phone number, save, and see the change in the program.
6. Recover yesterday's data from the `backup` folder.

## 7. Risks

| Risk | Mitigation |
|---|---|
| The Excel file is open in Excel while the program saves (Windows locks it) | Detect the lock and show a clear Bangla message: "Close the file in Excel, then try again." Never half-write the file. |
| The landlord breaks the file's layout in Excel (renames a header, deletes a sheet) | Columns are found by header name, not position. Missing sheets are recreated. A broken file is reported, never overwritten. Backups exist. |
| The PC's disk fails or the PC is lost | Backups are on the same disk, so this is **not** covered. Advise copying the folder to a USB drive or Google Drive regularly. |
| Editing an existing Excel file could damage the landlord's formatting | Use ClosedXML, a mature .NET library. The first build step tests a round-trip with Bangla sheet names, dates and extra columns (technical design §14). |
| Bangla text in print looks different on other PCs | A Bangla font is bundled in the program, so print output is the same everywhere. |

## 8. Delivery

1. These three documents are approved: scope, functional spec, technical design.
2. Build version 1.
3. The landlord tests with sample data, and we fix what they find.
4. Hand over `bhara.exe`, an empty Excel file and a one-page guide in Bangla.
