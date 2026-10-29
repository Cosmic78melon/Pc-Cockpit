using System;
using ScreenTimeTracker.Data;
using ScreenTimeTracker.ViewModels;

namespace ScreenTimeTracker.Factory;

public class PageFactory
{
    private readonly Func<PageNames, PageViewModel> pageFactory;

    public PageFactory(Func<PageNames, PageViewModel> factory)
    {
        pageFactory = factory;
    }
    
    public PageViewModel GetPageViewModel(PageNames pageName) => pageFactory.Invoke(pageName);
}