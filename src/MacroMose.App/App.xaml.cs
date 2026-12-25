using System.Windows;
using System.Windows.Threading;
using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Engine;
using MacroMose.App.Core.Timing;
using MacroMose.App.Infrastructure;
using MacroMose.App.Interop;
using MacroMose.App.Services;
using MacroMose.App.ViewModels;
using MacroMose.App.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MacroMose.App;

public partial class App : Application
{
    private readonly IHost _host;
    private readonly ILogger<App> _logger;

    public App()
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory
        });

        builder.Logging.AddProvider(new FileLoggerProvider());
        ConfigureServices(builder.Services);

        _host = builder.Build();
        _logger = _host.Services.GetRequiredService<ILogger<App>>();

        RegisterGlobalExceptionHandlers();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Core & Timing
        services.AddSingleton<ITimeProvider, PrecisionTimeProvider>();
        services.AddSingleton<MacroRecorder>();
        services.AddSingleton<MacroPlayer>();
        services.AddSingleton(sp =>
        {
            var hook = sp.GetRequiredService<IMouseHook>();
            var player = sp.GetRequiredService<MacroPlayer>();
            var recorder = sp.GetRequiredService<MacroRecorder>();
            return new MacroTriggerEngine(hook, player, canTrigger: () => !recorder.IsRecording);
        });

        // Win32 Interop
        services.AddSingleton<IMouseHook, LowLevelMouseHook>();
        services.AddSingleton<IKeyboardHook, LowLevelKeyboardHook>();
        services.AddSingleton<IInputSimulator, SendInputSimulator>();
        services.AddSingleton<IHotkeyManager, GlobalHotkeyManager>();

        // Infrastructure
        services.AddSingleton<IMacroRepository, JsonMacroRepository>();
        services.AddSingleton<IAppSettingsStore, AppSettingsStore>();

        // App Services
        services.AddSingleton<IAppInfoService, AppInfoService>();
        services.AddSingleton<IDialogService, WpfDialogService>();
        services.AddSingleton<ICrosshairOverlayService, CrosshairOverlayService>();
        services.AddSingleton<SystemTrayService>();

        // ViewModels
        services.AddSingleton<CrosshairViewModel>();
        services.AddSingleton<MainViewModel>();

        // Views
        services.AddSingleton<MainWindow>();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _host.Start();

        _logger.LogInformation("MacroMose started.");

        MainViewModel viewModel = _host.Services.GetRequiredService<MainViewModel>();
        MainWindow mainWindow = _host.Services.GetRequiredService<MainWindow>();
        SystemTrayService trayService = _host.Services.GetRequiredService<SystemTrayService>();
        trayService.AttachHandlers(
            openWindow: mainWindow.RestoreFromTray,
            exitApp: () =>
            {
                mainWindow.AllowClose();
                Shutdown();
            });

        SessionEnding += (_, _) =>
        {
            mainWindow.AllowClose();
            Shutdown();
        };

        mainWindow.Show();

        try
        {
            await viewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không thể khởi tạo dữ liệu ứng dụng.");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _logger.LogInformation("MacroMose exiting with code {ExitCode}.", e.ApplicationExitCode);

        try
        {
            _host.Services.GetService<MacroPlayer>()?.Stop();
            _host.Services.GetService<MacroTriggerEngine>()?.Dispose();
            _host.Services.GetService<MacroRecorder>()?.Dispose();
            _host.Services.GetService<SystemTrayService>()?.Dispose();
            _host.Services.GetService<ICrosshairOverlayService>()?.Dispose();
            _host.Services.GetService<IHotkeyManager>()?.Dispose();
            _host.Services.GetService<IKeyboardHook>()?.Dispose();
            _host.Services.GetService<IMouseHook>()?.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Lỗi trong quá trình giải phóng tài nguyên.");
        }
        finally
        {
            _host.StopAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            _host.Dispose();
        }

        base.OnExit(e);
    }

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _logger.LogError(e.Exception, "Unhandled UI dispatcher exception.");

        try
        {
            _host.Services.GetService<MacroPlayer>()?.Stop();
            _host.Services.GetService<IKeyboardHook>()?.Stop();
            _host.Services.GetService<IMouseHook>()?.Stop();
        }
        catch
        {
            // Ignore cleanup errors while handling crash.
        }

        MessageBox.Show(
            $"Đã xảy ra lỗi không mong muốn:\n{e.Exception.Message}",
            "MacroMose",
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        e.Handled = true;
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            _logger.LogCritical(exception, "Unhandled domain exception (IsTerminating={IsTerminating}).", e.IsTerminating);
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _logger.LogError(e.Exception, "Unobserved task exception.");
        e.SetObserved();
    }
}
