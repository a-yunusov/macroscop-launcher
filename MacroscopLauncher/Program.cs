using Avalonia;

namespace MacroscopLauncher;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            ErrorLog.Write("Unhandled", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
            ErrorLog.Write("UnobservedTask", e.Exception);

        if (!SingleInstance.TryAcquire())
        {
            SingleInstance.Signal(args.Contains("--settings") ? "settings" : "show");
            return 0;
        }

        App.StartupArgs = args;
        try
        {
            return AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .LogToTrace()
                .StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex) { ErrorLog.Write("Fatal", ex); return 1; }
        finally { SingleInstance.Release(); }
    }
}