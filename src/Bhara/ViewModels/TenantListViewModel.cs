using System.Collections.ObjectModel;
using Bhara.Core;
using Bhara.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Bhara.ViewModels;

public sealed record Option<T>(T Value, string Label)
{
    public override string ToString() => Label;
}

public sealed record TenantRow(string Id, string Unit, string Name, string Phone, string Rent, string Start, string Balance, string Status,
    string Initial, System.Windows.Media.Brush AvatarBg, System.Windows.Media.Brush AvatarFg);

/// <summary>ভাড়াটিয়া: tenant list with filter and search (functional spec §3.2).</summary>
public sealed partial class TenantListViewModel(AppServices services, string search = "", bool includeMovedOut = false) : PageBase(services)
{
    public override string Section => "tenants";

    public IReadOnlyList<Option<string>> Filters { get; } =
    [
        new("active", "বর্তমান"),
        new("moved", "চলে গেছেন"),
        new("all", "সবাই"),
    ];

    [ObservableProperty] private Option<string>? filter;
    [ObservableProperty] private string search = search;
    [ObservableProperty] private string summary = "";

    public ObservableCollection<TenantRow> Rows { get; } = [];

    protected override void OnLoad()
    {
        Filter ??= includeMovedOut ? Filters[2] : Filters[0];
        var book = Book;
        var now = YearMonth.Current;
        var query = Bangla.ToLatinDigits(Search.Trim());

        var tenants = book.Tenants.Where(t => Filter.Value switch
        {
            "active" => t.Status == TenantStatus.Active,
            "moved" => t.Status == TenantStatus.MovedOut,
            _ => true,
        });
        if (query.Length > 0)
            tenants = tenants.Where(t =>
                t.Name.Contains(Search.Trim(), StringComparison.CurrentCultureIgnoreCase) ||
                Bangla.ToLatinDigits(t.Phone).Contains(query, StringComparison.OrdinalIgnoreCase) ||
                Bangla.ToLatinDigits(t.Unit).Contains(query, StringComparison.OrdinalIgnoreCase) ||
                t.Unit.Contains(Search.Trim(), StringComparison.CurrentCultureIgnoreCase) ||
                t.Id.Contains(query, StringComparison.OrdinalIgnoreCase));

        Rows.Clear();
        foreach (var t in tenants.OrderBy(t => t.Unit, StringComparer.CurrentCulture).ThenBy(t => t.Name, StringComparer.CurrentCulture))
        {
            var avatar = Avatar.For(t.Id, t.Name);
            Rows.Add(new TenantRow(t.Id, t.Unit, t.Name, t.Phone, Bangla.Money(t.Rent), Bangla.Date(t.Start),
                RentCalculator.BalanceText(RentCalculator.Balance(t, book.Payments, now)), Labels.Status(t.Status),
                avatar.Initial, avatar.AvatarBg, avatar.AvatarFg));
        }

        Summary = $"{Bangla.ToBanglaDigits(Rows.Count)} জন";
    }

    partial void OnFilterChanged(Option<string>? value)
    {
        if (Main is not null) Load();
    }

    partial void OnSearchChanged(string value)
    {
        if (Main is not null) Load();
    }

    [RelayCommand] private void Open(TenantRow? row)
    {
        if (row is not null) Main.Navigate(new TenantDetailViewModel(S, row.Id));
    }

    [RelayCommand] private void NewTenant() => Main.Navigate(new TenantEditViewModel(S, null));
}
