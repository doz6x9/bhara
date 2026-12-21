First release of **ভাড়ার হিসাব (Bhara Hisab)**: an offline Windows app for a landlord to keep tenant and rent records in Bangla, with all data in an Excel file next to the program.

## Download and run

1. Download **`bhara.exe`** below (about 68 MB, self-contained: nothing to install, no internet needed).
2. Put it in a new folder you can write to, such as `D:\ভাড়ার-হিসাব` or `Documents\ভাড়ার-হিসাব` (**not** `C:\Program Files`).
3. Double-click it. On first start it creates `ভাড়ার-হিসাব.xlsx` and asks for your details.
4. Optional: in **সেটিংস**, press **স্টার্ট মেনুতে যোগ করুন** to add it to the Start menu.

Windows may show "Windows protected your PC" because the file isn't code-signed: click **More info**, then **Run anyway**.

Needs Windows 10 (version 2004 or later) or Windows 11, 64-bit.

## What it does

- Tenants with father's and mother's name, phone, email, NID, unit, rent, deposit
- Record full or partial rent payments; print a two-copy A4 receipt with the amount in Bangla words
- Dashboard: who paid this month, total collected and owed, 12-month collection chart
- Print a rental contract with the tenant's details filled in, optionally with the NID copy
- Upload NID pictures and birth certificates into a folder per tenant
- Everything saved in `ভাড়ার-হিসাব.xlsx`, which you can also open and edit in Excel (close it in Excel before saving in the app)
- Automatic backup before every save, plus a full backup `.zip` of the Excel file and all documents
- Windows 11 look with Mica glass; follows Windows' light or dark mode
- Start menu and desktop shortcuts from Settings

## Check the download

SHA-256 of `bhara.exe`:
`{SHA256}`

In PowerShell: `Get-FileHash .\bhara.exe`
