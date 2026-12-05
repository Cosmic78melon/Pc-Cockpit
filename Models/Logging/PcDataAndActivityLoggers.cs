using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;

namespace ScreenTimeTracker.Models.Logging;

public class PcDataAndActivityLoggers
{
    public class SystemSnapshot
    {
        public DateTime TimeStamp { get; set; }

        public double? CpuUsage { get; set; }
        public double? GpuUsage { get; set; }
        public double? RamUsage { get; set; }

        public double? InternetDownloadSpeed { get; set; }
        public double? InternetUploadSpeed { get; set; }

        public DateTime UpTime { get; set; }
    }

    public static void WriteInfoLogger(double cpuUsage, double gpuUsage, double ramUsage, double internetDownloadSpeed, double internetUploadSpeed, DateTime upTime)
    {
        var PcInfo = new SystemSnapshot
        {
            TimeStamp = DateTime.Now, CpuUsage = cpuUsage, GpuUsage = gpuUsage, RamUsage = ramUsage,
            InternetDownloadSpeed = internetDownloadSpeed, InternetUploadSpeed = internetUploadSpeed, UpTime = upTime
        };
        string filepath = GlobalAppData.AppUsageLogAddress;

        var options = new JsonSerializerOptions { WriteIndented  = true };
        using FileStream createStream = new FileStream(filepath, FileMode.Append, FileAccess.Write);
        JsonSerializer.Serialize(createStream, PcInfo, options);
    }
    
    public static void WriteUserActivityLogger(IReadOnlyDictionary<string, TimeSpan> Processes)
    {
        string filePath = GlobalAppData.AppActivityUsageLogAddress;
        string date = DateTime.Now.ToString("yyyy-MM-dd");

        Dictionary<string, Dictionary<string, long>> usageData = [];

        if (File.Exists(filePath))
        {
            string existingJson = File.ReadAllText(filePath);
            usageData = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, long>>>(existingJson) ?? [];
        }

        if (!usageData.ContainsKey(date))
            usageData[date] = [];

        foreach (var (name, uptime) in Processes)
        {
            long seconds = (long)uptime.TotalSeconds;
            if (String.Equals(name, "ScreenTimeTracker")) continue;
            
            usageData[date][name] = usageData[date].GetValueOrDefault(name, 0) + seconds;
        }

        // Recalculate total usage for this date
        usageData[date]["Total"] = usageData[date].Where(x => x.Key != "Total").Sum(x => x.Value);

        // Save the JSON
        string json = JsonSerializer.Serialize(
            usageData,
            new JsonSerializerOptions { WriteIndented = true }
        );

        File.WriteAllText(filePath, json);
    }

    public static readonly object _preFileLock = new();
    public static void WriteUserAppPreference(string dataPoint, double value)
    {
        lock(_preFileLock)
        {
            if (!File.Exists(GlobalAppData.AppPreferenceLogAddress)) File.Create(GlobalAppData.AppPreferenceLogAddress);
            
            Dictionary<string, double> preferenceData = JsonSerializer.Deserialize<Dictionary<string, double>>(File.ReadAllText(GlobalAppData.AppPreferenceLogAddress)) ?? throw new ArgumentNullException("JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(GlobalAppData.AppPreferenceLogAddress))");
            preferenceData[dataPoint] = value;
            string json = JsonSerializer.Serialize(preferenceData, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(GlobalAppData.AppPreferenceLogAddress, json);
        }
    }
}