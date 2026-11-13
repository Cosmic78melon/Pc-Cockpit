using System;
using System.Net;
using System.Net.Sockets;
using ScreenTimeTracker.Models.Logging;

namespace ScreenTimeTracker.Models;

public class NetworkDataModels: INetworkDataModels
{
    public double GetDownloadSpeed()
    {
        WebClient wc = new WebClient();
        DateTime dt0 = DateTime.Now;
        byte[] data = wc.DownloadData("https://google.com/");
        DateTime dt1 = DateTime.Now;
        double totalSeconds = (dt1 - dt0).TotalSeconds;
        if (totalSeconds > 0)
        {
            double megabits = (data.Length * 8.0) / 1_000_000.0;
            double speedMbps = megabits / totalSeconds;
            return speedMbps;
        }
        return 0.0;
    }

    public string GetIpAddress()
    {
        try
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());

            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    return ip.ToString();
                }
            }
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(GetIpAddress));
        }
        return "No Network Adapters Found";
    }
}