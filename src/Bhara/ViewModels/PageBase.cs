using System.ComponentModel;
using Bhara.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Bhara.ViewModels;

/// <summary>A screen shown in the main window.</summary>
public abstract class PageBase(AppServices services) : ObservableObject
{
    private bool _loading;
    private bool _isDirty;

    protected AppServices S { get; } = services;

    /// <summary>Set by the main window when the page is shown.</summary>
    public MainViewModel Main { get; set; } = null!;

    /// <summary>Which left-menu item is highlighted: dashboard, tenants, records or settings.</summary>
    public abstract string Section { get; }

    /// <summary>The last part of the breadcrumb, e.g. a tenant's name. Empty for the section's own page.</summary>
    public virtual string Title => "";

    /// <summary>True when a form has typed but unsaved changes.</summary>
    public bool IsDirty
    {
        get => _isDirty;
        protected set => SetProperty(ref _isDirty, value);
    }

    /// <summary>Names of properties that count as "the user typed something".</summary>
    protected virtual IReadOnlySet<string> TrackedFields => EmptySet;
    private static readonly IReadOnlySet<string> EmptySet = new HashSet<string>();

    /// <summary>The current data from the Excel file (cached until the file changes).</summary>
    protected Book Book => S.Store.Load();

    /// <summary>Reads data and fills the screen. Called when shown, after Back, and when the Excel file changes.</summary>
    public void Load()
    {
        _loading = true;
        try
        {
            OnLoad();
            IsDirty = false;
        }
        finally
        {
            _loading = false;
        }
    }

    protected abstract void OnLoad();

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!_loading && e.PropertyName is { } name && TrackedFields.Contains(name)) IsDirty = true;
    }
}
