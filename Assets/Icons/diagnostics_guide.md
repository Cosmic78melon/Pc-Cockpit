# System Diagnostics Implementation Guide

This document explains how to cross-platform retrieve **System Name**, **CPU/GPU metrics**, **RAM utilization**, and **System Awake Time (Uptime)** using cross-platform tools.

---

## 1. Operating System Native Commands

If you do not want to write code, you can fetch these metrics directly via your OS terminal:

### Windows (PowerShell / Command Prompt)
* **System Name:** `hostname`
* **CPU/RAM Utilization:** `taskmgr` (GUI) or `Get-CimInstance Win32_OperatingSystem | Select-Object TotalVisibleMemorySize, FreePhysicalMemory`
* **System Uptime:** `(Get-Date) - (Get-CimInstance Win32_OperatingSystem).LastBootUpTime`

### Linux (Terminal)
* **System Name:** `hostname`
* **CPU/RAM Utilization:** `top` or `htop` or `free -m`
* **CPU/GPU Temp:** `sensors` (requires `lm-sensors`) or `nvidia-smi` (for NVIDIA GPUs)
* **System Uptime:** `uptime -p`

---

## 2. Python Programmatic Implementation

The most reliable cross-platform library to fetch these hardware diagnostics is `psutil`, paired with `gputil` for graphics cards.

### Prerequisites
Install the required tracking libraries in your terminal:
```bash
pip install psutil gputil
```

### Python Script
Save the code below as `diagnostics.py` and run it:

```python
import os
import platform
import time
import psutil

try:
    import gputil
except ImportError:
    gputil = None

def get_system_diagnostics():
    print("=== System Diagnostics ===")
    
    # 1. System Name
    system_name = platform.node()
    print(f"System Name: {system_name}")
    
    # 2. CPU Utilization and Temperature
    cpu_usage = psutil.cpu_percent(interval=1)
    print(f"CPU Utilization: {cpu_usage}%")
    
    # CPU Temperature (Supported mainly on Linux/macOS, Windows requires admin/specific libraries)
    cpu_temp = "N/A"
    if hasattr(psutil, "sensors_temperatures"):
        temps = psutil.sensors_temperatures()
        if "coretemp" in temps:
            cpu_temp = f"{temps['coretemp'][0].current}°C"
        elif temps:
            # Grab the first available temperature sensor
            for name, entries in temps.items():
                if entries:
                    cpu_temp = f"{entries[0].current}°C"
                    break
    print(f"CPU Temperature: {cpu_temp}")
    
    # 3. GPU Utilization and Temperature
    gpu_util = "N/A"
    gpu_temp = "N/A"
    if gputil:
        gpus = gputil.getGPUs()
        if gpus:
            gpu_util = f"{gpus[0].load * 100}%"
            gpu_temp = f"{gpus[0].temperature}°C"
    print(f"GPU Utilization: {gpu_util}")
    print(f"GPU Temperature: {gpu_temp}")
    
    # 4. RAM Utilization
    ram = psutil.virtual_memory()
    print(f"RAM Utilization: {ram.percent}% (Used: {ram.used / (1024**3):.2f} GB / Total: {ram.total / (1024**3):.2f} GB)")
    
    # 5. System Awake Time (Uptime)
    boot_time = psutil.boot_time()
    uptime_seconds = time.time() - boot_time
    
    days = int(uptime_seconds // (24 * 3600))
    hours = int((uptime_seconds % (24 * 3600)) // 3600)
    minutes = int((uptime_seconds % 3600) // 60)
    seconds = int(uptime_seconds % 60)
    
    print(f"System Awake Time: {days}d {hours}h {minutes}m {seconds}s")

if __name__ == "__main__":
    get_system_diagnostics()
```

---

## 3. Platform Metric Availability Matrix

| Metric | Windows | Linux | macOS | Notes |
| :--- | :--- | :--- | :--- | :--- |
| **System Name** | Yes | Yes | Yes | Built-in via `platform` module |
| **CPU Utilization** | Yes | Yes | Yes | Accurate real-time sampling |
| **CPU Temperature** | Admin Required | Yes | Yes | Linux uses `sensors_temperatures()`, Windows requires WMI provider privileges |
| **GPU Utilization/Temp**| Yes | Yes | Yes | Dependent on proprietary driver libraries (e.g., NVIDIA CUDA NVML) |
| **RAM Utilization** | Yes | Yes | Yes | Tracks global physical memory state |
| **System Awake Time** | Yes | Yes | Yes | Derived reliably from the kernel boot counter |
