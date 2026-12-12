using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ScreenTimeTracker.Models.Logging;

namespace ScreenTimeTracker.Models;

public class GetAppPreferenceData: IGetAppPreferenceData
{
    public static readonly object _preFileLock = new();
    
    public void WriteUserAppPreference(string dataPoint, double value)
    {
        lock(_preFileLock)
        {
            if (!File.Exists(GlobalAppData.AppPreferenceLogAddress)) File.Create(GlobalAppData.AppPreferenceLogAddress);

            string jsonString = File.ReadAllText(GlobalAppData.AppPreferenceLogAddress);
            
            if (string.IsNullOrEmpty(jsonString))
            {
                var defaults = new Dictionary<string, double> { { dataPoint, value } };
                string defaultJson = JsonSerializer.Serialize(defaults, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(GlobalAppData.AppPreferenceLogAddress, defaultJson);
                return;
            }
            
            Dictionary<string, double> preferenceData = JsonSerializer.Deserialize<Dictionary<string, double>>(jsonString);
            preferenceData[dataPoint] = value;
            string json = JsonSerializer.Serialize(preferenceData, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(GlobalAppData.AppPreferenceLogAddress, json);
        }
    }
    
    public Dictionary<string, double> GetPreferencedata()
    {
        lock (_preFileLock)
        {
            if (!File.Exists(GlobalAppData.AppPreferenceLogAddress))
            {
                WriteUserAppPreference("DateLimit", TimeSpan.FromDays(7).TotalDays);
                return new Dictionary<string, double>();
            }
            string jsonString = File.ReadAllText(GlobalAppData.AppPreferenceLogAddress);
            if (string.IsNullOrWhiteSpace(jsonString))
            {
                return new Dictionary<string, double>();
            }

            return JsonSerializer.Deserialize<Dictionary<string, double>>(jsonString)
                   ?? new Dictionary<string, double>();
        }
    }
}