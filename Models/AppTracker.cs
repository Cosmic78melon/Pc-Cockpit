using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using Pc_Cockpit.Models.Logging;
using Pc_Cockpit.ViewModels;


namespace Pc_Cockpit.Models;

public class AppTracker: IAppTracker
{
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint getProcessId);
    
    public static Dictionary<string, TimeSpan> Processes = new();
    private readonly object _sync = new();

    private IAppActivityHistory _appActivityHistory;
    private Task? _trackTime;
    
    public AppTracker(IAppActivityHistory appActivityHistory)
    {
        _appActivityHistory = appActivityHistory;
    }
    
    public void BeginTracking(CancellationTokenSource cancellationToken)
    {
        _trackTime = TrackAppUptime(cancellationToken.Token);
    }
    
    private async Task TrackAppUptime(CancellationToken cancellationToken)
    {
        /*
         * <Summery>
         * Gets how much time an app is being used which is in focus
         * </Summery>
         */
        
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        string currentAppName = Process.GetCurrentProcess().ProcessName;
        
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                IntPtr hwnd = GetForegroundWindow();

                if (hwnd != IntPtr.Zero)
                {
                    GetWindowThreadProcessId(hwnd, out uint processId);
                    try
                    {
                        Process proc = Process.GetProcessById((int)processId);
                        string procName = proc.ProcessName;
                        
                        if (string.Equals(procName, currentAppName, StringComparison.OrdinalIgnoreCase) ||
                            (!string.IsNullOrWhiteSpace(GlobalAppData.AppName) &&
                             string.Equals(procName, GlobalAppData.AppName, StringComparison.OrdinalIgnoreCase)))
                        {
                            continue;
                        }
                        lock(_sync)
                        {
                            if (Processes.ContainsKey(proc.ProcessName))
                            {
                                Processes[proc.ProcessName] += TimeSpan.FromSeconds(1);
                            }
                            else
                            {
                                Processes[proc.ProcessName] = TimeSpan.FromSeconds(1);
                            }
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        // Expected during shutdown.
                    }
                    catch (Exception ex)
                    {
                        ErrorLogger.systemErrorLogger(ex, nameof(TrackAppUptime));
                    }
                }
            }
        }
        catch (OperationCanceledException opex)
        {
            ErrorLogger.systemErrorLogger(opex, "Track App Uptime OperationCanceledException error");
        }
    }

    public async Task WriteActivityData(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(6));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                lock (_sync)
                {
                    PcDataAndActivityLoggers.WriteUserActivityLogger(Processes);
                }
            }
        }
        catch (OperationCanceledException)
                {
                    // Expected during shutdown.
                }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(WriteActivityData));
        }
    }
        
    public async Task StopTracking(CancellationTokenSource cancellationToken)
    {
        cancellationToken?.Cancel();
        
        if (_trackTime != null)
            await _trackTime;

        if (App._activityTask != null)
            await App._activityTask;

        try
        {
            lock (_sync)
            {
                PcDataAndActivityLoggers.WriteUserActivityLogger(Processes);
            }
        }
        finally
        {
            cancellationToken?.Dispose(); 
        }
    }
    
    
    public IReadOnlyDictionary<string, TimeSpan> GetTrackedProcesses()
    {
        lock (_sync) return Processes;
    }

    public bool LimitDataStoring(double TotalDays)
    {
        Dictionary<string, Dictionary<string, TimeSpan>> appUsageHistory = _appActivityHistory.GetAppActivitieHistory();
        DateTime todaysDate = DateTime.Now;
        try
        {
            List<string> expiredDate = [];
            foreach (var (date, _) in appUsageHistory)
            {
                DateTime isSixMonths = DateTime.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                if ((todaysDate - isSixMonths).TotalDays > TotalDays)
                {
                    expiredDate.Add(date);
                }
            }
            
            foreach(string date in expiredDate)
            {
                appUsageHistory.Remove(date);
            }

            string json = JsonSerializer.Serialize(appUsageHistory, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(GlobalAppData.AppActivityUsageLogAddress, json);
            return true;
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(LimitDataStoring));
            return false;
        }
    }
}
