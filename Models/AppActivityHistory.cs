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
        /*
         * <Summery>
         * Gets the history of  app activity 
         * </Summery>
         */
        try
        {
            if (!File.Exists(GlobalAppData.AppActivityUsageLogAddress))
                return new Dictionary<string, Dictionary<string, TimeSpan>>();

            string jsonString = File.ReadAllText(GlobalAppData.AppActivityUsageLogAddress);

            if (string.IsNullOrEmpty(jsonString))
                return new Dictionary<string, Dictionary<string, TimeSpan>>();

            // Gets JSON string and Converts it into Dictionary but Timespan is integer 
            var activityData = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, TimeSpan>>>(jsonString);

            if (activityData == null)
                return new Dictionary<string, Dictionary<string, TimeSpan>>();


            // Converts JSON integer to timespan 
            return activityData.ToDictionary(outer => outer.Key,
                outer => outer.Value.ToDictionary(
                    inner => inner.Key,
                    inner => inner.Value));
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(GetAppActivitieHistory));
        }
        return new Dictionary<string, Dictionary<string, TimeSpan>>();
    }
}