using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ScreenTimeTracker.Models;

public interface IAppTracker
{
    public void BeginTracking(CancellationTokenSource cancellationToken);
    public void StopTracking(CancellationTokenSource cancellationToken);
    public IReadOnlyDictionary<string, TimeSpan> GetTrackedProcesses();
    public bool LimitDataStoring(double TotalDays);
}