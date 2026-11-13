namespace ScreenTimeTracker.Models;

public interface ISystemInformationProvider
{
    public string GetCpuName();
    public string GetGpuNames();
    public (string, string) GetRamInfo();
    public string GetOsVersion();
    public string GetMachineName();
    

}