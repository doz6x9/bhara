using System.Globalization;
using System.Windows;
using System.Windows.Threading;
using Bhara.Core;
using Bhara.ViewModels;

namespace Bhara;

public partial class App : Application
{
    private const string MutexName = @"Local\BharaHisab-SingleInstance";
    private const string ActivateEventName = @"Local\BharaHisab-Activate";

    private Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Only one copy at a time: a second start brings the open window to the front.
        _mutex = new Mutex(true, MutexName, out var isFirst);
        if (!isFirst)
        {
            try { EventWaitHandle.OpenExisting(ActivateEventName).Set(); } catch { /* the first copy is closing */ }
            Shutdown();
            return;
        }
        ListenForActivation();

        SetCulture();
        ThemeManager.Init();   // light or dark, as set in Windows

        var paths = AppPaths.ForExe();
        if (!paths.CanWrite())
        {
            Dialogs.Error("এই ফোল্ডারে লেখা যাচ্ছে না। প্রোগ্রামের ফোল্ডারটি D: ড্রাইভ বা Documents-এ সরিয়ে নিন।\n\n" + paths.Root);
            Shutdown();
            return;
        }

        Log.Init(paths.LogFile);
        DispatcherUnhandledException += OnUnhandled;
        AppDomain.CurrentDomain.UnhandledException += (_, args) => Log.Error("Unhandled", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Log.Error("Unobserved task", args.Exception);
            args.SetObserved();
        };

        var services = new AppServices(paths);
        var main = new MainViewModel(services);
        var window = new MainWindow { DataContext = main };
        Backdrop.SetUseMica(window, true);
        Backdrop.Apply(window);
        ThemeManager.Changed += main.OnThemeChanged;
        MainWindow = window;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        window.Show();
        main.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _mutex?.ReleaseMutex(); } catch { /* not owned */ }
        base.OnExit(e);
    }

    /// <summary>Date pickers use dd/MM/yyyy and Bangla month names. Numbers are always formatted by our own code.</summary>
    private static void SetCulture()
    {
        CultureInfo culture;
        try { culture = (CultureInfo)CultureInfo.GetCultureInfo("bn-BD").Clone(); }
        catch (CultureNotFoundException) { culture = (CultureInfo)CultureInfo.GetCultureInfo("en-GB").Clone(); }
        culture.DateTimeFormat.ShortDatePattern = "dd/MM/yyyy";
        culture.DateTimeFormat.DateSeparator = "/";
        culture.NumberFormat = CultureInfo.InvariantCulture.NumberFormat;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    private void ListenForActivation()
    {
        var signal = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
        var thread = new Thread(() =>
        {
            while (signal.WaitOne())
                Dispatcher.BeginInvoke(() =>
                {
                    if (MainWindow is not { } w) return;
                    if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
                    w.Activate();
                    w.Topmost = true;
                    w.Topmost = false;
                    w.Focus();
                });
        })
        { IsBackground = true, Name = "activate-listener" };
        thread.Start();
    }

    private static void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error("Unhandled UI exception", e.Exception);
        Dialogs.Error(e.Exception is BharaException be
            ? be.Message
            : "একটি সমস্যা হয়েছে। বিস্তারিত bhara.log ফাইলে লেখা আছে।");
        e.Handled = true;
    }
}
