using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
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
    

    private IAppActivityHistory _appActivityHistory;
    private Task? _trackTime;
    
    public AppTracker(IAppActivityHistory appActivityHistory)
    {
        _appActivityHistory = appActivityHistory;
    }
    
    public void BeginTracking(CancellationTokenSource cancellationToken)
    {
        _trackTime = RecordAppFocusTime(cancellationToken.Token);
    }
    
    // Records every app time focus time every second
    private async Task RecordAppFocusTime(CancellationToken cancellationToken)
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
                        string procName = proc.MainModule?.FileVersionInfo.FileDescription ?? proc.ProcessName;
                        
                        if (string.Equals(procName, currentAppName, StringComparison.OrdinalIgnoreCase) ||
                            (!string.IsNullOrWhiteSpace(GlobalAppData.AppName) &&
                             string.Equals(procName, GlobalAppData.AppName, StringComparison.OrdinalIgnoreCase))) continue;
                        
                        
                        lock(GlobalAppData._sync)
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
                    { // Expected during shutdown.
                    }
                    catch (Exception ex)
                    {
                        ErrorLogger.systemErrorLogger(ex, nameof(RecordAppFocusTime));
                    }
                }
            }
        }
        catch (OperationCanceledException opex)
        {
            ErrorLogger.systemErrorLogger(opex, "Track App Uptime OperationCanceledException error");
        }
    }

    // Writes app focus time recorded data every 30 seconds
    public async Task WriteActivityData(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                lock (GlobalAppData._sync)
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
            lock (GlobalAppData._sync)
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
        lock (GlobalAppData._sync) return Processes;
    }

    public async Task<bool> LimitDataStoring(double totalDays, CancellationToken cts)
    {
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromHours(6));
            while (await timer.WaitForNextTickAsync(cts))
            {
                if (totalDays <= 0 || double.IsNaN(totalDays) || double.IsInfinity(totalDays)) return false;

                if (!File.Exists(GlobalAppData.AppActivityUsageLogAddress)) return true;

                Dictionary<string, Dictionary<string, TimeSpan>> appUsageHistory = _appActivityHistory.GetAppActivitieHistory();

                if (appUsageHistory.Count == 0) return true;

                DateTime today = DateTime.Today;
                List<string> expiredDates = [];

                foreach (string date in appUsageHistory.Keys)
                {
                    if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime entryDate)) continue;

                    if ((today - entryDate).TotalDays >= totalDays) expiredDates.Add(date);
                }

                if (expiredDates.Count == 0) return true;

                foreach (string date in expiredDates) appUsageHistory.Remove(date);

                lock (GlobalAppData._sync)
                {
                    string json = JsonSerializer.Serialize(appUsageHistory, new JsonSerializerOptions{ WriteIndented = true });
                    File.WriteAllText(GlobalAppData.AppActivityUsageLogAddress, json);
                    return true;
                }
            }
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(LimitDataStoring));
            return false;
        }
        return false;
    }
}
