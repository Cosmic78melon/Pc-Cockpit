using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using LiveChartsCore;
using LiveChartsCore.Kernel;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Pc_Cockpit.Data;
using Pc_Cockpit.Models;
using SkiaSharp;

namespace Pc_Cockpit.ViewModels;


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
    private readonly IAppTracker _appTracker;
    private readonly IAppActivityHistory _appActivityHistory;
    
    public ActivityPageViewModel(IAppTracker appTracker, IAppActivityHistory appActivityHistory)
    {
        PageNames = PageNames.Activity;
        _appTracker = appTracker;
        _appActivityHistory = appActivityHistory;

        GetAppUptimes();
        GetTopFiveAppData();
        GetAppHistory();
        ActivitySummeryProvider();
    }
    
    public PiesData[] AppNameWithUpTime { get; set; }
    public double[] Values1 { get; set; }
    public double[] Values2 { get; set; }
    
    public ObservableCollection<ISeries> Series { get; } = [];
    public string[] Dates { get; set; }
    public string[] Labels { get; set; }

    public Func<double, string> Labeler { get; set; } =
            value => value.ToString(CultureInfo.InvariantCulture);

    [ObservableProperty] private int _totalAppOpened;
    [ObservableProperty] private string _totalHourUsed = String.Empty;
    [ObservableProperty] private string _highestUsage = String.Empty;

    private void GetTopFiveAppData() 
    {
        string date = DateTime.Now.ToString("yyyy-MM-dd");
        Dictionary<string, Dictionary<string, TimeSpan>> appUsages = _appActivityHistory.GetAppActivitieHistory();
        IReadOnlyDictionary<string, TimeSpan> processes = _appTracker.GetTrackedProcesses();
        
        Dictionary<string, TimeSpan> todaysAppUsage = appUsages.ContainsKey(date) ? appUsages[date] : new Dictionary<string, TimeSpan>();
        
        foreach (var (name, upTime) in processes)
        {
            if (!string.Equals(name, "Total", StringComparison.OrdinalIgnoreCase)) 
                todaysAppUsage[name] = todaysAppUsage.GetValueOrDefault(name) + upTime;
        }
        IEnumerable<KeyValuePair<string, TimeSpan>> fiveMostUsedApps = todaysAppUsage.Where(k => 
            !string.Equals(k.Key, "Total", StringComparison.OrdinalIgnoreCase)).OrderByDescending(k => k.Value).Take(6);

        KeyValuePair<string, TimeSpan>[] keyValuePairs = fiveMostUsedApps as KeyValuePair<string, TimeSpan>[] ?? fiveMostUsedApps.ToArray();
        Labels = keyValuePairs.Select(k => k.Key).ToArray();
        Values1 = keyValuePairs.Select(x => Math.Round(x.Value.TotalMinutes, 2)).ToArray();
        Values2 = new double[Values1.Length];
    }
    
    private void ActivitySummeryProvider()
    {
        IReadOnlyDictionary<string, TimeSpan> processes = _appTracker.GetTrackedProcesses();
        if (TotalAppOpened <= 0)
        {
            TotalAppOpened = 0;
        }
        else
        {
            TotalAppOpened = processes.Count -1;
        }
        
        Dictionary<string, Dictionary<string, TimeSpan>> appUsagesHistory =
            _appActivityHistory.GetAppActivitieHistory();

        string appName = String.Empty;
        TimeSpan highestTime = default;
        foreach(var (_, infos) in appUsagesHistory)
        {
            foreach (var (name, upTime) in infos)
            {
                if (string.Equals(name, "Total", StringComparison.OrdinalIgnoreCase))
                {
                    TotalHourUsed = $"{Math.Round(upTime.TotalHours)}H:{Math.Round(upTime.TotalMinutes, 2)}M:{Math.Round(upTime.TotalSeconds, 2)}S";
                }
                
                if (upTime >= highestTime && !string.Equals(name, "Total", StringComparison.OrdinalIgnoreCase))
                {
                    appName =  name;
                    highestTime = upTime;
                }
            }
        }
        HighestUsage = $"{appName}: {Math.Round(highestTime.TotalHours, 2)}H :{Math.Round(highestTime.TotalMinutes, 2)}M :{Math.Round(highestTime.TotalSeconds,2 )}S";
        
    }
    
    private void GetAppHistory()
    {
        Dictionary<string, Dictionary<string, TimeSpan>> appPastUsages =
                _appActivityHistory.GetAppActivitieHistory();
        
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
        IReadOnlyDictionary<string, TimeSpan> process = _appTracker.GetTrackedProcesses();
        foreach (var (name, uptime) in process)
        {
            if (String.Equals(name, GlobalAppData.AppName)) continue;
            data.Add(new PiesData(name, uptime)); 
        }
        AppNameWithUpTime = data.ToArray();
    }
}