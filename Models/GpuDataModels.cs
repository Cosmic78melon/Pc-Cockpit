using System;
using System.Linq;
using System.Diagnostics;
using System.Threading;

namespace ScreenTimeTracker.Models;

public class GpuDataModels: IGpuDataModels
{
    public double GetGpu3DEngineData()
    {
        var category = new PerformanceCounterCategory("GPU Engine");

        var instances = category.GetInstanceNames()
            .Where(name => name.Contains("engtype_3D"))
            .ToArray();

        var counters = instances.Select(name =>
            new PerformanceCounter(
                "GPU Engine",
                "Utilization Percentage",
                name
            )).ToArray();

        // Prime the counters
        foreach (var counter in counters)
            counter.NextValue();

        double total = 0.0;

        foreach (var counter in counters)
            total += counter.NextValue();
        Thread.Sleep(1000);

        if (total <= 0.0) total = 0.1;

        return Math.Min(total, 100);
    }
}