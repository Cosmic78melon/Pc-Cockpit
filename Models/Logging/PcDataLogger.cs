using System;
using System.IO;
using System.Text.Json;

namespace ScreenTimeTracker.Models.Logging;

public class PcDataLogger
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
        string filepath = "temporary.json"; // ! PLease change it to Local app data when u publish it

        var options = new JsonSerializerOptions { WriteIndented  = true };
        using FileStream createStream = new FileStream(filepath, FileMode.Append, FileAccess.Write);
        JsonSerializer.Serialize(createStream, PcInfo, options);
    }
}