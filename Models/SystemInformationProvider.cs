using System;
using System.Management;
using ScreenTimeTracker.Models.Logging;

namespace ScreenTimeTracker.Models;

public partial class SystemInformationProvider: ISystemInformationProvider
{
    public string GetCpuName()
    {
        try
        {
            using (var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor"))
            {
                foreach (ManagementObject obj in searcher.Get())
                {
                    return obj["Name"]?.ToString() ?? "Unknown CPU";
                }
            }
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(GetCpuName));
        }

        return "Unknown CPU";
    }

    // 3. Get GPU Name(s)
    public string GetGpuNames()
    {
        var gpuList = new System.Collections.Generic.List<string>();
        try
        {
            using (var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
            {
                foreach (ManagementObject obj in searcher.Get())
                {
                    var name = obj["Name"]?.ToString();
                    if (!string.IsNullOrEmpty(name))
                    {
                        gpuList.Add(name);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(GetGpuNames));
        }
        return gpuList.Count > 0 ? string.Join(", ", gpuList) : "Unknown GPU";
    }
    
    public (string, string) GetRamInfo()
    {
        try
        {
            // Query the physical memory chips installed on the motherboard
            ObjectQuery query = new ObjectQuery("SELECT MemoryType, SMBIOSMemoryType, Speed FROM Win32_PhysicalMemory");
            ManagementObjectSearcher searcher = new ManagementObjectSearcher(query);

            foreach (ManagementObject obj in searcher.Get())
            {
                int typeCode = 0;
                if (obj["SMBIOSMemoryType"] != null)
                {
                    typeCode = Convert.ToInt32(obj["SMBIOSMemoryType"]);
                }
                else if (obj["MemoryType"] != null)
                {
                    typeCode = Convert.ToInt32(obj["MemoryType"]);
                }

                string ramType = GetRamTypeString(typeCode);
                string speed = obj["Speed"] != null ? $"{obj["Speed"]} MHz" : "Unknown Speed";

                return (ramType, speed);
            }
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(GetRamInfo));
        }

        return ("Unknown", "Unknown");
    }

    // Maps SMBIOS and WMI Memory Type values to human-readable strings
    private static string GetRamTypeString(int typeCode)
    {
        return typeCode switch
        {
            0x0 or 0 => "Unknown",
            0x1 => "Other",
            0x2 => "DRAM",
            0x14 or 20 => "DDR",
            0x15 or 21 => "DDR2",
            0x16 => "DDR2 FB-DIMM",
            0x18 or 24 => "DDR3",
            0x1a or 26 => "DDR4",
            0x22 or 34 => "DDR5",
            _ => $"DDR / Undefined (Code: {typeCode})"
        };
    }

    public string GetMachineName()
    {
        return Environment.MachineName;
    }
    public string GetOsVersion()
    {
        return Environment.OSVersion.ToString();
    }
}