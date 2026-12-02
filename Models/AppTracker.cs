using System;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using ScreenTimeTracker.Models.Logging;


namespace ScreenTimeTracker.Models;

public class AppTracker: IAppTracker
{
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    
    public static Dictionary<string, TimeSpan> Processes = new();
    private readonly object Sync = new();
    public void BeginTracking(CancellationTokenSource cancellationToken)
    {
        _ = TrackAppUptime(cancellationToken.Token);
    }
    
    private async Task TrackAppUptime(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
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
                        lock(Sync)
                        {
                            Process proc = Process.GetProcessById((int)processId);
                            if (string.Equals(proc.ProcessName, "ScreenTimeTracker")) continue;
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
                    catch (Exception ex)
                    {
                        ErrorLogger.systemErrorLogger(ex, nameof(TrackAppUptime));
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // This was Expected
        }
    }
    public void StopTracking(CancellationTokenSource cancellationToken)
    {
        cancellationToken?.Cancel();
    }
    
    public IReadOnlyDictionary<string, TimeSpan> GetTrackedProcesses()
    {
        lock (Sync)
        {
            PcDataAndActivityLoggers.WriteUserActivityLogger(Processes);
            return Processes;
        }
    }
}
