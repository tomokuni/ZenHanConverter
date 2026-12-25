using EsUtil.ZenHanConverter.App.WinForms.Helpers;
using EsUtil.ZenHanConverter.App.WinForms.ViewModels;
using System.Drawing;
using Xunit;

namespace EsUtil.ZenHanConverter.Tests.App.WinForms.Helpers;

/// <summary><see cref="FluentIcons"/> のアイコン生成を検証します。</summary>
public sealed class FluentIconsTests
{
    [Fact]
    internal void ConvertRange_は16x16で透明でない画素を持つ()
        => AssertIcon(FluentIcons.ConvertRange);

    [Fact]
    internal void Settings_は16x16で透明でない画素を持つ()
        => AssertIcon(FluentIcons.Settings);

    [Fact]
    internal void TextFont_は16x16で透明でない画素を持つ()
        => AssertIcon(FluentIcons.TextFont);

    [Fact]
    internal void Get_は種別に対応するアイコンを返す()
    {
        Assert.Same(FluentIcons.ConvertRange, FluentIcons.Get(NavigationIcon.ConvertRange));
        Assert.Same(FluentIcons.Settings, FluentIcons.Get(NavigationIcon.Settings));
    }

    [Fact]
    internal void CreateWindowIcon_は指定サイズのアイコンを返す()
    {
        var first = FluentIcons.CreateWindowIcon(32);
        var second = FluentIcons.CreateWindowIcon(32);

        Assert.Equal(32, first.Width);
        Assert.Equal(32, first.Height);
        Assert.NotSame(first, second);
    }

    /// <summary>アイコンの大きさと、描画されていること（透明でない画素があること）を確かめます。</summary>
    /// <param name="icon">検証するアイコン画像。</param>
    private static void AssertIcon(Image icon)
    {
        using var bitmap = new Bitmap(icon);

        Assert.Equal(16, bitmap.Width);
        Assert.Equal(16, bitmap.Height);

        var hasVisiblePixel = false;
        for (var y = 0; y < bitmap.Height && !hasVisiblePixel; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).A > 0)
                {
                    hasVisiblePixel = true;
                    break;
                }
            }
        }

        Assert.True(hasVisiblePixel);
    }
}
