# App.Core システム仕様書

本ドキュメントは `src/App.Core` プロジェクトのシステム仕様（概要・アーキテクチャ・構成・変換フロー）を記載します。
メソッド内部のコードは記載しません。

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. アーキテクチャ](#3-アーキテクチャ)
- [4. クラス図](#4-クラス図)
- [5. 変換フロー](#5-変換フロー)
- [6. 設定の自動保存](#6-設定の自動保存)
- [7. テスト](#7-テスト)
- [8. 依存関係](#8-依存関係)
- [9. 例外処理ポリシー](#9-例外処理ポリシー)
- [10. タスクバーとウィンドウアイコン](#10-タスクバーとウィンドウアイコン)

## 1. システム概要

`src/App.Core` はクリップボードの全角/半角自動変換のコアロジック・データモデル・ウィンドウ復元の補正を提供するライブラリです。
UI フレームワークに依存しないため、4 つの UI 版（Avalonia UI / MewUI / WinUI 3 / WinForms）で共有できます。

## 2. 技術スタック

- .NET 11
- CommunityToolkit.Mvvm
- EsUtil.Feature.ZenHan.Core（プロジェクト参照。全角/半角変換エンジンと変換ペア）
- EsUtil.Feature.StyledText.Core（プロジェクト参照。本文の改行正規化）
- EsUtil.Platform.Core（プロジェクト参照。幾何型・DPI 換算・ウィンドウ位置補正・SVG の読み込み・Win32 のクリップボード／仮想画面）
- Win32 API（P/Invoke は EsUtil.Platform.Core が単一所有。UI フレームワーク非依存）
- Fluent Icons の SVG アセット（埋め込みリソース。パスデータは UI フレームワーク非依存の文字列として提供）

## 3. アーキテクチャ

```text
src/App.Core
├── Enums/        変換モード列挙型（値オブジェクト）
├── Models/       データモデル（ConvertConfig ほか）
├── Interfaces/   抽象化（DIP 用）
├── Logic/        変換ロジック（CharConverter。変換は EsUtil の変換エンジンへ委譲）
├── Helpers/      版の整形
├── Native/       仮想画面と DIP ⇔ 物理ピクセルの換算（補正は EsUtil.Platform.Core に委譲）
├── Icons/        Fluent Icons の SVG アセットとパスデータ提供（読み込みは EsUtil.Platform.Core に委譲）
└── Services/     製品アイデンティティとタスクバーのグループ化
```

依存方向は単一方向（Helpers → なし、Logic → Enums/Models/Interfaces/EsUtil.Feature.ZenHan.Core、Native → EsUtil.Platform.Core、Icons → EsUtil.Platform.Core、UI の改行正規化 → EsUtil.Feature.StyledText.Core）です。
各 UI（`src/App.AvaloniaUI` / `src/App.MewUI` / `src/App.WinUI3` / `src/App.WinForms`）は `Interfaces` と `Logic`・`Models`・`Helpers`・`Native`・`Icons` を参照します（`INavigationService` は UI 要素を返すため App 層に配置）。

## 4. クラス図

```mermaid
classDiagram
    class ITextConverter {
        <<interface>>
        +Convert(string) string
    }
    class CharConverter {
        +Config ConvertConfig
        +Convert(string) string
        +GetConvertPairs() ConvertPairs
    }
    class ConvertConfig {
        +IsZenHanEnabled bool
        +ReplacePairs List~ZenHanReplacementRule~
        +GetPresetNames() string[]
        +GetUserPresetNames() string[]
        +SavePreset(string) void
        +LoadPreset(string) bool
        +FindMatchingPreset() string?
        +Mode (static class) — 型安全なモードアクセサ定義
    }
    class AppSetting {
        +WindowWidth double
        +WindowHeight double
        +WindowX double?
        +WindowY double?
        +IsClipboardConvertEnabled bool
    }
    class ModePropDef {
        +Get Func~ConvertConfig,object~
        +Set Action~ConvertConfig,object~
        +ToZenValue object?
    }
    class ZenHanReplacementRule {
        <<readonly record struct>>
        +Search string
        +Replace string
        +IsRegex bool
    }
    class PresetNameValidationKind
    class PresetNameValidation {
        +Kind PresetNameValidationKind
        +Name string
        +IsExistingUserPreset bool
    }
    class PresetNameValidator {
        +Validate(string, IEnumerable~string~?) PresetNameValidation
        +ContainsInvalidFileNameChars(string) bool
        +ContainsBuiltInKeyword(string) bool
    }
    class SettingsPersistenceBase~T~ {
        +Initialize() void
        +SaveToJsonFile(string) void
        +LoadFromJsonFile(string) void
    }
    class ScreenVisibleArea {
        <<static>>
        +GetVisibleArea(double) EsRect
        +Clamp(EsPoint, EsSize, double) EsPoint
        +ToPhysical(double, double) int
        +ToDip(int, double) double
    }
    class FluentIconData {
        <<static>>
        +ConvertRange string
        +Settings string
    }
    class AppIdentity {
        <<static>>
        +ProductName string
        +AppUserModelId string
        +IconFileName string
        +NativeIconFileName string
        +LocalAppDataFolder string
        +TempFolder string
    }
    class TaskbarIdentity {
        <<static>>
        +Apply() void
    }
    class ZenHanConversionEngine {
        +Convert(string) string
        +GetConvertPairs() ConvertPairs
    }
    CharConverter ..|> ITextConverter
    ConvertConfig --|> SettingsPersistenceBase~T~
    CharConverter --> ConvertConfig
    CharConverter --> ZenHanConversionEngine : 変換を委譲
    CharConverter ..> ZenHanReplacementRule
    ConvertConfig ..> ZenHanReplacementRule
```

## 5. 変換フロー

```mermaid
flowchart TD
    A[入力テキスト] --> B[ZenHanConverter.ToNormalize]
    B --> C[変換ペア適用]
    C --> D[連続スペース整形]
    D --> E[ユーザー定義置換]
    E --> F[結果返却]
```

`CharConverter.Convert` の処理順序:

1. `ConvertConfig` の EsUtil 共有モード設定を `ZenHanConversionEngine.Convert` へ委譲する（正規化・変換ペアによる置換・連続スペースの整形・ユーザー定義の置換ルールをこの順に適用する）
2. null / 空文字と変換モードの正規化は EsUtil エンジンが行う（`ConvertConfig.IsZenHanEnabled` は参照しない）

ユーザー定義置換のルールは EsUtil の `readonly record struct ZenHanReplacementRule` として保持します。 正規表現の規則は変換エンジンの生成時にルールごとの `Regex` を一度だけ組み立てます。 置換文字列では .NET の正規表現置換形式（`$1`・`${name}` など）のキャプチャ参照を使えます。 パターンの検証・既定タイムアウト・タイムアウト検証は `EsUtil.Feature.ZenHan.Core` の `ZenHanReplacementRule` が所有します。 不正なパターンは変換エンジンが組み立て時に判定して「置換しない」で固定します（毎回例外を投げ直しません）。 連続スペースの整形は `Regex` ではなく一回の文字走査で行います。

変換を実行するか否かは呼び出し側（画面側）のポリシーです。`ConvertConfig.IsZenHanEnabled` は 4 つの UI 版（Avalonia UI・MewUI・WinUI 3・WinForms）とも参照せず、変換エンジンも参照しません。

## 6. 設定の自動保存

`SettingsPersistenceBase<T>` がプロパティ変更を監視し、EsUtil Platform Core の `DebounceTimer` により 300ms のデバウンス後に JSON ファイルへ保存します。終了時の `SaveNow` は `RunNow` へ委譲し、保留中の保存だけを直ちに完了させます。
保存先は `%LOCALAPPDATA%\ZenHanConverter\` 配下（`Settings.json` / `AppSetting.json`）。

## 7. テスト

`src/App.Core/tests` 配下にソースファイル每の単体テストを置きます（xUnit v3 の 4 系 / Microsoft Testing Platform）。
ファイルを書き込むテストでは、実ユーザーの設定ファイルを汚さないよう `AutoSaveFileName` を一時ディレクトリへ差し替えます。

| テスト | 対象 |
| --- | --- |
| `src/App.Core/tests/Logic/CharConverter.Tests.cs` | 変換モード別の変換（EsUtil の変換エンジンへの委譲）、置換ルール、ペアのキャッシュと破棄 |
| `src/App.Core/tests/Models/ConvertConfig.Tests.cs` | 既定値、`Mode` アクセサ、プリセット、エクスポート/インポート |
| `src/App.Core/tests/Models/AppSetting.Tests.cs` | 既定値と JSON からの復元 |
| `src/App.Core/tests/Models/SettingsPersistenceBase.Tests.cs` | JSON 入出力とリソース解放 |
| `src/App.Core/tests/Helpers/AppVersion.Tests.cs` | アプリの版と EsUtil の版の整形 |
| `src/App.Core/tests/Native/ScreenVisibleArea.Tests.cs` | DIP ⇔ 物理ピクセルの換算と丸め規則 |
| `src/App.Core/tests/Icons/FluentIconData.Tests.cs` | SVG パスデータの抽出とキャッシュ |

変換の規則（モード別の変換・置換ルール・正規表現の扱い）は、EsUtil 側の `ZenHanConversionEngineTests` が検証します。
クリップボードと仮想画面の Win32 実装（`EsUtil.Platform.Core`）は、EsUtil 側のテストが検証します。

## 8. 依存関係

本プロジェクトが直接参照するプロジェクトとパッケージです（版は `Directory.Packages.props` が単一所有します）。

| 種別 | 参照先 | 用途 |
| --- | --- | --- |
| パッケージ | `EsUtil.Feature.ZenHan.Core` | モード変換エンジン・変換ペア・記号表 |
| パッケージ | `EsUtil.Feature.StyledText.Core` | 本文の改行正規化 |
| パッケージ | `EsUtil.Platform.Core` | 幾何型・DPI 換算・ウィンドウ位置補正・SVG の読み込み・Win32 のクリップボード／仮想画面 |
| パッケージ | `CommunityToolkit.Mvvm` | 変更通知とコマンド |
| パッケージ | `Microsoft.Extensions.Logging` / `Serilog` / `Serilog.Extensions.Logging` / `Serilog.Sinks.File` | ログの出力とファイル書き込み |

- 依存の版は `Directory.Packages.props` が単一所有し、復元は `packages.lock.json` で固定します（`.github/CONTRIBUTING.md`）。

## 9. 例外処理ポリシー

- 設定ファイルの読み書き失敗（IOException / UnauthorizedAccessException / JsonException）は握り潰し、アプリ動作を継続。
- ユーザー定義の正規表現が不正な場合は該当ルールをスキップして処理継続。

## 10. タスクバーとウィンドウアイコン

- `AppIdentity` が製品名、共有アイコン、タスクバーのアプリ ユーザー モデル ID（AUMID）を一か所で保持します。
- `TaskbarIdentity` が EsUtil Platform Core の `WinAppUserModelId` へ AUMID を設定します。
- 4 つの UI 版は起動時に同じ AUMID を設定するため、Windows のタスクバーで別の実行ファイルとして分離せず、1 つのアプリとして重ねて表示します。
- ウィンドウの左上とタスクバー、Alt+Tab は共有する `TextFont` SVG（`ic_fluent_text_font_24_filled.svg`）を使います。
- ネイティブ exe とタスクバーのピン止めが参照するアイコンは、共通の `ZenHanConverter.ico` を `Directory.Build.targets` が4つの WinExeへ埋め込みます。
