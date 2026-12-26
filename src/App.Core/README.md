# ZenHanConverter.App.Core

クリップボードの全角/半角自動変換アプリのコアロジック・モデル・プラットフォーム API ライブラリです。
**UI フレームワークに依存しない**ため、4 つの UI 実装（Avalonia UI / MewUI / WinUI 3 / WinForms）から共有できます。

## 1. 概要

`ZenHanConverter.App.Core` は、変換設定モデル、EsUtil への設定の写像、Win32 連携を提供する UI 非依存のライブラリです。変換ロジック自体は `EsUtil.Feature.ZenHan.Core` が単一所有します。
4 つの UI（MewUI / WinUI 3 / Avalonia UI / WinForms）が同じ変換結果と設定ファイルを共有します。

## 2. 使い方

```csharp
var config = new ConvertConfig();
config.Initialize();                        // %LOCALAPPDATA%\ZenHanConverter\Settings.json を読む
var converter = new CharConverter(config);
var converted = converter.Convert("ＡＢＣ１２３");
```

- 設定の保存先は `%LOCALAPPDATA%\ZenHanConverter`（`AppPaths` が単一所有）です。
- 変換の定義とモード設定に従う変換エンジンは EsUtil の `EsUtil.Feature.ZenHan.Core` が単一所有します。 `CharConverter` は `ConvertConfig` のモード設定を `ZenHanConversionOptions` へ写して変換を委譲します。

## 3. 構成

- EsUtil の変換モード列挙型（`EsUtil.Feature.ZenHan`。アプリ側へ同名の列挙型を複製しない）
- `Models/` — `ConvertConfig`, `PresetNameValidator` / `PresetNameValidation`, `ZenHanReplacementRule`（EsUtil の型を設定へ保持）, `AppSetting`, `SettingsPersistenceBase`
- `Interfaces/` — `ITextConverter`, `IUiDispatcher`（クリップボードは `EsUtil.Platform.Core.Native.IClipboardService` を使う）
- `Logic/` — `CharConverter`（`ConvertConfig` を EsUtil の変換エンジンへ写して変換を委譲）
- `Helpers/` — `AppVersion`（版の文字列整形）
- `Native/` — 仮想画面と DIP ⇔ 物理ピクセルの換算（`ScreenVisibleArea`。 補正は `EsUtil.Platform.Core` の `EsWindowPlacementMath` へ委譲）
- `Icons/` — Fluent Icons の SVG アセットとパスデータ提供（`FluentIconData`。 SVG の読み込みは `EsUtil.Platform.Core` の `SvgIconSource` へ委譲）。 ネイティブ exe のアイコンは [`ZenHanConverter.ico`](src/Icons/ZenHanConverter.ico) を `Directory.Build.targets` の `ApplicationIcon` が4つの WinExeへ埋め込みます
- `Services/` — 製品アイデンティティとタスクバーのグループ化（`AppIdentity` / `TaskbarIdentity`）

## 4. 依存

- `CommunityToolkit.Mvvm` — ObservableProperty 生成・変更通知
- `EsUtil.Feature.ZenHan.Core`（PackageReference）— 全角/半角変換エンジンと変換ペア
- `EsUtil.Feature.StyledText.Core`（PackageReference）— 本文の改行正規化（`TextInput.Normalize`）
- `EsUtil.Platform.Core`（PackageReference）— 幾何型（`EsPoint` / `EsSize` / `EsRect`）・DPI 換算・ウィンドウ位置補正・SVG の読み込み・クリップボードと仮想画面の Win32 実装

UI フレームワークには依存しません。 Win32 API の呼び出しは `EsUtil.Platform.Core` の `Native.Win` が単一所有します。

## 5. 主なクラス

- `ConvertConfig` — 変換設定（自動永続化・プリセット管理）
- `CharConverter` — `ConvertConfig` の設定を EsUtil の変換エンジンへ写してテキストを変換
- `ScreenVisibleArea` — 仮想画面の取得（`EsUtil.Platform.Core` の `WinVirtualScreen`）と DIP ⇔ 物理ピクセルの換算
- `FluentIconData` — Fluent Icons の SVG パスデータ（MewUI / WinUI3 の双方で利用可能。 読み込みは `EsUtil.Platform.Core` の `SvgIconSource`）
- `AppIdentity` — 製品名・共有アイコン・タスクバーのアプリ ユーザー モデル ID
- `TaskbarIdentity` — 4 UI が同じ AUMID をプロセスへ設定する

## 6. テスト

テストは `src/App.Core/tests` にあります。 リポジトリ ルートで次を実行します（合否基準は [.github/CONTRIBUTING.md](../../.github/CONTRIBUTING.md)）。

```powershell
dotnet test --solution ZenHanConverter.slnx -c Release
```

## 7. ドキュメント

| ドキュメント | 内容 |
| --- | --- |
| [README.md](README.md) | 本ドキュメント（機能・画面・使い方） |
| [SPEC_ExtFunc.md](docs/SPEC_ExtFunc.md) | 外部機能仕様書（公開 API） |
| [SPEC_System.md](docs/SPEC_System.md) | システム仕様書（構成・動作仕様） |
| [.github/CONTRIBUTING.md](../../.github/CONTRIBUTING.md) | 開発者向け（ビルド・テスト・CI） |
| [.github/リリース規約.md](../../.github/リリース規約.md) | リリース手順 |

## 8. ライセンス

[MIT License](../../LICENSE)
