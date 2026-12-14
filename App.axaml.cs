using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Pc_Cockpit.Data;
using Pc_Cockpit.Factory;
using Pc_Cockpit.Models;
using Pc_Cockpit.Models.Logging;
using Pc_Cockpit.ViewModels;
using Pc_Cockpit.Views;

namespace Pc_Cockpit;

public class App : Application
{
    private CancellationTokenSource? _cts = new();
    private IAppTracker? _trackerService;
    private IGetAppPreferenceData _getAppPreferenceData;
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
            if (_cts != null) _trackerService.BeginTracking(_cts);

            desktop.MainWindow.ShowInTaskbar = false;
            desktop.MainWindow.Hide();
            if (desktop.MainWindow is { } window)
            {
                window.PropertyChanged += (_, e) =>
                {
                    if (e.Property == Window.WindowStateProperty && e.NewValue is WindowState.Minimized)
                    {
                        window.ShowInTaskbar = false;
                        window.Hide();
                    }
                };
            }
            
            desktop.Exit += (_, _) =>
            {
                try
                {
                    if (_cts is not null)
                    {
                        _trackerService?.StopTracking(_cts);
                    }

                    var prefs = _getAppPreferenceData?.GetPreferencedata();
                    if (_trackerService is not null &&
                        prefs is not null &&
                        prefs.TryGetValue("DateLimit", out double dateLimit))
                    {
                        _trackerService.LimitDataStoring(dateLimit);
                    }
                }
                catch (Exception ex)
                {
                    ErrorLogger.systemErrorLogger(ex, nameof(App));
                }
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
    
    private void ShowApp_OnClicked(object? sender, EventArgs eventArgs) 
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && desktop.MainWindow is { } window)
        {
            window.Show();
            window.ShowInTaskbar = true;
            window.WindowState = WindowState.Normal;
            window.Activate();
        }
    }

    private void QuitApp_OnClicked(object? sender, EventArgs eventArgs)
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            try
            {
                if (_cts is not null)
                {
                    _trackerService?.StopTracking(_cts);
                }

                var prefs = _getAppPreferenceData?.GetPreferencedata();
                if (_trackerService is not null &&
                    prefs is not null &&
                    prefs.TryGetValue("DateLimit", out double dateLimit))
                {
                    _trackerService.LimitDataStoring(dateLimit);
                }

            }
            catch (Exception ex)
            {
                ErrorLogger.systemErrorLogger(ex, nameof(App));
            }
            finally
            {
                desktop.Shutdown();
            }
            
        }
    }
}