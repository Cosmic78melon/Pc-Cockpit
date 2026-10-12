namespace ScreenTimeTracker.ViewModels;

public class HomePageViewModel: ViewModelBase
{
    public int Value { get; } = 30;
    public double[] Values1 { get; set; } =
        [5, 0, 5, 0, 5, 0];

    public double[] Values2 { get; set; } =
        [7, 2, 7, 2, 7, 2];
}