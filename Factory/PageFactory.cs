using System;
using ScreenTimeTracker.Data;
using ScreenTimeTracker.ViewModels;

namespace ScreenTimeTracker.Factory;

public class PageFactory
{
    private readonly Func<PageNames, PageViewModel> _pageFactory;

    public PageFactory(Func<PageNames, PageViewModel> factory)
    {
        _pageFactory = factory;
    }
    
    public PageViewModel GetPageViewModel(PageNames pageName) => _pageFactory.Invoke(pageName);
}