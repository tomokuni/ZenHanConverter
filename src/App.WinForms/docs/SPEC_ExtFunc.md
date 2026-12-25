# App.WinForms 外部機能仕様書

本ドキュメントは `src/App.WinForms`（WinForms アプリ）の公開 API 仕様（外部機能仕様）を記載します。
メソッド内部のコードは記載しません。外部利用者に関係する情報のみを扱います。

## 目次 <!-- omit from toc -->

- [1. 共有コア](#1-共有コア)
- [2. 公開型一覧](#2-公開型一覧)
  - [2.1 ViewModels](#21-viewmodels)
    - [2.1.1 `MainWindowViewModel : ObservableObject`](#211-mainwindowviewmodel--observableobject)
    - [2.1.2 `NavigationItem`](#212-navigationitem)
    - [2.1.3 `NavigationIcon`](#213-navigationicon)
  - [2.2 Services（`EsUtil.ZenHanConverter.App.WinForms.Services`）](#22-servicesesutilzenhanconverterappwinformsservices)
    - [2.2.1 `INavigationService`](#221-inavigationservice)
    - [2.2.2 EsUtil共有クリップボード](#222-esutil共有クリップボード)
    - [2.2.3 `SynchronizationContextUiDispatcher : IUiDispatcher`](#223-synchronizationcontextuidispatcher--iuidispatcher)
    - [2.2.4 `DependencyInjectionExtensions`](#224-dependencyinjectionextensions)
  - [2.3 Helpers（`EsUtil.ZenHanConverter.App.WinForms.Helpers`）](#23-helpersesutilzenhanconverterappwinformshelpers)
    - [2.3.1 `FluentIcons`](#231-fluenticons)
  - [2.4 Views（`EsUtil.ZenHanConverter.App.WinForms.Views`）](#24-viewsesutilzenhanconverterappwinformsviews)

## 1. 共有コア

設定モデル・変換設定の EsUtil への写像・Win32 API・アイコンデータ・変換カテゴリ定義は `src/App.Core`（UI 非依存）が提供します。変換エンジンと置換ルールは EsUtil が所有します。
公開 API は `../../App.Core/docs/SPEC_ExtFunc.md` を参照してください。

## 2. 公開型一覧

### 2.1 ViewModels

設定画面の ViewModel は **共有プレゼンテーション層（`src/App.Core.Presentation`）** が提供します。
公開 API は `../../App.Core.Presentation/docs/SPEC_ExtFunc.md` を参照してください。

本アプリ固有の ViewModel は次のとおりです。

- `MainWindowViewModel` — ナビゲーションと画面解決、タイトルバーが参照する設定の公開
- `NavigationItem` / `NavigationIcon` — ナビゲーションペインの項目（アイコンは `System.Drawing` に依存しないよう種別のみを保持）

ホーム画面の `HomeViewModel` は共有プレゼンテーション層（`EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels`）が提供します。

#### 2.1.1 `MainWindowViewModel : ObservableObject`

メインウィンドウのデータ管理（ナビゲーションと画面解決、タイトルバーが参照する設定の公開）。

- `AppSetting AppSetting` — アプリ設定（タイトルバーのクリップボード変換スイッチが参照）
- `SettingsViewModel Settings` — 設定画面の ViewModel（タイトルバーのプリセット選択が参照）
- `IReadOnlyList<NavigationItem> NavItems` — ナビゲーションペインの項目一覧
- `NavigationItem? SelectedNavItem` — 選択中のナビゲーション項目
- `Control? CurrentView` — 現在表示中のビュー（選択項目の変更で解決される）

#### 2.1.2 `NavigationItem`

ナビゲーションペインの項目。

- `string Tag` — ページタグ（"Home" / "Settings"）
- `string Label` — 表示ラベル
- `NavigationIcon Icon` — 項目アイコンの種別（`ConvertRange` / `Settings`）

#### 2.1.3 `NavigationIcon`

ナビゲーション項目のアイコン種別を表す列挙型。パスデータへの対応は View 側（`Helpers.FluentIcons`）が担うため、
この ViewModel 層は `System.Drawing` に依存しません。

### 2.2 Services（`EsUtil.ZenHanConverter.App.WinForms.Services`）

#### 2.2.1 `INavigationService`

`Control` を扱うため、共有コアではなくアプリ層に配置しています。

- `Control ResolveView(string tag)` — タグに対応するビューの解決（同一タグは同一インスタンス）

#### 2.2.2 EsUtil共有クリップボード

WinForms版はUI固有の`ClipboardService`クラスを持ちません。読み書きは `WinClipboard`、
変更監視は `PollingClipboardChangeMonitor` を `IClipboardChangeMonitor` として注入します。

#### 2.2.3 `SynchronizationContextUiDispatcher : IUiDispatcher`

生成時に捕捉した `SynchronizationContext` を用いて UI スレッドへ処理を委譲します。 呼び出し元が UI スレッドの場合はその場で実行します。

#### 2.2.4 `DependencyInjectionExtensions`

- `IServiceCollection AddZenHanConverterServices(this IServiceCollection services)` — 全サービスの登録

### 2.3 Helpers（`EsUtil.ZenHanConverter.App.WinForms.Helpers`）

#### 2.3.1 `FluentIcons`

- `Image ConvertRange` / `Image Settings` — アイコン画像（共有インスタンス。呼び出し側で破棄しないこと）
- `Image Get(NavigationIcon icon)` — 種別に対応するアイコン画像の取得

SVG パスデータの解析と GDI+ の `GraphicsPath` への変換は、共有ライブラリの `SvgPathInterop`（`EsUtil.Ui.WinForms.Interop`）が担います。

### 2.4 Views（`EsUtil.ZenHanConverter.App.WinForms.Views`）

`System.Windows.Forms.Form` / `UserControl` を継承する画面クラスです。UI を組み立てるのみで、ロジックは持ちません。

- `MainForm : Form` — メインウィンドウ（`MainWindowViewModel ViewModel` / `AppSetting AppSetting` を公開）
- `HomeView : UserControl` — ホーム画面（`HomeViewModel ViewModel` を公開）
- `SettingsView : UserControl` — 設定画面（`SettingsViewModel ViewModel` を公開）
- `PresetEditDialog : Form` — プリセット編集ダイアログ（`PresetEditDialogViewModel ViewModel` を公開）

`AppTheme`、`CategorySection`、`ReplaceSection`、`SectionStackPanel`、`SegmentButton`、`ToggleSwitch`、`PresetComboBox`、`MessageDialog` は
本アプリ内部でのみ使用するため公開しません。
