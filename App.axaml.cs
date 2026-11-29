using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using Microsoft.Extensions.DependencyInjection;
using ScreenTimeTracker.Data;
using ScreenTimeTracker.Factory;
using ScreenTimeTracker.Models;
using ScreenTimeTracker.Models.Logging;
using ScreenTimeTracker.ViewModels;
using ScreenTimeTracker.Views;

namespace ScreenTimeTracker;

public partial class App : Application
{
    private CancellationTokenSource? _cts = new();
    private IAppTracker _trackerService;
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
        
        collection.AddSingleton<Func<PageNames, PageViewModel>>(x => name => name switch
        {
           PageNames.Home => x.GetRequiredService<HomePageViewModel>(),
           PageNames.Activity => x.GetRequiredService<ActivityPageViewModel>(),
           PageNames.Settings => x.GetRequiredService<SettingsPageViewModel>()
        });
        
        collection.AddSingleton<PageFactory>();
        collection.AddSingleton<ErrorLogger>();
        collection.AddSingleton<IAppTracker, AppTracker>();
        collection.AddSingleton<IGpuDataModels, GpuDataModels>();
        collection.AddSingleton<INetworkDataModels, NetworkDataModels>();
        collection.AddSingleton<IAppActivityHistory, AppActivityHistory>();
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
            _trackerService.BeginTracking(_cts);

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
            
            desktop.Exit += (sender, e) =>
            {
                _trackerService.StopTracking(_cts);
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
            _trackerService.StopTracking(_cts);
            desktop.Shutdown();
        }
    }
}