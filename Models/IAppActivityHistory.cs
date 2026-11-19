using System;
using System.Collections.Generic;

namespace ScreenTimeTracker.Models;

public interface IAppActivityHistory
{
    public Dictionary<string, Dictionary<string, TimeSpan>> GetPreviousAppActivities();
}