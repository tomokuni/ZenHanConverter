# App.Core 外部機能仕様書

本ドキュメントは `src/App.Core` プロジェクトの公開 API 仕様（外部機能仕様）を記載します。
メソッド内部のコードは記載しません。外部利用者に関係する情報のみを扱います。

## 目次 <!-- omit from toc -->

- [1. 公開型一覧](#1-公開型一覧)
  - [1.1 EsUtil 共有モード型](#11-esutil-共有モード型)
  - [1.2 データモデル（`EsUtil.ZenHanConverter.App.Core.Models`）](#12-データモデルesutilzenhanconverterappcoremodels)
    - [1.2.1 `ConvertConfig`](#121-convertconfig)
    - [1.2.2 組み込みプリセットの内容](#122-組み込みプリセットの内容)
    - [1.2.3 `ModePropDef`](#123-modepropdef)
    - [1.2.4 `ZenHanReplacementRule`](#124-zenhanreplacementrule)
    - [1.2.5 `AppSetting`](#125-appsetting)
    - [1.2.6 `SettingsPersistenceBase<TSettings>`](#126-settingspersistencebasetsettings)
    - [1.2.7 `PresetNameValidationKind` / `PresetNameValidation` / `PresetNameValidator`](#127-presetnamevalidationkind--presetnamevalidation--presetnamevalidator)
  - [1.3 インターフェース（`EsUtil.ZenHanConverter.App.Core.Interfaces`）](#13-インターフェースesutilzenhanconverterappcoreinterfaces)
    - [1.3.1 `ITextConverter`](#131-itextconverter)
    - [1.3.2 `IUiDispatcher`](#132-iuidispatcher)
  - [1.4 変換ロジック（`EsUtil.ZenHanConverter.App.Core.Logic`）](#14-変換ロジックesutilzenhanconverterappcorelogic)
    - [1.4.1 `CharConverter : ITextConverter, IDisposable`](#141-charconverter--itextconverter-idisposable)
  - [1.5 ウィンドウの復元（`EsUtil.ZenHanConverter.App.Core.Native`）](#15-ウィンドウの復元esutilzenhanconverterappcorenative)
    - [1.5.1 `ScreenVisibleArea`](#151-screenvisiblearea)
  - [1.6 アイコンデータ（`EsUtil.ZenHanConverter.App.Core.Icons`）](#16-アイコンデータesutilzenhanconverterappcoreicons)
    - [1.6.1 `FluentIconData`](#161-fluenticondata)
  - [1.7 製品アイデンティティ（`EsUtil.ZenHanConverter.App.Core.Services`）](#17-製品アイデンティティesutilzenhanconverterappcoreservices)
    - [1.7.1 `AppIdentity`](#171-appidentity)
    - [1.7.2 `TaskbarIdentity`](#172-taskbaridentity)

## 1. 公開型一覧

### 1.1 EsUtil 共有モード型

変換モードの列挙型は製品アセンブリへ複製せず、`EsUtil.Feature.ZenHan` が公開する次の型を使用します。

- `ZenHanConversionMode`
- `ZenHanKanaConversionMode`
- `ZenHanPunctuationMode`
- `ZenHanYenConversionMode`
- `ZenHanSpecialConversionMode`

`ConvertConfig` と `CharConverter` はこの型を直接共有し、モードの写像を持ちません。

### 1.2 データモデル（`EsUtil.ZenHanConverter.App.Core.Models`）

#### 1.2.1 `ConvertConfig`

全角/半角変換の全設定を管理します。`SettingsPersistenceBase<ConvertConfig>` を継承し、JSON への自動保存に対応します。

主要な公開メンバー:

- `bool IsZenHanEnabled` — 全角/半角変換の有効/無効（既定 `false`）。4 つの UI 版とも参照せず、全角/半角変換は常に有効です（設定ファイル上の値として保持し、プリセット適用時に `true` になります）
- 各種 `ConvertMode*` プロパティ — 文字カテゴリごとの変換モード
- `List<ZenHanReplacementRule> ReplacePairs` — EsUtil のユーザー定義の置換ルール一覧
- `string[] GetPresetNames()` — 利用可能なプリセット名一覧
- `string[] GetUserPresetNames()` — 組み込みプリセットを除いたユーザープリセット名一覧
- `void SavePreset(string name)` / `bool LoadPreset(string name)` / `void DeletePreset(string name)`
- `static string PresetDirectory` — ユーザープリセットの保存ディレクトリ（既定 `%LOCALAPPDATA%\ZenHanConverter\Presets`、既定値は設定で切替可能）
- `bool IsBuiltInPreset(string name)`
- `string? FindMatchingPreset()` — 現在の設定に一致するプリセット名を返す
- `void ExportToFile(string filePath)` / `bool ImportFromFile(string filePath)`
- 組み込みプリセット名の定数 `BuiltInPresetAccountingPower` / `BuiltInPresetAlphanumericHanKanaZen`
- `static class Mode` — 全モードプロパティの型安全なアクセサ定義（`ModePropDef`）を公開。UI は文字列名ではなく `ModePropDef` を直接参照する（NativeAOT 対応）

#### 1.2.2 組み込みプリセットの内容

| プリセット名 | 数値・英字 | 記号 | かな | その他 |
| --- | --- | --- | --- | --- |
| 全力会計（Built-in） | 半角 | `()` `-` `/` `,` `.` 空白は半角、それ以外の記号は全角 | 半角カナ→全角カタカナ。全角カタカナ/ひらがなは変換なし | バックスラッシュ/円記号→半角円記号、タブ/改行/連続スペース→半角スペース |
| 英数記号半角、かな全角（Built-in） | 半角 | 全て半角 | 半角カナ→全角カタカナ。全角カタカナ/ひらがなは変換なし | かな約物は全角、改行は変換なし、タブ/連続スペース→半角スペース |

いずれも適用時に `ReplacePairs` を空にし、`IsZenHanEnabled` を `true` にします。

#### 1.2.3 `ModePropDef`

`ConvertConfig` のモードプロパティへ型安全にアクセスする `record`。

| プロパティ | 型 | 説明 |
| --- | --- | --- |
| Get | `Func<ConvertConfig, object>` | 現在値を取得するデリゲート |
| Set | `Action<ConvertConfig, object>` | 値を設定するデリゲート |
| ToZenValue | `object?` | 「全力会計」プリセットで全角にする値（null は全角設定の対象外） |

#### 1.2.4 `ZenHanReplacementRule`

EsUtil が提供するユーザー定義の文字列置換ルール（`readonly record struct`）。

| プロパティ | 型 | 説明 |
| --- | --- | --- |
| Search | string | 置換元（正規表現可） |
| Replace | string | 置換先（正規表現置換では `$1`・`${name}` などのキャプチャ参照可） |
| IsRegex | bool | 正規表現として扱うか |

#### 1.2.5 `AppSetting`

アプリケーションのウィンドウ設定とクリップボード連携設定。`SettingsPersistenceBase<AppSetting>` を継承。

- `double WindowWidth` / `double WindowHeight` — ウィンドウサイズ（DIP）
- `double? WindowX` / `double? WindowY` — ウィンドウ左上の位置（画面座標・DIP、null は未保存）
- `bool IsClipboardConvertEnabled` — クリップボード変換（コピーの検知・変換結果の書き戻し）の有効/無効。false の場合はクリップボードを読み書きしません

#### 1.2.6 `SettingsPersistenceBase<TSettings>`

設定の JSON ファイルへの自動永続化を提供する基底クラス（`AppSetting` / `ConvertConfig` が継承）。

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `Initialize()` | `void` | 設定ファイルを読み込み、自動保存を開始する |
| `IsAutoSave` | `bool` | 自動保存の有効/無効 |
| `AutoSaveFileName` | `string` | 自動保存先のファイルパス |
| `CancelPendingSave()` | `void` | 保留中の自動保存を取り消す |
| `SaveNow()` | `void` | 保留中の自動保存を EsUtil Platform Core の `DebounceTimer.RunNow` へ委譲し、現在の内容を**同期で**保存する |
| `SaveToJsonFile(string filePath)` | `void` | 指定パスへ同期で保存する |
| `LoadFromJsonFile(string filePath)` | `void` | 指定パスから読み込んで適用する |

`SaveNow` はアプリの終了時など、デバウンス（300ms）の完了を待てない場面で使用します。

#### 1.2.7 `PresetNameValidationKind` / `PresetNameValidation` / `PresetNameValidator`

プリセット名の正規化・組込み判定・禁止文字・予約語・既存名を検証するための型と純粋検証入口です。

- `PresetNameValidationKind` — `Valid` / `Empty` / `BuiltIn` / `InvalidFileNameChars` / `ReservedKeyword` / `ExistingUserPreset`
- `PresetNameValidation` — `Kind` / `Name` / `IsExistingUserPreset`
- `static PresetNameValidation Validate(string? name, IEnumerable<string>? userPresetNames = null)` — 名前を正規化して検証します。
- `static bool ContainsInvalidFileNameChars(string name)` — ファイル名に使用できない文字を含むか判定します。
- `static bool ContainsBuiltInKeyword(string name)` — `built-in` / `builtin` を正規化して判定します。

組込みプリセット名の判定には `ConvertConfig` を参照します。ユーザープリセット名の既定値一覧は `ConvertConfig.GetUserPresetNames()` を使用します。
終了直前はプロセスが停止するため、非同期保存では書き込みが完了しません。

### 1.3 インターフェース（`EsUtil.ZenHanConverter.App.Core.Interfaces`）

#### 1.3.1 `ITextConverter`

- `string Convert(string text)` — テキスト変換

#### 1.3.2 `IUiDispatcher`

UI スレッドへ処理を委譲する抽象です。 共有の提示層（`App.Core.Presentation`）が UI フレームワークの型を参照しないための境界であり、実装は各 UI が持ちます。

- `void Post(Action action)` — UI スレッドでアクションを実行する（呼び出し元が UI スレッドならその場で実行）

### 1.4 変換ロジック（`EsUtil.ZenHanConverter.App.Core.Logic`）

#### 1.4.1 `CharConverter : ITextConverter, IDisposable`

- `ConvertConfig Config { get; }`
- `string Convert(string text)` — 設定に基づく全角/半角変換とユーザー定義置換（EsUtil の `ZenHanConversionEngine` へ委譲）
- `ConvertPairs GetConvertPairs()` — 現在の設定に基づく変換ペア生成（キャッシュ）

変換の実行可否（`ConvertConfig.IsZenHanEnabled`）は**参照しません**。変換をスキップするか否かは呼び出し側（画面側）のポリシーです。現在の 4 つの UI 版（Avalonia UI・MewUI・WinUI 3・WinForms）は全角/半角変換を常に有効として扱います。

### 1.5 ウィンドウの復元（`EsUtil.ZenHanConverter.App.Core.Native`）

UI フレームワークに依存しないため Core に配置しています。Win32 の P/Invoke は `EsUtil.Platform.Core` が単一所有します。

#### 1.5.1 `ScreenVisibleArea`

仮想画面（全モニタの外接矩形）に基づくウィンドウ位置の補正を提供します。
`EsUtil.Platform.Core` の `WinVirtualScreen`（物理ピクセルの取得）と `EsWindowPlacementMath`（補正ロジック）を
組み合わせ、各 UI のウィンドウ復元処理から重複を排除します。 DPI スケールの正規化は
`EsUtil.Platform.Core.Coord.DpiScaler.NormalizeScaling` が単一所有します。

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `GetVisibleArea(double scale)` | `EsRect` | 仮想画面の外接矩形を DIP で取得。`scale` が 0 以下なら 100% とみなす |
| `Clamp(EsPoint saved, EsSize windowSize, double scale)` | `EsPoint` | 保存されたウィンドウ位置を表示領域内へ補正して返す |
| `ToPhysical(double dip, double scale)` | `int` | DIP を物理ピクセルへ換算（四捨五入）。丸め規則は `EsUtil.Platform.Core` の `EsWindowPlacementMath` に従う |
| `ToDip(int physical, double scale)` | `double` | 物理ピクセルを DIP へ換算 |

### 1.6 アイコンデータ（`EsUtil.ZenHanConverter.App.Core.Icons`）

UI フレームワークに依存しないため Core に配置しています。SVG ファイルをアイコン形状の唯一の定義元とし、`Icons` フォルダの SVG を埋め込みリソースとして登録します。
SVG の読み込み（埋め込みリソースの検索・XML の解釈・パスデータの抽出・キャッシュ）は `EsUtil.Platform.Core` の `SvgIconSource` が単一所有します。

#### 1.6.1 `FluentIconData`

Fluent Icons の SVG から抽出したパスデータ（`<path>` の `d` 属性の値）を提供します。形状の生成は各 UI フレームワーク側で行います（Avalonia UI は `Geometry.Parse`、MewUI は `PathGeometry.Parse`、WinUI 3 は `SvgPathParser` / `SvgPathRasterizer` で画素へ展開して `ImageIcon` に渡す、WinForms は `SvgPathInterop` で `GraphicsPath` へ変換する）。

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `ConvertRange` | `string` | ホーム項目用「Convert Range」アイコンの SVG パスデータ（24px グリッド） |
| `Settings` | `string` | 設定項目用「Settings」アイコンの SVG パスデータ（24px グリッド） |
| `TextFont` | `string` | ウィンドウとタスクバー用「Text Font」アイコンの SVG パスデータ（24px グリッド） |
| `Source` | `SvgIconSource` | 埋め込み SVG を読み込む共有のアイコン読み込み元 |

読み込みは初回アクセスの一度だけ行い、以降は抽出済みの文字列を返却します。

### 1.7 製品アイデンティティ（`EsUtil.ZenHanConverter.App.Core.Services`）

4 つの UI 版が共有する製品名、アイコン、タスクバーのグループ化情報を提供します。

#### 1.7.1 `AppIdentity`

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `ProductName` | `string` | 製品名（既定: `ZenHanConverter`） |
| `AppUserModelId` | `string` | タスクバーのグループ化に使う逆ドメイン形式の AUMID |
| `IconFileName` | `string` | ウィンドウとタスクバーの実行時アイコン（`ic_fluent_text_font_24_filled.svg`）。 ネイティブ exe のアイコンは同じ画像の `ZenHanConverter.ico` を埋め込む |
| `NativeIconFileName` | `string` | ネイティブ exe とタスクバーのピン止めに埋め込む ICO（`ZenHanConverter.ico`） |
| `LocalAppDataFolder` | `string` | 設定・ログを置くフォルダー |
| `TempFolder` | `string` | 実行時に組み立てるアイコンファイルを置くフォルダー |

#### 1.7.2 `TaskbarIdentity`

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `Apply()` | `void` | プロセスへ `AppIdentity.AppUserModelId` を設定する |
| `Apply(string)` | `bool` | 指定した AUMID を設定し、成功可否を返す（失敗時も例外にしない） |
