namespace ScreenTimeTracker.Models;

public interface ISystemDataProvider
{
    public (double, double) GetCDriveInfo();
    public float GetSystemUptime();
    public double GetCpuLoadData();
    public double GetRamLoadData();
}