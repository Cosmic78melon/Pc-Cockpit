using System;
using System.Collections.Generic;
using System.Linq;
using LiveChartsCore.Kernel;
using ScreenTimeTracker.Data;
using ScreenTimeTracker.Models;

namespace ScreenTimeTracker.ViewModels;


public class PiesData(string name, TimeSpan uptime)
{
    public string Name { get; set; } = name;

    public double[] Values { get; set; } = [uptime.TotalSeconds];

    public string FormattedUptime =>
        $"{(int)uptime.TotalHours:D2}:{uptime.Minutes:D2}:{uptime.Seconds:D2}";

    public Func<ChartPoint, string> Formatter =>
        _ => $"{Name}\n{FormattedUptime}";
}

public class ActivityPageViewModel: PageViewModel
{
    private IAppTracker _appTracker;
    public ActivityPageViewModel(IAppTracker appTracker)
    {
        PageNames = PageNames.Activity;
        _appTracker = appTracker;
        GetAppUptimes();
    }
    public PiesData[] AppNameWithUpTime { get; set; }
    
    public int[] Values1 { get; set; } = [3, 5, 3];
    public int[] Values2 { get; set; } = [4, 2, 3];
    public int[] Values3 { get; set; } = [4, 6, 6];
    public int[] Values4 { get; set; } = [2, 5, 4];
    public string[] Labels { get; set; } =
        ["Category 1", "Category 2", "Category 3", "Category 4"];
    public void GetAppUptimes()
    {
        List<PiesData> data = [];
        IReadOnlyDictionary<string, TimeSpan> Process = _appTracker.GetTrackedProcesses();
        foreach (var (name, uptime) in Process)
        {
            if (String.Equals(name, "ScreenTimeTracker")) continue;
            data.Add(new PiesData(name, uptime)); 
        }
        AppNameWithUpTime = data.ToArray();
    }
}