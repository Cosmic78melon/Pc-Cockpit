namespace Pc_Cockpit.Models;

public interface INetworkDataModels
{
    public bool IsNetworkAvalaible();
    public GlobalAppData.ConnectionType GetConnectionType();
    public double GetDownloadSpeed();
    public double GetUploadSpeed();
    public string GetIpAddress();
}