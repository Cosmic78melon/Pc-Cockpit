using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using ScreenTimeTracker.Models.Logging;

namespace ScreenTimeTracker.Models;

public class NetworkDataModels: INetworkDataModels
{

    private double ByteToMegabits(long bytes)
    {
        return (bytes * 8.0) / 1_000_000;
    }
    private string? _lastInterfaceId;
    private long _lastBytesSent;
    private long _lastTimestampTicks;
    
    private static NetworkInterface? GetActiveNetworkAdapter()
    {
        return NetworkInterface.GetAllNetworkInterfaces()
            .Where(ni => ni.OperationalStatus == OperationalStatus.Up && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback && ni.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
            .OrderByDescending(ni => ni.GetIPProperties().GatewayAddresses.Count > 0)
            .ThenByDescending(ni => ni.GetIPv4Statistics().BytesSent + ni.GetIPv4Statistics().BytesReceived)
            .FirstOrDefault();
    }

    public double GetUploadSpeed()
    {
        try
        {
            var activeAdapter = GetActiveNetworkAdapter();
            if (activeAdapter == null)
                return 0.0;

            long currentBytesSent = activeAdapter.GetIPv4Statistics().BytesSent;
            long nowTicks = Stopwatch.GetTimestamp();

            // Reset baseline if no prior sample or active adapter changed
            if (_lastInterfaceId != activeAdapter.Id || _lastTimestampTicks == 0)
            {
                _lastInterfaceId = activeAdapter.Id;
                _lastBytesSent = currentBytesSent;
                _lastTimestampTicks = nowTicks;
                return 0.0;
            }

            double elapsedSeconds = (double)(nowTicks - _lastTimestampTicks) / Stopwatch.Frequency;
            if (elapsedSeconds <= 0.05) // Guard against near-zero elapsed time
                return 0.0;

            long deltaBytes = currentBytesSent - _lastBytesSent;

            // Handle counter reset / wraparound if adapter reinitialized
            if (deltaBytes < 0)
                deltaBytes = 0;

            _lastBytesSent = currentBytesSent;
            _lastTimestampTicks = nowTicks;

            double bytesPerSecond = deltaBytes / elapsedSeconds;
            double mbps = ByteToMegabits((long) bytesPerSecond);
            return Math.Round(mbps, 3);
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(GetUploadSpeed));
        }

        return 0.0;
    }
    public double GetDownloadSpeed()
    {
        try
        {
            WebClient wc = new WebClient();
            DateTime dt0 = DateTime.Now;
            byte[] data = wc.DownloadData("https://google.com/");
            DateTime dt1 = DateTime.Now;
            double totalSeconds = (dt1 - dt0).TotalSeconds;
            if (totalSeconds > 0)
            {
                double megabits = ByteToMegabits(data.Length);
                double speedMbps = megabits / totalSeconds;
                return speedMbps;
            }
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(GetDownloadSpeed));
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