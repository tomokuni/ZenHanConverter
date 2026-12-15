using EsUtil.ZenHanConverter.App.Core.Models;
using System;
using System.IO;
using Xunit;

namespace EsUtil.ZenHanConverter.Tests.App.Core.Models;

/// <summary><see cref="AppPaths"/> の旧フォルダー移行を検証します。</summary>
public sealed class AppPathsTests : IDisposable
{
    private readonly string _tempDirectory = TestHelper.CreateTempDirectory();

    /// <summary>テストで生成した一時ディレクトリと配下のファイルを削除します。</summary>
    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    [Fact]
    internal void Migrate_旧フォルダーからサブフォルダーを含めて移行する()
    {
        var root = Path.Combine(_tempDirectory, "current");
        var oldRoot = Path.Combine(_tempDirectory, "old");
        var nested = Path.Combine(oldRoot, "Presets");
        Directory.CreateDirectory(nested);
        File.WriteAllText(Path.Combine(oldRoot, "Settings.json"), "{}");
        File.WriteAllText(Path.Combine(nested, "preset.json"), "{}");

        var migrated = AppPaths.Migrate(root, oldRoot);

        Assert.Equal(2, migrated);
        Assert.True(File.Exists(Path.Combine(root, "Settings.json")));
        Assert.True(File.Exists(Path.Combine(root, "Presets", "preset.json")));
        Assert.True(Directory.Exists(oldRoot));
    }

    [Fact]
    internal void Migrate_現在のフォルダーがある場合は移行しない()
    {
        var root = Path.Combine(_tempDirectory, "current");
        var oldRoot = Path.Combine(_tempDirectory, "old");
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(oldRoot);
        var currentFile = Path.Combine(root, "Settings.json");
        var oldFile = Path.Combine(oldRoot, "Settings.json");
        File.WriteAllText(currentFile, "current");
        File.WriteAllText(oldFile, "old");

        var migrated = AppPaths.Migrate(root, oldRoot);

        Assert.Equal(0, migrated);
        Assert.Equal("current", File.ReadAllText(currentFile));
    }

    [Fact]
    internal void Migrate_現在のフォルダーに不足分だけがある場合は不足分を移行する()
    {
        var root = Path.Combine(_tempDirectory, "current");
        var oldRoot = Path.Combine(_tempDirectory, "old");
        var nested = Path.Combine(oldRoot, "Presets");
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(nested);
        var currentFile = Path.Combine(root, "Settings.json");
        var nestedFile = Path.Combine(nested, "preset.json");
        File.WriteAllText(currentFile, "current");
        File.WriteAllText(Path.Combine(oldRoot, "Settings.json"), "old");
        File.WriteAllText(nestedFile, "preset");

        var migrated = AppPaths.Migrate(root, oldRoot);

        Assert.Equal(1, migrated);
        Assert.Equal("current", File.ReadAllText(currentFile));
        Assert.True(File.Exists(Path.Combine(root, "Presets", "preset.json")));
    }

    [Fact]
    internal void Migrate_一部だけコピーに失敗する場合はその他のファイルを移行する()
    {
        var root = Path.Combine(_tempDirectory, "current");
        var oldRoot = Path.Combine(_tempDirectory, "old");
        var nested = Path.Combine(oldRoot, "Presets");
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(nested);
        Directory.CreateDirectory(Path.Combine(root, "Settings.json"));
        File.WriteAllText(Path.Combine(oldRoot, "Settings.json"), "old");
        File.WriteAllText(Path.Combine(nested, "preset.json"), "preset");

        var migrated = AppPaths.Migrate(root, oldRoot);

        Assert.Equal(1, migrated);
        Assert.True(Directory.Exists(Path.Combine(root, "Settings.json")));
        Assert.True(File.Exists(Path.Combine(root, "Presets", "preset.json")));

        Directory.Delete(Path.Combine(root, "Settings.json"));
        migrated = AppPaths.Migrate(root, oldRoot);

        Assert.Equal(1, migrated);
        Assert.Equal("old", File.ReadAllText(Path.Combine(root, "Settings.json")));
        Assert.True(File.Exists(Path.Combine(root, "Presets", "preset.json")));
    }

    [Fact]
    internal void Migrate_旧フォルダーがない場合は移行しない()
    {
        var root = Path.Combine(_tempDirectory, "current");
        var oldRoot = Path.Combine(_tempDirectory, "old");

        var migrated = AppPaths.Migrate(root, oldRoot);

        Assert.Equal(0, migrated);
        Assert.False(Directory.Exists(root));
    }
}
