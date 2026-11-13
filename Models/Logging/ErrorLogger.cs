using System;
using System.IO;
using System.Text.Json;

namespace ScreenTimeTracker.Models.Logging;

public class ErrorLogger
{
    public class ErrorInfo
    {
        public string error { get; set; }
        public string location {get; set;}
        public DateTime timestamp { get; set; }
    }
    
    public static void systemErrorLogger(Exception ex, string location)
    {
        var error = new ErrorInfo { error = ex.Message, location = location, timestamp = DateTime.Now };
        string filepath = "Error_temporary.json"; // ! PLease change it to Local app data when u publish it

        var options = new JsonSerializerOptions { WriteIndented  = true };
        using FileStream createStream = File.Create(filepath);
        JsonSerializer.Serialize(createStream, error, options);
    }
}