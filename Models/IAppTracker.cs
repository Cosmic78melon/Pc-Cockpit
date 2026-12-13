using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Pc_Cockpit.Models;

public interface IAppTracker
{
    public void BeginTracking(CancellationTokenSource cancellationToken);
    public void StopTracking(CancellationTokenSource cancellationToken);
    public IReadOnlyDictionary<string, TimeSpan> GetTrackedProcesses();
    public bool LimitDataStoring(double TotalDays);
}