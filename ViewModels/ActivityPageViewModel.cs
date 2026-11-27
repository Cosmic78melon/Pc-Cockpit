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
    private IAppActivityHistory _appActivityHistory;
    public ActivityPageViewModel(IAppTracker appTracker, IAppActivityHistory appActivityHistory)
    {
        PageNames = PageNames.Activity;
        _appTracker = appTracker;
        _appActivityHistory = appActivityHistory;
        GetAppUptimes();
        GetTopFiveAppData();
    }
    public PiesData[] AppNameWithUpTime { get; set; }
    
        public double[] Values1 { get; set; }
    
        public double[] Values2 { get; set; }
    
        public string[] Labels { get; set; }

        public Func<double, string> Labeler { get; set; } =
            value => value.ToString();

        public void GetTopFiveAppData()
        {
            string date = DateTime.Now.ToString("yyyy-MM-dd");
            Dictionary<string, Dictionary<string, TimeSpan>> appUsages = _appActivityHistory.GetPreviousAppActivities();
            IReadOnlyDictionary<string, TimeSpan> processes = _appTracker.GetTrackedProcesses();
            
            Dictionary<string, TimeSpan> todaysAppUsage = appUsages.ContainsKey(date) ? new Dictionary<string, TimeSpan>(appUsages[date]) : new Dictionary<string, TimeSpan>();
            
            foreach (var (name, upTime) in processes)
            {
                if (string.Equals(name, "ScreenTimeTracker")) continue;
                if (!string.Equals(name, "Total", StringComparison.OrdinalIgnoreCase)) 
                    todaysAppUsage[name] = todaysAppUsage.GetValueOrDefault(name) + upTime;
            }
            var topFiveApps = todaysAppUsage.Where(k => !string.Equals(k.Key, "Total", StringComparison.OrdinalIgnoreCase)).OrderByDescending(k => k.Value).Take(6);
            
            Labels = topFiveApps.Select(k => k.Key).ToArray();
            Values1 = topFiveApps.Select(x => x.Value.TotalMinutes).ToArray();
            Values2 = new double[Values1.Length];
        }
        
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