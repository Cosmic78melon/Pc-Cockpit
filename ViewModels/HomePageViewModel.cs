    using System;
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

        public Func<ChartPoint, string> Formatter => point => $"{Name}";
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
        [ObservableProperty] public double _cDriveSpaceLeft;
        [ObservableProperty] public double _totalCdrive;
        // ! BUG: The Pie Chart of the Drive and the data is way to fucked
        public HomePageViewModel(ISystemDataProvider systemDataProvider, IGpuDataModels gpuDataModels, INetworkDataModels networkDataModels)
        {
            PageNames = PageNames.Home;
            _systemDataProvider = systemDataProvider;
            _gpuDataModels = gpuDataModels;
            _networkDataModels = networkDataModels;
            (CDriveSpaceLeft, TotalCdrive) = _systemDataProvider.GetCDriveInfo();

            _ = StartPollingLoopAsync(_cts.Token);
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
        
        public void Dispose()
        {
            _cts.Cancel();
            _cts.Dispose();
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