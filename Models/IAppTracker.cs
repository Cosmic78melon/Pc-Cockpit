using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Pc_Cockpit.Models;

public interface IAppTracker
{
    public void BeginTracking(CancellationTokenSource cancellationToken);
    public Task StopTracking(CancellationTokenSource cancellationToken);
    public IReadOnlyDictionary<string, TimeSpan> GetTrackedProcesses();
    public Task<bool> LimitDataStoring(double TotalDays, CancellationToken ctsToken);
    public Task WriteActivityData(CancellationToken cancellationToken);
}