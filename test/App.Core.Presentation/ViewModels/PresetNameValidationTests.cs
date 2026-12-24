using EsUtil.ZenHanConverter.App.Core.Models;
using EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels;
using Xunit;

namespace EsUtil.ZenHanConverter.Tests.App.Core.Presentation.ViewModels;

/// <summary><see cref="PresetNameValidator"/> のプリセット名検証を検証します。</summary>
public sealed class PresetNameValidationTests
{
    [Fact]
    internal void Validate_空白はEmpty()
    {
        var result = PresetNameValidator.Validate("   ");

        Assert.Equal(PresetNameValidationKind.Empty, result.Kind);
        Assert.Empty(result.Name);
    }

    [Fact]
    internal void Validate_組込みプリセットはBuiltIn()
    {
        var result = PresetNameValidator.Validate(ConvertConfig.BuiltInPresetAccountingPower);

        Assert.Equal(PresetNameValidationKind.BuiltIn, result.Kind);
    }

    [Theory]
    [InlineData("preset:name")]
    [InlineData("preset/name")]
    [InlineData("preset\\name")]
    internal void Validate_使用不可文字はInvalidFileNameChars(string name)
    {
        var result = PresetNameValidator.Validate(name);

        Assert.Equal(PresetNameValidationKind.InvalidFileNameChars, result.Kind);
    }

    [Theory]
    [InlineData("built-in")]
    [InlineData("builtin")]
    [InlineData("BuiltIn")]
    [InlineData("ＢＵＩＬＴＩＮ")]
    internal void Validate_予約キーワードはReservedKeyword(string name)
    {
        var result = PresetNameValidator.Validate(name);

        Assert.Equal(PresetNameValidationKind.ReservedKeyword, result.Kind);
    }

    [Fact]
    internal void Validate_既存プリセットはExistingUserPreset()
    {
        var result = PresetNameValidator.Validate("既存プリセット", ["既存プリセット"]);

        Assert.Equal(PresetNameValidationKind.ExistingUserPreset, result.Kind);
        Assert.True(result.IsExistingUserPreset);
    }

    [Fact]
    internal void Validate_新規の有効な名前はValid()
    {
        var result = PresetNameValidator.Validate("新規プリセット");

        Assert.Equal(PresetNameValidationKind.Valid, result.Kind);
        Assert.False(result.IsExistingUserPreset);
    }

    [Fact]
    internal void Validate_前後の空白を正規化する()
    {
        var result = PresetNameValidator.Validate("  新規プリセット  ");

        Assert.Equal("新規プリセット", result.Name);
    }

    [Theory]
    [InlineData("abc", false)]
    [InlineData("a:b", true)]
    [InlineData("a/b", true)]
    internal void ContainsInvalidFileNameChars_使用不可文字を判定する(string name, bool expected)
        => Assert.Equal(expected, PresetNameValidator.ContainsInvalidFileNameChars(name));

    [Theory]
    [InlineData("abc", false)]
    [InlineData("built-in", true)]
    [InlineData("Built-In", true)]
    [InlineData("builtin", true)]
    [InlineData("ＢＵＩＬＴＩＮ", true)]
    [InlineData("プリセット", false)]
    internal void ContainsBuiltInKeyword_正規化して判定する(string name, bool expected)
        => Assert.Equal(expected, PresetNameValidator.ContainsBuiltInKeyword(name));
}
