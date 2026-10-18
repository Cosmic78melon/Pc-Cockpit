using System;
using System.Net;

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
        else
        {
            return 0.0;
        }
    }
}