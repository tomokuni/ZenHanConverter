using EsUtil.ZenHanConverter.App.Core.Services;
using System;
using System.IO;
using Xunit;

namespace EsUtil.ZenHanConverter.Tests.App.Core.Services;

/// <summary><see cref="AppIdentity"/> と <see cref="TaskbarIdentity"/> の共通定義を検証します。</summary>
public sealed class AppIdentityTests
{
    [Fact]
    internal void 製品名は四つのUI版で共通()
        => Assert.Equal("ZenHanConverter", AppIdentity.ProductName);

    [Fact]
    internal void タスクバー識別子は逆ドメイン形式()
    {
        Assert.Equal("EsUtil.ZenHanConverter", AppIdentity.AppUserModelId);
        Assert.Contains('.', AppIdentity.AppUserModelId);
        Assert.DoesNotContain(' ', AppIdentity.AppUserModelId);
    }

    [Fact]
    internal void アイコンは共有のTextFontアイコン()
        => Assert.Equal("ic_fluent_text_font_24_filled.svg", AppIdentity.IconFileName);

    [Fact]
    internal void 保存先はLOCALAPPDATA配下の製品フォルダー()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.Equal(
            Path.Combine(localAppData, AppIdentity.ProductName),
            AppIdentity.LocalAppDataFolder);
    }

    [Fact]
    internal void 一時フォルダーはTEMP配下の製品フォルダー()
        => Assert.Equal(
            Path.Combine(Path.GetTempPath(), AppIdentity.ProductName),
            AppIdentity.TempFolder);

    [Fact]
    internal void タスクバー識別子の設定は例外にしない()
        => Assert.Equal(
            TaskbarIdentity.Apply(AppIdentity.AppUserModelId),
            TaskbarIdentity.Apply(AppIdentity.AppUserModelId));
}
