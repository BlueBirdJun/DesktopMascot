using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace DesktopMascot;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private static System.Threading.Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Global exception handlers - prevent app from crashing silently
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        // Ensure single instance (static field so GC won't collect)
        _mutex = new System.Threading.Mutex(true, "DesktopMascot_SingleInstance", out var isNew);
        if (!isNew)
        {
            MessageBox.Show("Desktop Mascot is already running!", "Desktop Mascot",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogError("DispatcherUnhandled", e.Exception);
        e.Handled = true; // Prevent crash, keep app alive
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
            LogError("DomainUnhandled", ex);
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        LogError("UnobservedTask", e.Exception);
        e.SetObserved(); // Prevent crash
    }

    private static void LogError(string source, Exception ex)
    {
        try
        {
            var logDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DesktopMascot");
            Directory.CreateDirectory(logDir);
            var logFile = Path.Combine(logDir, "error.log");
            var entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{source}] {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}\n\n";
            File.AppendAllText(logFile, entry);
        }
        catch
        {
            // Logging itself should never crash the app
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
