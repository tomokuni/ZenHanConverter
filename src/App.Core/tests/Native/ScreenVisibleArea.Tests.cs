using EsUtil.ZenHanConverter.App.Core.Native;
using Xunit;

namespace EsUtil.ZenHanConverter.Tests.App.Core.Native;

/// <summary><see cref="ScreenVisibleArea"/> の DIP と物理ピクセルの換算を検証します。</summary>
public sealed class ScreenVisibleAreaTests
{
    [Theory]
    [InlineData(0.5, 1.0, 1)]
    [InlineData(1.5, 1.0, 2)]
    [InlineData(2.5, 1.0, 3)]
    [InlineData(0.5, 1.5, 1)]
    [InlineData(0.75, 1.5, 1)]
    [InlineData(0.25, 1.5, 0)]
    [InlineData(-0.5, 1.0, -1)]
    internal void ToPhysical_は0_5を0から遠い側へ丸める(double dip, double scale, int expected)
    {
        Assert.Equal(expected, ScreenVisibleArea.ToPhysical(dip, scale));
    }

    [Theory]
    [InlineData(120, 1.0, 120.0)]
    [InlineData(120, 1.5, 80.0)]
    [InlineData(120, 0.0, 120.0)]
    [InlineData(120, -1.0, 120.0)]
    internal void ToDip_はスケールで割った値を返す(int physical, double scale, double expected)
    {
        Assert.Equal(expected, ScreenVisibleArea.ToDip(physical, scale), 10);
    }
}
