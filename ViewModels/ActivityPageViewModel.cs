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


//-----------------------------------------------------------------------------------------------------------||-----------------------------------------------------------
public class PiesData(string name, TimeSpan uptime)
{
    public string Name { get; set; } = name;

    public double[] Values { get; set; } = [uptime.TotalSeconds];

    public string FormattedUptime =>
        $"{(int)uptime.TotalHours:D2}:{(int)uptime.Minutes:D2}:{(int)uptime.Seconds:D2}";

    public Func<ChartPoint, string> Formatter =>
        _ => $"{Name}\n{FormattedUptime}";
}

public partial class ActivityPageViewModel: PageViewModel
{
    private readonly IAppTracker _appTracker;
    private readonly IAppActivityHistory _appActivityHistory;
    
    //-----------------------------------------------------------------------------------------------------------||-----------------------------------------------------------
    // Calls the fucntion everytime the page starts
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
    
    //-----------------------------------------------------------------------------------------------------------||-----------------------------------------------------------
    public PiesData[] AppNameWithUpTime { get; set; }
    
    public ObservableCollection<ISeries> Series { get; } = [];
    public string[] Dates { get; set; }
    public string[] AppNames { get; set; }
    public double[] TimeBeingUsed { get; set; } 
    public double[] value2 {get; set;} 
    
    public Func<double, string> Labeler { get; set; } =
            value => value.ToString(CultureInfo.InvariantCulture);
    
    //-----------------------------------------------------------------------------------------------------------||-----------------------------------------------------------
    public Func<ChartPoint, string> TopAppsTooltipFormatter => point =>
    {
        int i = point.Index;
        if (TimeBeingUsed is null || i < 0 || i >= TimeBeingUsed.Length)
            return "00:00:00";

        TimeSpan duration = TimeSpan.FromSeconds(TimeBeingUsed[i]);
        string name = (AppNames is not null && i < AppNames.Length) ? AppNames[i] : "App";
        return $"{(int)duration.TotalHours:D2}:{duration.Minutes:D2}:{duration.Seconds:D2}";
    };

    [ObservableProperty] private int _totalAppOpened;
    [ObservableProperty] private string _totalHourUsed = String.Empty;
    [ObservableProperty] private string _highestAppUsage = String.Empty;
    
    
    
    //-----------------------------------------------------------------------------------------------------------||-----------------------------------------------------------
    // This Function gets the top five most used app
    // ? This function Converts it's app history into minutes so don't worry don't touch it check: 85:70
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

        // Here the function calls the variable
        AppNames = fiveMostUsedApps.Select(k => k.Key).ToArray();
        TimeBeingUsed = fiveMostUsedApps.Select(x => Math.Round(x.Value.TotalSeconds)).ToArray();
        value2 = new double[TimeBeingUsed.Length];
    }
    
    
    //-----------------------------------------------------------------------------------------------------------||-----------------------------------------------------------
    // This function get the system summery: Total Opened apps, Peak App Usage and Total Hour of pc use
    private void ActivitySummeryProvider()
    {
        IReadOnlyDictionary<string, TimeSpan> processes = _appTracker.GetTrackedProcesses();
        TotalAppOpened = processes.Count;
        if (TotalAppOpened <= 0) TotalAppOpened = 0;

        Dictionary<string, Dictionary<string, TimeSpan>> appUsagesHistory =
            _appActivityHistory.GetAppActivitieHistory();

        string appName = String.Empty;
        TimeSpan mostUsedApp = default;
        foreach(var (_, infos) in appUsagesHistory)
        {
            foreach (var (name, upTime) in infos)
            {
                if (string.Equals(name, "Total", StringComparison.OrdinalIgnoreCase))
                {
                    TotalHourUsed = $"{(int)upTime.TotalHours}H:{(int)upTime.TotalMinutes}M:{(int)upTime.TotalSeconds}S";
                }
                
                if (upTime >= mostUsedApp && !string.Equals(name, "Total", StringComparison.OrdinalIgnoreCase))
                {
                    appName =  name;
                    mostUsedApp = upTime;
                }
            }
        }
        HighestAppUsage = $"{appName}: {(int)mostUsedApp.TotalHours}H :{(int)mostUsedApp.TotalMinutes}M :{(int)mostUsedApp.TotalSeconds}S";
        
    }
    
    //-----------------------------------------------------------------------------------------------------------||-----------------------------------------------------------
    // This function gets All the past users app activity data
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
                // One entry per date in Dates and convert it to array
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

    //-----------------------------------------------------------------------------------------------------------||--------------------------------------------------------------------------------

    // This function only job is to show which app is used the most in current session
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