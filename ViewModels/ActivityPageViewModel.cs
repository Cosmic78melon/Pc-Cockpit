using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using LiveChartsCore;
using LiveChartsCore.Kernel;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using ScreenTimeTracker.Data;
using ScreenTimeTracker.Models;
using SkiaSharp;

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

public partial class ActivityPageViewModel: PageViewModel
{
    private IAppTracker _appTracker;
    private IAppActivityHistory _appActivityHistory;
    private ISystemInformationProvider _systemInformationProvider;
    
    
    public ActivityPageViewModel(IAppTracker appTracker, IAppActivityHistory appActivityHistory, ISystemInformationProvider systemInformationProvider)
    {
        PageNames = PageNames.Activity;
        _appTracker = appTracker;
        _appActivityHistory = appActivityHistory;
        _systemInformationProvider = systemInformationProvider;
        
        GetAppUptimes();
        GetTopFiveAppData();
        GetAppHistory();
    }

    [ObservableProperty] private string _osName;
    
    public PiesData[] AppNameWithUpTime { get; set; }
    public double[] Values1 { get; set; }
    public double[] Values2 { get; set; }
    
    public ObservableCollection<ISeries> Series { get; } = [];
    public string[] Dates { get; set; }
    public string[] Labels { get; set; }

    public Func<double, string> Labeler { get; set; } =
            value => value.ToString();

    public void GetTopFiveAppData() 
    {
        OsName = _systemInformationProvider.GetOsVersion();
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
        Values1 = topFiveApps.Select(x => Math.Round(x.Value.TotalMinutes, 2)).ToArray();
        Values2 = new double[Values1.Length];
    }
    
    public void GetAppHistory()
    {
        Dictionary<string, Dictionary<string, TimeSpan>> appPastUsages =
                _appActivityHistory.GetPreviousAppActivities();
        
            Dates = appPastUsages.Keys.ToArray();
        
            // Collect all distinct app names across all dates
            var appNames = appPastUsages.Values
                .SelectMany(dayApps => dayApps.Keys)
                .Where(app => !string.Equals(app, "Total", StringComparison.OrdinalIgnoreCase))
                .Distinct().Take(10);
        
            Series.Clear();
        
            foreach (string appName in appNames)
            {
                // One entry per date in Dates
                int[] valuesByDate = Dates.Select(date =>
                {
                    if (appPastUsages.TryGetValue(date, out var dayApps) &&
                        dayApps.TryGetValue(appName, out var timeSpan))
                    {
                        return Convert.ToInt32(Math.Round(timeSpan.TotalMinutes));
                    }
                    return 0;
                }).ToArray();
        
                Series.Add(new StackedColumnSeries<int>
                {
                    Name = appName,
                    Values = valuesByDate,
                    StackGroup = 0,
                    DataLabelsPaint = new SolidColorPaint(SKColors.AliceBlue),
                    DataLabelsSize = 12
                });
            }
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