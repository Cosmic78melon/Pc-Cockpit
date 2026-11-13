using System;
using System.Collections.Generic;
using System.Linq;
using LiveChartsCore.Kernel;
using ScreenTimeTracker.Data;
using ScreenTimeTracker.Models;

namespace ScreenTimeTracker.ViewModels;


public class PiesData(string name, double value)
{
    public string Name { get; set; } = name;
    public double[] Values { get; set; } = [value];
    public Func<ChartPoint, string> Formatter =>
        point => $"{Name}";
}

public class ActivityPageViewModel: PageViewModel
{
    private ISystemDataProvider _systemDataProvider;
    private IAppTracker _appTracker;
    public ActivityPageViewModel(ISystemDataProvider systemDataProvider, IAppTracker appTracker)
    {
        PageNames = PageNames.Activity;
        _systemDataProvider = systemDataProvider;
        _appTracker = appTracker;
        GetAppUptimes();
    }
    public double[] Values1 { get; set; } =
        [20, 50, 40, 20, 40, 30, 50, 20, 50, 40];

    public double[] Values2 { get; set; } =
        [3, 10, 5, 3, 7, 3, 8];
    public PiesData[] AppNameWithUpTime { get; set; }

    public void GetAppUptimes()
    {
        List<PiesData> data = [];
        IReadOnlyDictionary<string, TimeSpan> Process = _appTracker.GetTrackedProcesses();
        foreach (var (key, value) in Process)
        {
            data.Add(new PiesData(key, value.TotalMinutes)); 
        }
        AppNameWithUpTime = data.ToArray();
    }
}