
using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Pc_Cockpit.Data;
using Pc_Cockpit.Factory;
using Pc_Cockpit.Models;
using Pc_Cockpit.Models.Logging;
using Pc_Cockpit.ViewModels;
using Pc_Cockpit.Views;
using System.Threading;
using System.Threading.Tasks;

namespace Pc_Cockpit;

public class App : Application
{
    private CancellationTokenSource? _cts = new();

    private IAppTracker? _trackerService;
    private IGetAppPreferenceData? _getAppPreferenceData;

    public static Task? _activityTask;

    private bool _isShuttingDown;
    private bool _allowWindowClose;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var collection = new ServiceCollection();

        collection.AddSingleton<MainWindowViewModel>();
        collection.AddTransient<HomePageViewModel>();
        collection.AddTransient<ActivityPageViewModel>();
        collection.AddTransient<SettingsPageViewModel>();

        GlobalAppData.dir_and_FileCreate();

        collection.AddSingleton<Func<PageNames, PageViewModel>>(x => name => name switch
        {
            PageNames.Home => x.GetRequiredService<HomePageViewModel>(),
            PageNames.Activity => x.GetRequiredService<ActivityPageViewModel>(),
            PageNames.Settings => x.GetRequiredService<SettingsPageViewModel>(),
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, null)
        });

        collection.AddSingleton<IAppActivityHistory, AppActivityHistory>();
        collection.AddSingleton<IAppTracker, AppTracker>();
        collection.AddSingleton<ErrorLogger>();
        collection.AddSingleton<IGetAppPreferenceData, GetAppPreferenceData>();
        collection.AddSingleton<IGpuDataModels, GpuDataModels>();
        collection.AddSingleton<INetworkDataModels, NetworkDataModels>();
        collection.AddSingleton<PageFactory>();
        collection.AddSingleton<ISystemDataProvider, SystemDataProvider>();
        collection.AddSingleton<ISystemInformationProvider, SystemInformationProvider>();

        var services = collection.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = services.GetRequiredService<MainWindowViewModel>()
            };

            _trackerService = services.GetRequiredService<IAppTracker>();

            _getAppPreferenceData =
                services.GetRequiredService<IGetAppPreferenceData>();

            if (_cts != null)
            {
                _trackerService.BeginTracking(_cts);

                _activityTask =
                    _trackerService.WriteActivityData(_cts.Token);
            }

            if (desktop.MainWindow is { } window)
            {
                window.ShowInTaskbar = false;
                window.Hide();

                window.PropertyChanged += (_, e) =>
                {
                    if (e.Property == Window.WindowStateProperty &&
                        e.NewValue is WindowState.Minimized)
                    {
                        window.ShowInTaskbar = false;
                        window.Hide();
                    }
                };

                // Handle the normal window close button.
                window.Closing += async (_, e) =>
                {
                    if (!_allowWindowClose)
                    {
                        e.Cancel = true;
                        await ShutdownAppAsync(desktop);
                    }
                };
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    private async Task ShutdownAppAsync(
        IClassicDesktopStyleApplicationLifetime desktop)
    {
        if (_isShuttingDown)
            return;

        _isShuttingDown = true;

        try
        {
            if (_cts != null && _trackerService != null)
            {
                await _trackerService.StopTracking(_cts);
                _cts = null;
            }

            var prefs = _getAppPreferenceData?.GetPreferencedata();

            if (_trackerService != null &&
                prefs != null &&
                prefs.TryGetValue("DateLimit", out double dateLimit))
            {
               _ = _trackerService.LimitDataStoring(dateLimit, _cts.Token);
            }
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(ShutdownAppAsync));
        }
        finally
        {
            _allowWindowClose = true;
            desktop.Shutdown();
        }
    }

    private void ShowApp_OnClicked(object? sender, EventArgs eventArgs)
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop &&
            desktop.MainWindow is { } window)
        {
            window.Show();
            window.ShowInTaskbar = true;
            window.WindowState = WindowState.Normal;
            window.Activate();
        }
    }

    private async void QuitApp_OnClicked(object? sender, EventArgs eventArgs)
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            await ShutdownAppAsync(desktop);
        }
    }
}
