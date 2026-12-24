namespace EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels;

/// <summary>プリセット名の検証結果。</summary>
/// <param name="Kind">検証結果の種類。</param>
/// <param name="Name">正規化済みのプリセット名。</param>
/// <param name="IsExistingUserPreset">既存のユーザープリセットかどうか。</param>
public readonly record struct PresetNameValidation(
    PresetNameValidationKind Kind,
    string Name,
    bool IsExistingUserPreset);
