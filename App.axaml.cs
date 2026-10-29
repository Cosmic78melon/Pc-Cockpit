using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using Avalonia.Markup.Xaml;
using LiveChartsCore;
using Microsoft.Extensions.DependencyInjection;
using ScreenTimeTracker.Data;
using ScreenTimeTracker.Factory;
using ScreenTimeTracker.Models;
using ScreenTimeTracker.ViewModels;
using ScreenTimeTracker.Views;

namespace ScreenTimeTracker;

public partial class App : Application
{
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
        
        collection.AddSingleton<PageFactory>();
        collection.AddSingleton<Func<PageNames, PageViewModel>>(x => name => name switch
        {
           PageNames.Home => x.GetRequiredService<HomePageViewModel>(),
           PageNames.Activity => x.GetRequiredService<ActivityPageViewModel>(),
           PageNames.Settings => x.GetRequiredService<SettingsPageViewModel>()
        });
        

        collection.AddSingleton<IGpuDataModels, GpuDataModels>();
        collection.AddSingleton<INetworkDataModels, NetworkDataModels>();
        collection.AddSingleton<ISystemDataProvider, SystemDataProvider>();
        
        var services = collection.BuildServiceProvider();
        
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = services.GetRequiredService<MainWindowViewModel>()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}