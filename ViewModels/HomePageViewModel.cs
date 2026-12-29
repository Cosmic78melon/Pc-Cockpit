using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using LiveChartsCore.Defaults;
using Pc_Cockpit.Data;
using Pc_Cockpit.Models;
using Pc_Cockpit.Models.Logging;
using Tmds.DBus.Protocol;

namespace Pc_Cockpit.ViewModels;

public class CDriveStorageChart(string name, double value)
{
    public string Name { get; set; } = name;
    public double[] Values { get; set; } = [value];
}

public partial class HomePageViewModel: PageViewModel
{
    private readonly CancellationTokenSource _cts = new();
    private CancellationTokenSource? _pollingCts;
    
    private readonly ISystemDataProvider _systemDataProvider;
    private readonly IGpuDataModels _gpuDataModels;
    private readonly INetworkDataModels _networkDataModels;

    private static readonly int Size = 15;
    [ObservableProperty] private ObservableCollection<DateTimePoint> _cpuLoadData = [];
    [ObservableProperty] private ObservableCollection<DateTimePoint> _gpuLoadData = [];
    [ObservableProperty] private ObservableCollection<DateTimePoint> _ramLoadData = [];
    [ObservableProperty] private ObservableCollection<DateTimePoint> _networkSpeed = [];
    [ObservableProperty] private string _upTime = String.Empty;
    [ObservableProperty] private string _displayCpuData = String.Empty; 
    [ObservableProperty] private string _displayGpuData = String.Empty; 
    [ObservableProperty] private string _displayRamData = String.Empty; 
    [ObservableProperty] private string _displayNetWorkSpeed = String.Empty; 
    [ObservableProperty] private double[] _seperators = new double[Size];

    [ObservableProperty] private string _cpuName = String.Empty; 
    [ObservableProperty] private string _gpuName = String.Empty; 
    private string _ramType = String.Empty; 
    private string _ramSpeed = String.Empty; 
    [ObservableProperty] private string _ramDetails = String.Empty; 
    [ObservableProperty] private string _machineName = String.Empty; 
    [ObservableProperty] private string _osName = String.Empty; 
    [ObservableProperty] private string _ipAddress = String.Empty;
    [ObservableProperty] private string _netWorktType = String.Empty;
    public Func<DateTime, string> LabelsFormatter { get; } = Formatter;
    public object Sync { get; } = new object();
    
    [ObservableProperty] private double _minLimit;
    [ObservableProperty] private double _maxLimit;
    
    public static double CDriveSpaceLeft;
    [ObservableProperty] private static double _totalCdrive;
    [ObservableProperty] private ObservableCollection<CDriveStorageChart> _data = new(); 
    
    public class ChartData
    {
        public List<string> DriveNames { get; set; } = [];
        public double[] UsedDriveStorage { get; set; } = [];
        public double[] AvailableDriveStorage { get; set; } = [];
        public double[] TotalDriveStorage { get; set; } = [];
    }
    public ObservableCollection<ChartData> DriveChart { get; set; } = [];

    public ObservableCollection<string> NetworkSpeedTypes {get; set;} = ["Download Speed","Upload Speed"];
    [ObservableProperty] private string _selectedNetworkSpeedType;
    
    public HomePageViewModel(ISystemDataProvider systemDataProvider, ISystemInformationProvider systemInformationProvider,IGpuDataModels gpuDataModels, INetworkDataModels networkDataModels)
    {
        PageNames = PageNames.Home;
        _gpuDataModels = gpuDataModels;
        _networkDataModels = networkDataModels;
        _systemDataProvider = systemDataProvider;

        SelectedNetworkSpeedType = NetworkSpeedTypes[0];
        CpuName = systemInformationProvider.GetCpuName();
        GpuName = systemInformationProvider.GetGpuNames();
        (_ramType, _ramSpeed) = systemInformationProvider.GetRamInfo();
        RamDetails = $"{_ramType} {_ramSpeed}";
        MachineName = systemInformationProvider.GetMachineName();
        OsName = systemInformationProvider.GetOsVersion();
        // IpAddress = _networkDataModels.GetIpAddress();
        NetWorktType = _networkDataModels.GetConnectionType().ToString();
        _ = StartPollingLoopAsync(_cts.Token, SelectedNetworkSpeedType);
        _ = CdriveDataUpdateLoopAsync(_cts.Token);
        _ = UpTimeDataUpdateLoopAsync(_cts.Token);
        DriveDataGetter();
    }
    
    partial void OnSelectedNetworkSpeedTypeChanged(string? value)
    {
        if (!string.IsNullOrEmpty(value))
            _ = RestartPollingLoopAsync(value);
    }
    
    public DateTime UpTimeData => DateTime.TryParse(UpTime, out var result) ? result : Convert.ToDateTime(0);
    
    public async Task StartPollingLoopAsync(CancellationToken cancellationToken, string netType)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                var cpuTask = Task.Run(() => _systemDataProvider.GetCpuLoadData(), cancellationToken);
                var ramTask = Task.Run(() => _systemDataProvider.GetRamLoadData(), cancellationToken);
                var gpuTask = Task.Run(() => _gpuDataModels.GetGpu3DEngineData(), cancellationToken);
                var netTask = (netType == NetworkSpeedTypes[0]) ? Task.Run(() => _networkDataModels.GetDownloadSpeed(), cancellationToken) : Task.Run(() => _networkDataModels.GetUploadSpeed(), cancellationToken);

                await Task.WhenAll(cpuTask, ramTask, gpuTask, netTask);
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    lock (Sync)
                    {
                        var now = DateTime.Now;
                        MinLimit = now.AddSeconds(-30).Ticks;
                        MaxLimit = now.Ticks;

                        DisplayCpuData = UpdateDataList(cpuTask.Result, CpuLoadData, now);
                        DisplayGpuData = UpdateDataList(gpuTask.Result, GpuLoadData, now);
                        DisplayRamData = UpdateDataList(ramTask.Result, RamLoadData, now);
                        DisplayNetWorkSpeed = $"{UpdateDataList(netTask.Result,NetworkSpeed,now, false)} Mbps";
                        
                        Seperators = GetSeparators();
                    }
                });
            }
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(StartPollingLoopAsync));
        }
    }
    
    private readonly object _pollingLock = new();

    public async Task RestartPollingLoopAsync(string netType)
    {
        CancellationToken token;

        lock (_pollingLock)
        {
            _pollingCts?.Cancel();
            _pollingCts?.Dispose();
            _pollingCts = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
            token = _pollingCts.Token;
        }

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            lock (Sync)
            {
                NetworkSpeed.Clear();
                DisplayNetWorkSpeed = string.Empty;
            }
        });

        _ = StartPollingLoopAsync(token, netType);
    }
    
    public async Task CdriveDataUpdateLoopAsync(CancellationToken cancellationToken)
    {
        var timer = new PeriodicTimer(TimeSpan.FromMinutes(10));
        try
        {
            do
            {
                var cDriveTask = await Task.Run(() => _systemDataProvider.GetDriveInfo());
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    CDriveSpaceLeft = cDriveTask["C:\\"]["Available Space"];
                    TotalCdrive = cDriveTask["C:\\"]["Total Space"];
                    Data =
                    [
                        new("Allocated space", (TotalCdrive - CDriveSpaceLeft)),
                        new("Available Space", CDriveSpaceLeft)
                    ];
                });
            } while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(CdriveDataUpdateLoopAsync));
        }
    }

    private void DriveDataGetter()
    {
        var driveDatas = _systemDataProvider.GetDriveInfo();
        var names = new List<string>();
        var usedValues = new List<double>();
        var availableValues = new List<double>();
        var totalValues = new List<double>();

        foreach (var driveData in driveDatas)
        {
            double total = Convert.ToDouble(driveData.Value["Total Space"]);
            double available = Convert.ToDouble(driveData.Value["Available Space"]);

            names.Add(driveData.Key);
            usedValues.Add(total - available);
            availableValues.Add(available);
            totalValues.Add(total);
        }

        DriveChart =
        [
            new ChartData
            {
                DriveNames = names,
                UsedDriveStorage = usedValues.ToArray(),
                AvailableDriveStorage = availableValues.ToArray(),
                TotalDriveStorage = totalValues.ToArray()
            }
        ];
    }
    
    public async Task UpTimeDataUpdateLoopAsync(CancellationToken cancellationToken)
    {
        var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(900));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                var upTimeTask = Task.Run(() => _systemDataProvider.GetSystemUptime(), cancellationToken);

                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    UpTime = $"{TimeSpan.FromSeconds(upTimeTask.Result).Hours}:{TimeSpan.FromSeconds(upTimeTask.Result).Minutes}:{TimeSpan.FromSeconds(upTimeTask.Result).Seconds}";
                });
            }
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(UpTimeDataUpdateLoopAsync));
        }
    }
    
    private static double[] GetSeparators()
    {
        var now = DateTime.Now;

        return
        [
            now.AddSeconds(-30).Ticks,
            now.AddSeconds(-25).Ticks,
            now.AddSeconds(-20).Ticks,
            now.AddSeconds(-15).Ticks,
            now.AddSeconds(-10).Ticks,
            now.AddSeconds(-5).Ticks,
            now.Ticks
        ];
    }
    private static string Formatter(DateTime date)
    {
        double secsAgo = (DateTime.Now - date).TotalSeconds;
        return secsAgo < 1 ? "now" : $"{secsAgo:N0}s ago";
    }
    private static string UpdateDataList( ref readonly double data, ObservableCollection<DateTimePoint> dataArray,ref readonly DateTime now, bool shouldPercent = true)
    {
        dataArray.Add(new DateTimePoint(now, data));
        if (dataArray.Count >= 40) dataArray.RemoveAt(0);
        if (shouldPercent)
        {
            return $"{data.ToString("F")}%";
        }
        return data.ToString("F");
    }
}