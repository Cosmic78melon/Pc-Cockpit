using System;
using LiveChartsCore.Kernel;
using ScreenTimeTracker.Data;

namespace ScreenTimeTracker.ViewModels;


public class PiesData(string name, double value)
{
    public string Name { get; set; } = name;
    public double[] Values { get; set; } = [value];
    public Func<ChartPoint, string> Formatter => point => $"{Name}";
}

public class ActivityPageViewModel: PageViewModel
{
    public ActivityPageViewModel()
    {
        PageNames = PageNames.Activity;
    }
    public double[] Values1 { get; set; } =
        [20, 50, 40, 20, 40, 30, 50, 20, 50, 40];

    public double[] Values2 { get; set; } =
        [3, 10, 5, 3, 7, 3, 8];
    public PiesData[] Datas { get; set; } = [
        new("Mary",     10),
        new("John",     20),
        new("Alice",    30),
        new("Bob",      40)
    ];
}