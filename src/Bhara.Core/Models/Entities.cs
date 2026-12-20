namespace Bhara.Core.Models;

public enum TenantStatus { Active, MovedOut }

public enum PaymentMethod { Cash, Bkash, Nagad, Rocket, Bank, Other }

/// <summary>One row of the "ভাড়াটিয়া" sheet.</summary>
public sealed class Tenant
{
    /// <summary>Excel row number this tenant came from; 0 for a new tenant not yet saved.</summary>
    public int Row { get; set; }

    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string FatherName { get; set; } = "";
    public string MotherName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Nid { get; set; } = "";
    public string Unit { get; set; } = "";
    /// <summary>Monthly rent in whole Taka.</summary>
    public long Rent { get; set; }
    /// <summary>Deposit in whole Taka.</summary>
    public long Deposit { get; set; }
    public DateOnly Start { get; set; }
    public string Address { get; set; } = "";
    public TenantStatus Status { get; set; } = TenantStatus.Active;
    public DateOnly? MovedOut { get; set; }
    public string Note { get; set; } = "";

    public Tenant Clone() => (Tenant)MemberwiseClone();
}

/// <summary>One row of the "পেমেন্ট" sheet.</summary>
public sealed class Payment
{
    public int Row { get; set; }
    public int ReceiptNo { get; set; }
    public string TenantId { get; set; } = "";
    /// <summary>A copy of the tenant's name so the Excel sheet is readable on its own.</summary>
    public string TenantName { get; set; } = "";
    public YearMonth Month { get; set; }
    /// <summary>Amount in whole Taka.</summary>
    public long Amount { get; set; }
    public DateOnly PaidOn { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public string Note { get; set; } = "";

    public Payment Clone() => (Payment)MemberwiseClone();
}

/// <summary>The "সেটিংস" sheet.</summary>
public sealed class Settings
{
    public string LandlordName { get; set; } = "";
    public string LandlordPhone { get; set; } = "";
    public string HouseName { get; set; } = "";
    public string HouseAddress { get; set; } = "";
    public int NextReceiptNo { get; set; } = 1;
}
