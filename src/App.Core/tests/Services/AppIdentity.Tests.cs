using EsUtil.ZenHanConverter.App.Core.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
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
    internal void ネイティブアイコン資源_は共有のICOを埋め込む()
    {
        var root = FindRepositoryRoot();
        var iconPath = Path.Combine(
            root,
            "src",
            "App.Core",
            "src",
            "Icons",
            AppIdentity.NativeIconFileName);

        Assert.True(File.Exists(iconPath), $"共有アイコンがありません: {iconPath}");

        using var stream = File.OpenRead(iconPath);
        Span<byte> header = stackalloc byte[6];
        Assert.True(stream.Read(header) == header.Length, "ICO のヘッダーが短すぎます。");
        Assert.Equal(0, header[0]);
        Assert.Equal(0, header[1]);
        Assert.Equal(1, header[2]);
        Assert.Equal(0, header[3]);

        var imageCount = header[4] | (header[5] << 8);
        Assert.True(imageCount > 0, "ICO にアイコン画像がありません。");

        var sizes = new HashSet<int>();
        Span<byte> directoryEntry = stackalloc byte[16];
        for (var index = 0; index < imageCount; index++)
        {
            Assert.True(
                stream.Read(directoryEntry) == directoryEntry.Length,
                $"ICO の画像ディレクトリが不足しています: {index}");

            var width = directoryEntry[0] == 0 ? 256 : directoryEntry[0];
            var height = directoryEntry[1] == 0 ? 256 : directoryEntry[1];
            Assert.Equal(width, height);
            sizes.Add(width);
        }

        Assert.Contains(16, sizes);
        Assert.Contains(32, sizes);
        Assert.Contains(48, sizes);
        Assert.Contains(256, sizes);

        var targets = File.ReadAllText(
            Path.Combine(root, "Directory.Build.targets"),
            System.Text.Encoding.UTF8);

        Assert.Contains("<ApplicationIcon", targets, StringComparison.Ordinal);
        Assert.Contains(AppIdentity.NativeIconFileName, targets, StringComparison.Ordinal);
        Assert.Contains("OutputType", targets, StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ZenHanConverter.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("リポジトリのルートが見つかりません。");
    }

    [Fact]
    internal void ネイティブアイコン資源_は4プロジェクトの実効設定へ埋め込む()
    {
        var root = FindRepositoryRoot();
        var iconPath = Path.Combine(
            root,
            "src",
            "App.Core",
            "src",
            "Icons",
            AppIdentity.NativeIconFileName);

        string[] projectPaths =
        [
            Path.Combine(root, "src", "App.AvaloniaUI", "src", "App.AvaloniaUI.csproj"),
            Path.Combine(root, "src", "App.MewUI", "src", "App.MewUI.csproj"),
            Path.Combine(root, "src", "App.WinForms", "src", "App.WinForms.csproj"),
            Path.Combine(root, "src", "App.WinUI3", "src", "App.WinUI3.csproj"),
        ];

        foreach (var projectPath in projectPaths)
        {
            var properties = GetEffectiveProperties(projectPath);
            Assert.Equal("WinExe", properties.OutputType);
            Assert.True(
                string.Equals(
                    iconPath,
                    properties.ApplicationIcon,
                    StringComparison.OrdinalIgnoreCase),
                $"{Path.GetFileName(projectPath)} の ApplicationIcon が共有 ICO ではありません: {properties.ApplicationIcon}");
        }
    }

    private static (string OutputType, string ApplicationIcon) GetEffectiveProperties(string projectPath)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                WorkingDirectory = FindRepositoryRoot(),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            },
        };
        process.StartInfo.ArgumentList.Add("msbuild");
        process.StartInfo.ArgumentList.Add(projectPath);
        process.StartInfo.ArgumentList.Add("-getProperty:OutputType");
        process.StartInfo.ArgumentList.Add("-getProperty:ApplicationIcon");
        process.StartInfo.ArgumentList.Add("-nologo");

        Assert.True(process.Start(), $"{Path.GetFileName(projectPath)} の MSBuild を開始できません。");
        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        var completed = process.WaitForExit(120_000);
        if (!completed)
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
        }

        var output = outputTask.GetAwaiter().GetResult();
        var error = errorTask.GetAwaiter().GetResult();
        Assert.True(completed, $"{Path.GetFileName(projectPath)} の MSBuild がタイムアウトしました。");
        Assert.True(
            process.ExitCode == 0,
            $"{Path.GetFileName(projectPath)} の MSBuild が失敗しました: {error}");

        using var document = JsonDocument.Parse(output);
        var properties = document.RootElement.GetProperty("Properties");
        var outputType = properties.GetProperty("OutputType").GetString();
        var applicationIcon = properties.GetProperty("ApplicationIcon").GetString();

        return (
            outputType ?? string.Empty,
            applicationIcon ?? string.Empty);
    }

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
