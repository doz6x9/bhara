using Bhara.Core.Models;

namespace Bhara.Core;

public enum RentState { Paid, Partial, Unpaid }

/// <summary>Paid, due and total owed (functional spec §6).</summary>
public static class RentCalculator
{
    /// <summary>True if rent is charged for this month: on or after the start month and, for a tenant who moved out, not after the move-out month.</summary>
    public static bool IsBillable(Tenant tenant, YearMonth month)
    {
        if (month < YearMonth.From(tenant.Start)) return false;
        if (tenant.Status == TenantStatus.MovedOut && tenant.MovedOut is { } movedOut && month > YearMonth.From(movedOut))
            return false;
        return true;
    }

    public static long PaidFor(IEnumerable<Payment> payments, string tenantId, YearMonth month) =>
        payments.Where(p => p.Month == month && SameId(p.TenantId, tenantId)).Sum(p => p.Amount);

    public static long TotalPaid(IEnumerable<Payment> payments, string tenantId) =>
        payments.Where(p => SameId(p.TenantId, tenantId)).Sum(p => p.Amount);

    /// <summary>Rent still due for one month (never below zero).</summary>
    public static long DueFor(Tenant tenant, IEnumerable<Payment> payments, YearMonth month) =>
        IsBillable(tenant, month) ? Math.Max(0, tenant.Rent - PaidFor(payments, tenant.Id, month)) : 0;

    /// <summary>
    /// Total owed from the start month up to <paramref name="upTo"/> (inclusive):
    /// rent × billable months − payments for those months. Negative means advance.
    /// Known limitation: the current rent is used for every month.
    /// </summary>
    public static long Balance(Tenant tenant, IEnumerable<Payment> payments, YearMonth upTo)
    {
        var start = YearMonth.From(tenant.Start);
        var end = upTo;
        if (tenant.Status == TenantStatus.MovedOut && tenant.MovedOut is { } movedOut)
            end = YearMonth.Min(end, YearMonth.From(movedOut));

        long months = end >= start ? end.Index - start.Index + 1 : 0;
        var paid = payments.Where(p => p.Month <= upTo && SameId(p.TenantId, tenant.Id)).Sum(p => p.Amount);
        return tenant.Rent * months - paid;
    }

    public static RentState State(long rent, long paid) =>
        paid >= rent ? RentState.Paid : paid > 0 ? RentState.Partial : RentState.Unpaid;

    public static string StateLabel(RentState state) => state switch
    {
        RentState.Paid => "পরিশোধিত",
        RentState.Partial => "আংশিক",
        _ => "বাকি",
    };

    /// <summary>"৳৫,০০০" when owed, "অগ্রিম ৳২,০০০" when paid ahead, "৳০" when even.</summary>
    public static string BalanceText(long balance) =>
        balance < 0 ? "অগ্রিম " + Bangla.Money(-balance) : Bangla.Money(balance);

    /// <summary>The oldest month that isn't fully paid; if all are paid, the current month (or the start month if that's later).</summary>
    public static YearMonth SuggestMonth(Tenant tenant, IEnumerable<Payment> payments, YearMonth today)
    {
        var list = payments as IList<Payment> ?? payments.ToList();
        var start = YearMonth.From(tenant.Start);
        var end = today;
        if (tenant.Status == TenantStatus.MovedOut && tenant.MovedOut is { } movedOut)
            end = YearMonth.Min(end, YearMonth.From(movedOut));

        for (var m = start; m <= end; m = m.AddMonths(1))
            if (PaidFor(list, tenant.Id, m) < tenant.Rent) return m;

        return YearMonth.Max(today, start);
    }

    private static bool SameId(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
