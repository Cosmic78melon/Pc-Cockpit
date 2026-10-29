using System;
using ScreenTimeTracker.Data;

namespace ScreenTimeTracker.ViewModels;

public class PussData(string name, double value)
{
    public string Name { get; set; } = name;
    public double[] Values { get; set; } = [value];
}
public class SettingsPageViewModel: PageViewModel
{
    public SettingsPageViewModel()
    {
        PageNames = PageNames.Settings;
    }
    public PussData[] Mommy { get; set; } = [
        new("Mary", 10),
        new("John", 20),
        new("Alice", 30),
        new("Bob", 40),
        new("Charlie", 50)
    ];
}