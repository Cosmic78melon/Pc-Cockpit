using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using LiveChartsCore.Defaults;
using LiveChartsCore.Kernel;
using LiveChartsCore.SkiaSharpView;
using ScreenTimeTracker.Data;
using ScreenTimeTracker.Models;
using ScreenTimeTracker.Models.Logging;

namespace ScreenTimeTracker.ViewModels;

public class PieData(string name, double value)
{
    public string Name { get; set; } = name;
    public double[] Values { get; set; } = [value];
}

public partial class HomePageViewModel: PageViewModel
{
    private readonly CancellationTokenSource _cts = new();
    private ISystemDataProvider _systemDataProvider;
    private ISystemInformationProvider _systemInformationProvider;
    private IGpuDataModels _gpuDataModels;
    private INetworkDataModels _networkDataModels;

    public static int size = 15;
    [ObservableProperty] private ObservableCollection<DateTimePoint> _cpuLoadData = [];
    [ObservableProperty] private ObservableCollection<DateTimePoint> _gpuLoadData = [];
    [ObservableProperty] private ObservableCollection<DateTimePoint> _ramLoadData = [];
    [ObservableProperty] private ObservableCollection<DateTimePoint> _downloadSpeed = [];
    [ObservableProperty] private string _upTime = String.Empty;
    [ObservableProperty] private string _displayCpuData = String.Empty; 
    [ObservableProperty] private string _displayGpuData = String.Empty; 
    [ObservableProperty] private string _displayRamData = String.Empty; 
    [ObservableProperty] private string _displayDownloadSpeed = String.Empty; 
    [ObservableProperty] private double[] _seperators = new double[size];

    [ObservableProperty] private string _cpuName = String.Empty; 
    [ObservableProperty] private string _gpuName = String.Empty; 
    [ObservableProperty] private string _ramType = String.Empty; 
    [ObservableProperty] private string _ramSpeed = String.Empty; 
    [ObservableProperty] private string _machineName = String.Empty; 
    [ObservableProperty] private string _osName = String.Empty; 
    [ObservableProperty] private string _ipAddress = String.Empty;
    public Func<DateTime, string> LabelsFormatter { get; } = Formatter;
    public object Sync { get; } = new object();
    
    [ObservableProperty] private double _minLimit;
    [ObservableProperty] private double _maxLimit;
    
    public static double CDriveSpaceLeft;
    [ObservableProperty] private static double _totalCdrive;
    [ObservableProperty] private ObservableCollection<PieData> _data = new(); 
    
    public HomePageViewModel(ISystemDataProvider systemDataProvider, ISystemInformationProvider systemInformationProvider,IGpuDataModels gpuDataModels, INetworkDataModels networkDataModels)
    {
        PageNames = PageNames.Home;
        _gpuDataModels = gpuDataModels;
        _networkDataModels = networkDataModels;
        _systemDataProvider = systemDataProvider;
        _systemInformationProvider = systemInformationProvider;
      
        CpuName = _systemInformationProvider.GetCpuName();
        GpuName = _systemInformationProvider.GetGpuNames();
        (RamType, RamSpeed) = _systemInformationProvider.GetRamInfo();
        MachineName = _systemInformationProvider.GetMachineName();
        OsName = _systemInformationProvider.GetOsVersion();
        IpAddress = _networkDataModels.GetIpAddress();
        
        _ = StartPollingLoopAsync(_cts.Token);
        _ = CdriveDataUpdateLoopAsync(_cts.Token);
        _ = UpTimeDataUpdateLoopAsync(_cts.Token);
        }

    public DateTime upTimeData => DateTime.TryParse(UpTime, out var result) ? result : Convert.ToDateTime(0);
    public async Task StartPollingLoopAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                var cpuTask = Task.Run(() => _systemDataProvider.GetCpuLoadData(), cancellationToken);
                var ramTask = Task.Run(() => _systemDataProvider.GetRamLoadData(), cancellationToken);
                var gpuTask = Task.Run(() => _gpuDataModels.GetGpu3DEngineData(), cancellationToken);
                var netTask = Task.Run(() => _networkDataModels.GetDownloadSpeed(), cancellationToken);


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
                        DisplayDownloadSpeed = UpdateDataList(netTask.Result, DownloadSpeed, now).Replace("%", " Mbps");
                        
                        // PcDataLogger.WriteInfoLogger(cpuTask.Result, gpuTask.Result, ramTask.Result, netTask.Result, 0.0, upTimeData);
                        Seperators = GetSeparators();
                    }
                });
            }
        }
        catch (OperationCanceledException)
        {
            //
        }
        catch (Exception ex)
        {
            ErrorLogger.systemErrorLogger(ex, nameof(StartPollingLoopAsync));
        }
    }
    public async Task CdriveDataUpdateLoopAsync(CancellationToken cancellationToken)
    {
        var initialData = await Task.Run(
            () => _systemDataProvider.GetCDriveInfo(),
            cancellationToken);

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            (CDriveSpaceLeft, TotalCdrive) = initialData;

            Data =
            [
                new("In Use", TotalCdrive - CDriveSpaceLeft),
                new("Space Left", CDriveSpaceLeft)
            ];
        });
        var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                var CdriveTask = Task.Run(() => _systemDataProvider.GetCDriveInfo(), cancellationToken);

                await Task.WhenAll(CdriveTask);

                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    (CDriveSpaceLeft, TotalCdrive) = CdriveTask.Result;
                    Data =
                    [
                        new("In Use", Math.Round(Convert.ToDouble(TotalCdrive - CDriveSpaceLeft), 2)),
                        new("Space Left", CDriveSpaceLeft),
                    ];
                });
            }
        }
        catch (Exception OperationCanceledException)
        {
            // ? placeholder For Saving LOGS
        }
    }
    public async Task UpTimeDataUpdateLoopAsync(CancellationToken cancellationToken)
    {
        var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(900));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                var upTimeTask = Task.Run(() => _systemDataProvider.GetSystemUptime(), cancellationToken);

                await Task.WhenAll(upTimeTask);

                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    UpTime = $"{TimeSpan.FromSeconds(upTimeTask.Result).Hours}:{TimeSpan.FromSeconds(upTimeTask.Result).Minutes}:{TimeSpan.FromSeconds(upTimeTask.Result).Seconds}";
                });
            }
        }
        catch (Exception OperationCanceledException)
        {
            // ? placeholder For Saving LOGS
        }
    }
    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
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
    private static string UpdateDataList( ref readonly double data, ObservableCollection<DateTimePoint> dataArray,ref readonly DateTime now)
    {
        dataArray.Add(new DateTimePoint(now, data));
        if (dataArray.Count >= 30) dataArray.RemoveAt(0);
        return $"{data.ToString("F")}%";
    }
}