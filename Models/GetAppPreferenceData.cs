using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ScreenTimeTracker.Models.Logging;

namespace ScreenTimeTracker.Models;

public class GetAppPreferenceData: IGetAppPreferenceData
{
    public Dictionary<string, double> GetPreferencedata()
    {
        lock (PcDataAndActivityLoggers._preFileLock)
        {
            string path = GlobalAppData.AppPreferenceLogAddress;

            if (!File.Exists(path))
            {
                double defaultDays = TimeSpan.FromDays(7).TotalDays;
                var defaults = new Dictionary<string, double> { { "DateLimit", defaultDays } };
                string defaultJson = JsonSerializer.Serialize(defaults, new JsonSerializerOptions { WriteIndented = true });

                File.WriteAllText(path, defaultJson);
                return defaults;
            }

            string jsonString = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(jsonString))
            {
                return new Dictionary<string, double>();
            }

            return JsonSerializer.Deserialize<Dictionary<string, double>>(jsonString)
                   ?? new Dictionary<string, double>();
        }
    }
}