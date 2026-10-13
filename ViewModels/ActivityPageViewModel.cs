using System;
using LiveChartsCore.Kernel;

namespace ScreenTimeTracker.ViewModels;

// ! App Loads Everything at once so it startup is very slow. do some loading magic to decrease the loading time
public class PiesData(string name, double value)
{
    public string Name { get; set; } = name;
    public double[] Values { get; set; } = [value];

    public Func<ChartPoint, string> Formatter => point => $"{Name}";
}

public class ActivityPageViewModel: ViewModelBase
{
    public PiesData[] Data { get; set; } = [
        new("Mary", 10),
        new("John", 20),
        new("Alice", 30),
        new("Bob", 40),
        new("Charlie", 50)
    ];
}