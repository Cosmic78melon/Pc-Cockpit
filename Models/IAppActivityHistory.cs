using System;
using System.Collections.Generic;

namespace Pc_Cockpit.Models;

public interface IAppActivityHistory
{
    public Dictionary<string, Dictionary<string, TimeSpan>> GetAppActivitieHistory();
}