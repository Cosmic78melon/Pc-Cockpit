using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ScreenTimeTracker.Models;

public class AppActivityHistory: IAppActivityHistory
{
    public Dictionary<string, Dictionary<string, TimeSpan>> GetPreviousAppActivities()
    {
        if (!File.Exists(GlobalAppData.AppActivityUsageLogAddress))
            return new Dictionary<string, Dictionary<string, TimeSpan>>();
        
        string jsonString = File.ReadAllText(GlobalAppData.AppActivityUsageLogAddress);

        Dictionary<string, Dictionary<string, int>>? activityData =
            JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, int>>>(jsonString);

        if (activityData == null)
            return new Dictionary<string, Dictionary<string, TimeSpan>>();

        return activityData.ToDictionary(outer => outer.Key,
            outer => outer.Value.ToDictionary(
                inner => inner.Key,
                inner => TimeSpan.FromSeconds(inner.Value)));
    }
}