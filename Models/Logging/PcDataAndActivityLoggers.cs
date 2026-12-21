using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;

namespace Pc_Cockpit.Models.Logging;

public class PcDataAndActivityLoggers
{
    public static void WriteUserActivityLogger(IReadOnlyDictionary<string, TimeSpan> Processes)
    {
        try
        {
            string date = DateTime.Now.ToString("yyyy-MM-dd");

            Dictionary<string, Dictionary<string, double>>? usageData = [];

            if (File.Exists(GlobalAppData.AppActivityUsageLogAddress))
            {
                var existingJson = File.ReadAllText(GlobalAppData.AppActivityUsageLogAddress);
                if (string.IsNullOrEmpty(existingJson) || string.IsNullOrWhiteSpace(existingJson))
                {
                    usageData = [];
                }
                else
                {
                    usageData = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, double>>>(existingJson);
                }
            }

            if (usageData != null && !usageData.ContainsKey(date))
                usageData[date] = [];

            foreach (var (name, uptime) in Processes)
            {
                double seconds = uptime.TotalSeconds;
                if (String.Equals(name, GlobalAppData.AppName)) continue;
                
                usageData[date][name] = usageData[date].GetValueOrDefault(name, 0) + seconds;
            }

            // Recalculate total usage for this date
            usageData[date]["Total"] = usageData[date].Where(x => x.Key != "Total").Sum(x => x.Value);

            // Save the JSON
            string json = JsonSerializer.Serialize(
                usageData,
                new JsonSerializerOptions { WriteIndented = true }
            );

            File.WriteAllText(GlobalAppData.AppActivityUsageLogAddress, json);
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(WriteUserActivityLogger));
        }
    }
}