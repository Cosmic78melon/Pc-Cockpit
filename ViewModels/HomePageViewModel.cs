using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using LiveChartsCore.Kernel;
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
    [ObservableProperty] public double[] _cpuLoadData = new double[size];
    [ObservableProperty] public double[] _gpuLoadData = new double[size];
    [ObservableProperty] public double[] _ramLoadData = new double[size];
    [ObservableProperty] public double[] _downloadSpeed = new double[size];
    [ObservableProperty] public string _upTime = String.Empty;
    public static double CDriveSpaceLeft = 0.0;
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
                    CpuLoadData = AppendAndShift(CpuLoadData, cpuTask.Result);
                    GpuLoadData = AppendAndShift(GpuLoadData, gpuTask.Result);
                    RamLoadData = AppendAndShift(RamLoadData, ramTask.Result);
                    DownloadSpeed = AppendAndShift(DownloadSpeed, netTask.Result);
                    
                });
            }
        }
        catch (OperationCanceledException)
        {
            //
        }
    }
    private double[] AppendAndShift(double[] data, double newVal)
    {
        var updatedData = data.ToArray();
        Array.Copy(
            updatedData, 1,
            updatedData, 0,
            updatedData.Length - 1);

        updatedData[^1] = newVal;
        return updatedData;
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
    public Func<double, string> LabelFormatter { get; set; } =
        value => value.ToString("N2");
}