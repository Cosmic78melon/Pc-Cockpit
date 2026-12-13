using System.Collections.Generic;

namespace Pc_Cockpit.Models;

public interface IGetAppPreferenceData
{
    public Dictionary<string, double> GetPreferencedata();
    public void WriteUserAppPreference(string dataPoint, double value);
}