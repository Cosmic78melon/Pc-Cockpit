using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Pc_Cockpit.Models.Logging;

namespace Pc_Cockpit.Models;

public class AppActivityHistory: IAppActivityHistory
{
    public Dictionary<string, Dictionary<string, TimeSpan>> GetAppActivitieHistory()
    {
        try
        {
            if (!File.Exists(GlobalAppData.AppActivityUsageLogAddress))
                return new Dictionary<string, Dictionary<string, TimeSpan>>();
            
            lock(GlobalAppData._sync)
            {
                string jsonString = File.ReadAllText(GlobalAppData.AppActivityUsageLogAddress);

                if (string.IsNullOrEmpty(jsonString))
                    return new Dictionary<string, Dictionary<string, TimeSpan>>();
                var activityData = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, double>>>(jsonString);

                if (activityData == null)
                    return new Dictionary<string, Dictionary<string, TimeSpan>>();
                
                return activityData.ToDictionary(outer => outer.Key,
                    outer => outer.Value.ToDictionary(
                        inner => inner.Key.ToString(),
                        inner => TimeSpan.FromSeconds(inner.Value)));
            }
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(GetAppActivitieHistory));
        }
        return new Dictionary<string, Dictionary<string, TimeSpan>>();
    }
}