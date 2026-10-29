using System;
using System.Linq;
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

    public Func<ChartPoint, string> Formatter => point => $"{Name}";
}
public partial class HomePageViewModel: PageViewModel
{
    private readonly DispatcherTimer _timer;
    private ISystemDataProvider _systemDataProvider;
    private IGpuDataModels _gpuDataModels;
    private INetworkDataModels _networkDataModels;

    public static int size = 15;
    [ObservableProperty] public double[] _cpuLoadData = new double[size];
    [ObservableProperty] public double[] _gpuLoadData = new double[size];
    [ObservableProperty] public double[] _ramLoadData = new double[size];
    [ObservableProperty] public double[] _downloadSpeed = new double[size];
    [ObservableProperty] public double _cDriveSpaceLeft;
    [ObservableProperty] public double _totalCdrive;
    
    public HomePageViewModel()
    {
        PageNames = PageNames.Home;
    }
    
    public HomePageViewModel(ISystemDataProvider systemDataProvider, IGpuDataModels gpuDataModels, INetworkDataModels networkDataModels)
    {
        _systemDataProvider = systemDataProvider;
        _gpuDataModels = gpuDataModels;
        _networkDataModels = networkDataModels;

        (CDriveSpaceLeft, TotalCdrive) = _systemDataProvider.GetCDriveInfo(); 
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };

        _timer.Tick += (sender, e) => {
            _ = UpdateCpuLoadData();
            _ = UpdateLoadRamData();
            _ = UpdateLoadGpuData();
            _ = NetworkSpeed();
        } ;
    }
    
    private async Task UpdateCpuLoadData()
    {
        double cpuLoad = await Task.Run(() => _systemDataProvider.GetCpuLoadData());

        var updatedData = CpuLoadData.ToArray();
        Array.Copy(
            updatedData, 1,
            updatedData, 0,
            updatedData.Length - 1);

        updatedData[^1] = cpuLoad;
        CpuLoadData = updatedData;
    }
    // ! BUG: The Data os not updating every second
    private async Task UpdateLoadRamData()
    {
        double data = await Task.Run(() => _systemDataProvider.GetRamLoadData());
        var updatedData = RamLoadData.ToArray();
        Array.Copy(
            updatedData, 1,
            updatedData, 0,
            updatedData.Length -1);
        updatedData[^1] = data;
        RamLoadData = updatedData;
    }
    private async Task UpdateLoadGpuData()
    {
        double data = await Task.Run(() => _gpuDataModels.GetGpu3DEngineData());
        var updatedData = GpuLoadData.ToArray();
        Array.Copy(
            updatedData, 1,
            updatedData, 0,
            updatedData.Length -1);
        updatedData[^1] = data;
        GpuLoadData = updatedData;
    }
    private async Task NetworkSpeed()
    {
        double data = await Task.Run(() => _networkDataModels.GetDownloadSpeed());
        var updatedData = DownloadSpeed.ToArray();
        Array.Copy(
            updatedData, 1,
            updatedData, 0,
            updatedData.Length -1);
        updatedData[^1] = data;
        DownloadSpeed = updatedData;
    }

    // * "? == temporary values"    
    public Func<double, string> LabelFormatter { get; set; } =
        value => value.ToString("N2");
    
    
    // ? For Pie Chart
    public PieData[] Data { get; set; } = [
        new("Mary", 80),
        new("John", 20),
        new("Alice", 30),
        new("Bob", 40),
        new("Charlie", 50)
    ];
}