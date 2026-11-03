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
    private IGpuDataModels _gpuDataModels;
    private INetworkDataModels _networkDataModels;

    public static int size = 15;
    [ObservableProperty] public ObservableCollection<DateTimePoint> _cpuLoadData = [];
    [ObservableProperty] public ObservableCollection<DateTimePoint> _gpuLoadData = [];
    [ObservableProperty] public ObservableCollection<DateTimePoint> _ramLoadData = [];
    [ObservableProperty] public ObservableCollection<DateTimePoint> _downloadSpeed = [];
    [ObservableProperty] public string _upTime = String.Empty;
    [ObservableProperty] public string _displayCpuData = String.Empty; 
    [ObservableProperty] public string _displayGpuData = String.Empty; 
    [ObservableProperty] public string _displayRamData = String.Empty; 
    [ObservableProperty] public string _displayDownloadSpeed = String.Empty; 
    [ObservableProperty] public double[] _seperators = new double[size];
    public Func<DateTime, string> LabelsFormatter { get; } = Formatter;
    public object Sync { get; } = new object();
    
    [ObservableProperty] public double _minLimit;
    [ObservableProperty] public double _maxLimit;
    
    public static double CDriveSpaceLeft;
    [ObservableProperty] public static double _totalCdrive = 0.0;
    [ObservableProperty] public ObservableCollection<PieData> _data = new(); 
    
    public HomePageViewModel(ISystemDataProvider systemDataProvider, IGpuDataModels gpuDataModels, INetworkDataModels networkDataModels)
    {
        PageNames = PageNames.Home;
        _systemDataProvider = systemDataProvider;
        _gpuDataModels = gpuDataModels;
        _networkDataModels = networkDataModels;

        _ = StartPollingLoopAsync(_cts.Token);
        _ = CdriveDataUpdateLoopAsync(_cts.Token);
        _ = UpTimeDataUpdateLoopAsync(_cts.Token);
        }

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
                        Seperators = GetSeparators();
                    }                   
                });
            }
        }
        catch (OperationCanceledException)
        {
            //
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