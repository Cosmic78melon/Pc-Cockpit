using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ScreenTimeTracker.Models;

public class AppActivityHistory: IAppActivityHistory
{
    public Dictionary<string, Dictionary<string, TimeSpan>> GetAppActivitieHistory()
    {
        /*
         * <Summery>
         * Gets the history of  app activity 
         * </Summery>
         */
        if (!File.Exists(GlobalAppData.AppActivityUsageLogAddress))
            return new Dictionary<string, Dictionary<string, TimeSpan>>();
        
        string jsonString = File.ReadAllText(GlobalAppData.AppActivityUsageLogAddress);
        
        if (string.IsNullOrEmpty(jsonString))
            return new Dictionary<string, Dictionary<string, TimeSpan>>();
    
        // Gets JSON string and Converts it into Dictionary but Timespan is integer 
        Dictionary<string, Dictionary<string, int>>? activityData =
            JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, int>>>(jsonString);

        if (activityData == null)
            return new Dictionary<string, Dictionary<string, TimeSpan>>();

        
        // Converts JSON integer to timespan 
        return activityData.ToDictionary(outer => outer.Key,
            outer => outer.Value.ToDictionary(
                inner => inner.Key,
                inner => TimeSpan.FromSeconds(inner.Value)));
    }
}