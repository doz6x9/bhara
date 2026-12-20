using System.Globalization;

namespace Bhara.Core.Models;

/// <summary>Everything read from the Excel file.</summary>
public sealed class Book
{
    public List<Tenant> Tenants { get; } = [];
    public List<Payment> Payments { get; } = [];
    public Settings Settings { get; set; } = new();
    public List<string> Contract { get; set; } = [];

    /// <summary>Rows that couldn't be read. They stay untouched in the file and are listed on the Dashboard.</summary>
    public List<string> Warnings { get; } = [];

    /// <summary>Highest "T###" number seen in the file, including rows with problems, so IDs are never reused.</summary>
    public int MaxTenantNumber { get; set; }

    /// <summary>Highest receipt number seen in the file, including rows with problems.</summary>
    public int MaxReceiptNo { get; set; }

    /// <summary>Excel rows of payments deleted since the file was read; the writer removes them.</summary>
    internal List<int> DeletedPaymentRows { get; } = [];

    public Tenant? FindTenant(string id) =>
        Tenants.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));

    public Payment? FindPayment(int receiptNo) => Payments.FirstOrDefault(p => p.ReceiptNo == receiptNo);

    public string NextTenantId() => "T" + (MaxTenantNumber + 1).ToString("D3", CultureInfo.InvariantCulture);

    public int NextReceiptNo() => Math.Max(Settings.NextReceiptNo, MaxReceiptNo + 1);

    /// <summary>Gives the tenant a new ID and adds it.</summary>
    public Tenant AddTenant(Tenant tenant)
    {
        tenant.Id = NextTenantId();
        tenant.Row = 0;
        MaxTenantNumber++;
        Tenants.Add(tenant);
        return tenant;
    }

    /// <summary>Gives the payment the next receipt number and adds it. Numbers are never reused.</summary>
    public Payment AddPayment(Payment payment)
    {
        payment.ReceiptNo = NextReceiptNo();
        payment.Row = 0;
        MaxReceiptNo = payment.ReceiptNo;
        Settings.NextReceiptNo = payment.ReceiptNo + 1;
        Payments.Add(payment);
        return payment;
    }

    public bool RemovePayment(int receiptNo)
    {
        var payment = FindPayment(receiptNo);
        if (payment is null) return false;
        Payments.Remove(payment);
        if (payment.Row > 0) DeletedPaymentRows.Add(payment.Row);
        Settings.NextReceiptNo = Math.Max(Settings.NextReceiptNo, MaxReceiptNo + 1);
        return true;
    }
}
