namespace EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels;

/// <summary>プリセット名検証の結果の種類。</summary>
public enum PresetNameValidationKind
{
    /// <summary>保存または削除に使用できる有効な名前。</summary>
    Valid,

    /// <summary>空文字または空白のみの名前。</summary>
    Empty,

    /// <summary>組込みプリセットと同じ名前。</summary>
    BuiltIn,

    /// <summary>ファイル名に使用できない文字を含む名前。</summary>
    InvalidFileNameChars,

    /// <summary>予約キーワード built-in または builtin を含む名前。</summary>
    ReservedKeyword,

    /// <summary>既存のユーザープリセットと同じ名前。</summary>
    ExistingUserPreset,
}
