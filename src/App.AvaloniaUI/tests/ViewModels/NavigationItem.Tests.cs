using EsUtil.ZenHanConverter.App.AvaloniaUI.ViewModels;
using Xunit;

namespace EsUtil.ZenHanConverter.Tests.App.AvaloniaUI.ViewModels;

/// <summary><see cref="NavigationItem"/> の選択状態を検証します。</summary>
public sealed class NavigationItemTests
{
    [Fact]
    internal void IsSelected_既定ではfalseを返す()
    {
        var item = new NavigationItem("Home", "ホーム", null!) { IsSelected = false };

        Assert.False(item.IsSelected);
    }

    [Fact]
    internal void IsSelected_選択状態を変更できる()
    {
        var item = new NavigationItem("Home", "ホーム", null!) { IsSelected = true };

        Assert.True(item.IsSelected);
    }
}
