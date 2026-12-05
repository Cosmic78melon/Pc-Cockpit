using System.Collections.Generic;

namespace ScreenTimeTracker.Models;

public interface IGetAppPreferenceData
{
    public Dictionary<string, double> GetPreferencedata();
}