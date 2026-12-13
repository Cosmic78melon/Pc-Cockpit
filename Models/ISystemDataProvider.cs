using System;
using System.Collections.Generic;
using Tmds.DBus.Protocol;

namespace Pc_Cockpit.Models;

public interface ISystemDataProvider
{
    public Dictionary<string, Dictionary<string, double>> GetDriveInfo();
    public float GetSystemUptime();
    public double GetCpuLoadData();
    public double GetRamLoadData();
    public List<(string name, TimeSpan upTime)> GetProcesses();
}