using System;
using System.IO;
using Avalonia;
using GTFO_GUIEditor.Services;
using Microsoft.Win32;
using Velopack;

namespace GTFO_GUIEditor;

class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            AppLog.Error("Unhandled exception; the application will terminate.", e.ExceptionObject as Exception);
        System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, e) =>
            AppLog.Error("Unobserved task exception.", e.Exception);

        VelopackApp.Build()
            .OnAfterInstallFastCallback(RegisterFileAssociation)
            .OnAfterUpdateFastCallback(RegisterFileAssociation)
            .OnBeforeUninstallFastCallback(UnregisterFileAssociation)
            .Run();

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    private static void RegisterFileAssociation(SemanticVersion _)
    {
        try
        {
            using RegistryKey? classesRoot = Registry.CurrentUser.CreateSubKey(@"Software\Classes", writable: true);
            if (classesRoot == null)
            {
                return;
            }
            FileAssociationService.Register(classesRoot, Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "GTFO_GUIEditor.exe"));
        }
        catch (Exception ex)
        {
            // File association registration must not prevent the application from starting.
            AppLog.Warn("Failed to register the .rundown file association.", ex);
        }
    }

    private static void UnregisterFileAssociation(SemanticVersion _)
    {
        try
        {
            using RegistryKey? classesRoot = Registry.CurrentUser.CreateSubKey(@"Software\Classes", writable: true);
            if (classesRoot == null)
            {
                return;
            }
            FileAssociationService.Unregister(classesRoot, Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "GTFO_GUIEditor.exe"));
        }
        catch (Exception ex)
        {
            // Uninstallation must continue if file association cleanup fails.
            AppLog.Warn("Failed to remove the .rundown file association.", ex);
        }
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}