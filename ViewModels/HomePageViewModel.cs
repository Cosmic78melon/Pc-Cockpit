using System;
using LiveChartsCore.Kernel;

namespace ScreenTimeTracker.ViewModels;

public partial class PieData(string name, double value)
{
    public string Name { get; set; } = name;
    public double[] Values { get; set; } = [value];

    public Func<ChartPoint, string> Formatter => point => $"{Name}";
}
public class HomePageViewModel: ViewModelBase
{
    // * "? == temporary values"
    
    // ? For Gauge Chart
    public int Value { get; } = 30;
    
    // ? For Line Graph 
    public double[] Values { get; set; } =
        [200, 558, 458, 249, 457, 339, 587];

    public Func<double, string> LabelFormatter { get; set; } =
        value => value.ToString("N2");
    
    
    // ? For Pie Chart
    public PieData[] Data { get; set; } = [
        new("Mary", 10),
        new("John", 20),
        new("Alice", 30),
        new("Bob", 40),
        new("Charlie", 50)
    ];
}