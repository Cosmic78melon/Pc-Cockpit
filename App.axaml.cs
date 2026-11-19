using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using System.Threading;
using Avalonia.Markup.Xaml;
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

            var trackerService = services.GetRequiredService<IAppTracker>();
            trackerService.BeginTracking(_cts);

            desktop.Exit += (sender, e) =>
            {
                trackerService.StopTracking(_cts);
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
    
}