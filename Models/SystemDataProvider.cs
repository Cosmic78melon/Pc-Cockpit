using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.Management;
using ScreenTimeTracker.Models.Logging;
using Tmds.DBus.Protocol;

namespace ScreenTimeTracker.Models;

public class SystemDataProvider : ISystemDataProvider
{
    private static PerformanceCounter? _cpuUsage;
    private static PerformanceCounter? _ramCounter;
    private static PerformanceCounter? _uptimeCounter;
    
    public Dictionary<string, Dictionary<string, double>> GetDriveInfo()
    {
        Dictionary<string, Dictionary<string, double>> driveInfos = new();
        try
        {
            var drives = DriveInfo.GetDrives();
            foreach (var drive in drives)
            {
                string driveName = drive.Name;
                DriveInfo tempDrive = new DriveInfo(driveName);
                
                double totalSize = Math.Round(tempDrive.TotalSize / (Math.Pow(1024, 3)), 3);
                double availableSpace = Math.Round(tempDrive.AvailableFreeSpace / (Math.Pow(1024, 3)), 3);
                driveInfos[driveName] = new Dictionary<string, double>()
                {
                    { "Available Space", availableSpace },
                    { "Total Space", totalSize }
                };
            }
            return driveInfos;
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(GetDriveInfo));
        }
        return new();
    }
    public float GetSystemUptime()
    {
        _uptimeCounter = new PerformanceCounter("System", "System Up Time");
        _uptimeCounter.NextValue();
        float uptime = _uptimeCounter.NextValue();
        return uptime;
    }
    public double GetCpuLoadData()
    {
        _cpuUsage = new PerformanceCounter("Processor Information", "% Processor Utility", "_Total");

        _cpuUsage.NextValue();
        Thread.Sleep(2000);
        double cpuUsage = _cpuUsage.NextValue();
        if (cpuUsage > 100.0) cpuUsage = 100.0;
        if (cpuUsage < 0.0) cpuUsage = 0.10;
        return Math.Round(cpuUsage);
    }

    public double GetRamLoadData()
    {
        _ramCounter = new PerformanceCounter("Memory", "Available MBytes");

        if (_ramCounter == null) return 0;

        float availableMb = _ramCounter.NextValue();
        double totalMb = 0;

        // Query the WMI core system layer to fetch physical storage metrics
        Thread.Sleep(1000);
        using var searcher = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize FROM Win32_OperatingSystem");
        foreach (var obj in searcher.Get())
        {
            totalMb = Convert.ToDouble(obj["TotalVisibleMemorySize"]) / 1024.0; // Converts KB format into Megabytes
        }

        if (totalMb > 0)
        {
            double usedMb = totalMb - availableMb;
            return Math.Round((usedMb / totalMb) * 100, 2);
        }
        return 0.0;
    }

    public List<(string name, TimeSpan upTime)> GetProcesses()
    {
        Process[] processes = Process.GetProcesses();

        var processNamesWithUptime =
            new List<(string name, TimeSpan upTime)>();

        foreach (Process process in processes)
        {
            try
            {
                using (process)
                {
                    if (string.IsNullOrEmpty(process.MainWindowTitle))
                        continue;

                    TimeSpan uptime = DateTime.Now - process.StartTime;

                    if (uptime > TimeSpan.FromSeconds(10) && !String.Equals(process.ProcessName, "TextInputHost")&& !String.Equals(process.ProcessName, "ScreenTimeTracker"))
                    {
                        processNamesWithUptime.Add(
                            (process.ProcessName, uptime)
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorLogger.systemErrorLogger(ex, nameof(GetProcesses));
            }
        }

        return processNamesWithUptime;
    }
}
