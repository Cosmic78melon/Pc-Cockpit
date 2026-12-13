namespace Pc_Cockpit.Models;

public interface INetworkDataModels
{
    public double GetDownloadSpeed();
    public double GetUploadSpeed();
    public string GetIpAddress();
}