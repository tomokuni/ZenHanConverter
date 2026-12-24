using EsUtil.ZenHanConverter.App.Core.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels;

/// <summary>プリセット編集のViewModelが使用するプリセット名検証を単一所有する。</summary>
public static class PresetNameValidator
{
    /// <summary>プリセット名を検証します。</summary>
    /// <param name="name">検証するプリセット名。</param>
    /// <param name="userPresetNames">既存のユーザープリセット名。</param>
    /// <returns>検証結果と正規化済みの名前。</returns>
    public static PresetNameValidation Validate(string? name, IEnumerable<string>? userPresetNames = null)
    {
        var normalizedName = name?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(normalizedName))
        {
            return new(PresetNameValidationKind.Empty, normalizedName, false);
        }

        if (ConvertConfig.IsBuiltInPreset(normalizedName))
        {
            return new(PresetNameValidationKind.BuiltIn, normalizedName, false);
        }

        if (ContainsInvalidFileNameChars(normalizedName))
        {
            return new(PresetNameValidationKind.InvalidFileNameChars, normalizedName, false);
        }

        if (ContainsBuiltInKeyword(normalizedName))
        {
            return new(PresetNameValidationKind.ReservedKeyword, normalizedName, false);
        }

        string[] existingNames = userPresetNames is null
            ? [.. ConvertConfig.GetPresetNames().Where(n => !ConvertConfig.IsBuiltInPreset(n))]
            : [.. userPresetNames.Where(n => !ConvertConfig.IsBuiltInPreset(n))];
        var isExisting = existingNames.Contains(normalizedName, StringComparer.Ordinal);

        return new(
            isExisting ? PresetNameValidationKind.ExistingUserPreset : PresetNameValidationKind.Valid,
            normalizedName,
            isExisting);
    }

    /// <summary>ファイル名に使用できない文字が含まれているかを判定します。</summary>
    /// <param name="name">判定するプリセット名。</param>
    /// <returns>使用できない文字が含まれる場合は true。</returns>
    public static bool ContainsInvalidFileNameChars(string name)
        => name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0;

    /// <summary>予約キーワード built-in または builtin を正規化して判定します。</summary>
    /// <param name="name">判定するプリセット名。</param>
    /// <returns>予約キーワードが含まれる場合は true。</returns>
    public static bool ContainsBuiltInKeyword(string name)
    {
        var normalized = name.Normalize(System.Text.NormalizationForm.FormKC).ToUpperInvariant();
        return normalized.Contains("BUILT-IN", StringComparison.Ordinal)
            || normalized.Contains("BUILTIN", StringComparison.Ordinal);
    }
}
