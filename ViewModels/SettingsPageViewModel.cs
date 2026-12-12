using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ScreenTimeTracker.Data;
using ScreenTimeTracker.Models;
using ScreenTimeTracker.Models.Logging;

namespace ScreenTimeTracker.ViewModels;

public class DateLimitType
{
    public string? DateLimitString { get; set; }
    public TimeSpan? DateLimit { get; set; }
}

public partial class SettingsPageViewModel: PageViewModel
{
    private IGetAppPreferenceData _getAppPreferenceData;
    public ObservableCollection<DateLimitType> DateLimits { get; set; } =
    [
        new DateLimitType
        {
            DateLimit = TimeSpan.FromDays(7),
            DateLimitString = "1 Week"
        },
        new DateLimitType
        {
            DateLimit = TimeSpan.FromDays(14),
            DateLimitString = "2 Week"
        },
        new DateLimitType
        {
            DateLimit = TimeSpan.FromDays(30),
            DateLimitString = "1 month"
        },
        new DateLimitType
        {
            DateLimit = TimeSpan.FromDays(90),
            DateLimitString = "3 month"
        },
        new DateLimitType
        {
            DateLimit = TimeSpan.FromDays(180),
            DateLimitString = "6 month"
        },
        new DateLimitType
        {
            DateLimit = TimeSpan.FromDays(365),
            DateLimitString = "1 Year"
        },
        new DateLimitType
        {
            DateLimit = TimeSpan.FromDays(365*2),
            DateLimitString = "2 Year"
        },
        new DateLimitType
        {
            DateLimit = TimeSpan.FromDays(365*5),
            DateLimitString = "5 Year"
        },
        new DateLimitType
        {
            DateLimit = TimeSpan.FromDays(3650),
            DateLimitString = "10 Year"
        },
    ];
    
    [ObservableProperty] private DateLimitType _selectedDateLimit;
    
    
    public SettingsPageViewModel(IGetAppPreferenceData getAppPreferenceData)
    {
        PageNames = PageNames.Settings; // ? This has to be in ALL the page view model file else button wouldn't glow 
        _getAppPreferenceData = getAppPreferenceData;

        if (_getAppPreferenceData != null && 
            _getAppPreferenceData.GetPreferencedata().TryGetValue("DateLimit", out double savedDays))
        {
            foreach (var dateLimitType in DateLimits)
            {
                if (dateLimitType.DateLimit?.TotalDays == savedDays)
                {
                    SelectedDateLimit = dateLimitType;
                }
            }
        }
    }
    
    partial void OnSelectedDateLimitChanged(DateLimitType? value)
    {
        if (value?.DateLimit is { } limit)
        {
            _getAppPreferenceData.WriteUserAppPreference("DateLimit", limit.TotalDays);
        }
    }
}
