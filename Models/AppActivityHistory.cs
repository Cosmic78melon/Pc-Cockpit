using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ScreenTimeTracker.Models;

public class AppActivityHistory: IAppActivityHistory
{
    public Dictionary<string, Dictionary<string, TimeSpan>> GetPreviousAppActivities()
    {
        string jsonString = File.ReadAllText(GlobalAppData.AppActivityUsageLogAddress);

        Dictionary<string, Dictionary<string, TimeSpan>>? activityData =
            JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, TimeSpan>>>(jsonString);

        if (activityData != null) return activityData;
        return new Dictionary<string, Dictionary<string, TimeSpan>>();
    }
}