# App.WinForms システム仕様書

本ドキュメントは `src/App.WinForms`（WinForms アプリ）の内部設計を記載します。
メソッド内部のコードは記載しません。

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. 共有コア](#3-共有コア)
- [4. ビルドと配置](#4-ビルドと配置)
  - [4.1 通常ビルド](#41-通常ビルド)
  - [4.2 配布用ビルド（単一 exe）](#42-配布用ビルド単一-exe)
  - [4.3 Native AOT / トリミングの可否](#43-native-aot--トリミングの可否)
- [5. アーキテクチャ](#5-アーキテクチャ)
- [6. コンポーネント構成](#6-コンポーネント構成)
- [7. シーケンス（クリップボード変換）](#7-シーケンスクリップボード変換)
- [8. ナビゲーション](#8-ナビゲーション)
- [9. カスタムタイトルバー](#9-カスタムタイトルバー)
  - [9.1 移動とリサイズの実装（枠を持たないウィンドウ固有の事情）](#91-移動とリサイズの実装枠を持たないウィンドウ固有の事情)
- [10. ホーム画面（上下 2 分割）](#10-ホーム画面上下-2-分割)
- [11. 設定画面](#11-設定画面)
  - [11.1 セグメント選択](#111-セグメント選択)
  - [11.2 カテゴリセクション](#112-カテゴリセクション)
  - [11.3 文字列の置換](#113-文字列の置換)
  - [11.4 設定の管理](#114-設定の管理)
- [12. アイコンアセット](#12-アイコンアセット)
- [13. 設定の保存と復元](#13-設定の保存と復元)
- [14. ウィンドウ位置・サイズの復元と保存](#14-ウィンドウ位置サイズの復元と保存)
- [15. クリップボード変換](#15-クリップボード変換)
- [16. テストプロジェクト](#16-テストプロジェクト)
- [17. 依存関係](#17-依存関係)
- [18. 例外処理ポリシー](#18-例外処理ポリシー)
- [19. 他 UI（MewUI 版・WinUI 3 版・Avalonia UI 版）との差異](#19-他-uimewui-版winui-3-版avalonia-ui-版との差異)

## 1. システム概要

クリップボードのテキストを監視し、全角/半角の自動変換を行う Windows 向けデスクトップアプリケーションです。
UI フレームワークに **Windows Forms**（.NET 11）を使用します。

**全角/半角変換は常に有効です**（オン/オフの切り替えはありません）。切り替えできるのはクリップボード連携（コピーの検知と変換結果の書き戻し）のみで、`AppSetting.IsClipboardConvertEnabled` が保持します。

## 2. 技術スタック

- .NET 11
- Windows Forms（`UseWindowsForms` / `net11.0-windows`）
- CommunityToolkit.Mvvm（変換設定・ViewModel）
- Microsoft.Extensions.Hosting（DI）
- EsUtil.Feature.ZenHan.Core（変換エンジンと変換ペア。`src/App.Core` 経由）

## 3. 共有コア

`src/App.Core` は UI フレームワークに依存しない共有ライブラリです。設定モデル・変換設定の EsUtil への写像・Win32 API・アイコンデータ・変換カテゴリ定義を提供し、
仕様は `../../App.Core/docs/SPEC_ExtFunc.md` と `../../App.Core/docs/SPEC_System.md` を参照してください。

設定画面の ViewModel（`SettingsViewModel` など）は `src/App.Core.Presentation` が提供します。
仕様は `../../App.Core.Presentation/docs/SPEC_ExtFunc.md` と `../../App.Core.Presentation/docs/SPEC_System.md` を参照してください。

## 4. ビルドと配置

### 4.1 通常ビルド

```powershell
dotnet build src/App.WinForms/src/App.WinForms.csproj
dotnet run --project src/App.WinForms/src/App.WinForms.csproj
```

### 4.2 配布用ビルド（単一 exe）

`buildScript/` の `publish_WinForms.bat`（ビルド）と `publish_WinForms.bat`（ビルドして起動）で、自己完結の単一 exe を
`publish\winforms-<RID>-single\ZenHanConverter.App.WinForms.exe` に出力します（既定 RID は `win-x64`）。
スクリプトはリポジトリルートを基準に動作します。

単一 exe 化に必要なプロパティは次のとおりです。

1. `PublishSingleFile=true`
2. `SelfContained=true`（配布先に .NET ランタイムを要求しない）
3. `DebugType=None`（`.pdb` を配布対象から外す）

初回起動時に依存ファイルを `%TEMP%\.net\ZenHanConverter.App.WinForms\` へ展開するため、初回のみ起動に時間がかかります。  
また、展開先が破損・残留していると起動に失敗する場合があります。その場合は展開先フォルダを削除してから再起動します。

発行はリポジトリ外の一時領域（`%TEMP%\czhc-single-winforms-<RID>`）で行い、単一 exe のみを出力先へ配置します。  
リポジトリ内へ直接発行するとフレームワーク配置のファイルが出力先へ混在します。さらに、プロジェクトディレクトリ配下に
`publish` が存在するとその内容がアプリのコンテンツとして取り込まれ、単一 exe が肥大化します。

### 4.3 Native AOT / トリミングの可否

WinForms は Native AOT に対応せず、トリミングもサポートされません（`PublishTrimmed=true` は `NETSDK1175` で失敗します）。
そのため本アプリは AOT もトリミングも使用せず、単一ファイル化のみを行います（MewUI 版・Avalonia UI 版は AOT を使用しています）。
WinUI 3 版と同じ方式です。単一 exe のサイズは .NET ランタイムと WinForms アセンブリの同梱分が支配的です。

## 5. アーキテクチャ

```text
src/App.WinForms
├── Program.cs                   エントリポイント（DI 構築とメッセージループ開始）
├── Services/                    アプリ固有サービス
│   ├── SynchronizationContextUiDispatcher.cs  UI スレッドへの委譲（IUiDispatcher 実装）
│   ├── DependencyInjectionExtensions.cs
│   ├── INavigationService.cs / NavigationService.cs
├── ViewModels/                  画面のデータと操作（UI 非依存）
│   ├── MainWindowViewModel.cs
│   └── NavigationItem.cs / NavigationIcon.cs
├── Views/                       フォームとコントロール（コードで構築）
│   ├── MainForm.cs              メインウィンドウ（カスタムタイトルバー + ナビゲーション + コンテンツ）
│   ├── HomeView.cs / SettingsView.cs
│   ├── CategorySection.cs / ReplaceSection.cs / SectionStackPanel.cs
│   ├── SegmentButton.cs / ToggleSwitch.cs / PresetComboBox.cs
│   ├── PresetEditDialog.cs / MessageDialog.cs
│   └── AppTheme.cs              配色・寸法・フォントの一元管理
└── Helpers/
    └── FluentIcons.cs           SVG パスデータからアイコン画像を生成（初回のみ・上限 2 件。解析と GDI+ への変換は EsUtil）
```

依存方向は `Program → Views → ViewModels → Services/Core` の一方向です。

```mermaid
classDiagram
    direction TB
    class Program
    class MainForm {
        +MainWindowViewModel ViewModel
        +AppSetting AppSetting
    }
    class MainWindowViewModel {
        +AppSetting AppSetting
        +SettingsViewModel Settings
        +IReadOnlyList~NavigationItem~ NavItems
        +NavigationItem? SelectedNavItem
        +Control? CurrentView
    }
    class HomeViewModel {
        +string BeforeText
        +string ConvertedText
    }
    class SettingsViewModel {
        +ConvertConfig ConvertConfig
        +ObservableCollection~string~ PresetNames
        +ObservableCollection~ReplacePairItem~ ReplaceItems
        +string? SelectedPresetName
    }
    class NavigationService
    class ITextConverter
    class CharConverter

    Program --> MainForm
    MainForm --> MainWindowViewModel
    MainForm --> PresetComboBox
    MainWindowViewModel --> NavigationService
    MainWindowViewModel --> SettingsViewModel
    NavigationService --> HomeView
    NavigationService --> SettingsView
    HomeView --> HomeViewModel
    SettingsView --> SettingsViewModel
    HomeViewModel --> ITextConverter
    HomeViewModel --> IClipboardService
    HomeViewModel --> AppSetting
    SettingsViewModel --> ZenHanConvertItem
    SettingsViewModel --> ReplacePairItem
    CharConverter ..|> ITextConverter
```

## 6. コンポーネント構成

| コンポーネント | 責務 |
| --- | --- |
| `Program` | DI コンテナ（Microsoft.Extensions.Hosting）の構築、設定の読み込み、集約エラーハンドラー、メッセージループ開始 |
| `MainForm` | カスタムタイトルバー（アプリ名・クリップボード変換スイッチ・プリセット選択・ウィンドウ操作）、ナビゲーション、コンテンツ表示、ウィンドウ位置・サイズの保存と復元 |
| `MainWindowViewModel` | ナビゲーション項目の保持と画面解決の委譲、タイトルバーが参照する設定の公開 |
| `HomeViewModel`（共有） | クリップボード変更の監視と自動変換、変換結果の書き戻し。実装は `App.Core.Presentation` |
| `SettingsViewModel`（共有） | 8 カテゴリの変換設定、置換ルール、プリセット、JSON エクスポート/インポート |
| `IClipboardService` / `IClipboardChangeMonitor`（EsUtil Platform Core） | クリップボードの読み書きと変更監視。実装は `WinClipboard` と `PollingClipboardChangeMonitor` |
| `SynchronizationContextUiDispatcher` | 捕捉した `SynchronizationContext` による `IUiDispatcher` の実装 |
| `NavigationService` | タグからビューを解決し、インスタンスをキャッシュして再利用 |
| `SectionStackPanel` | セクションを縦一列に配置し、内容に応じた縦スクロールを提供 |
| `CategorySection` | カテゴリ見出し・説明・変換項目一覧（名称 + セグメント選択） |
| `ReplaceSection` | 置換ルールの行（検索文字列・置換文字列・正規表現・削除）とバリデーション表示 |
| `SegmentButton` | 排他選択をボタン列で表示するセグメント用ラジオボタン |
| `ToggleSwitch` | クリップボード変換の有効/無効を切り替えるトグルスイッチ（自前描画） |
| `PresetComboBox` | プリセット選択のドロップダウン（タイトルバーと設定画面で共有） |
| `FluentIcons` | Core の SVG パスデータからナビゲーションアイコン画像を生成（解析と変換は EsUtil） |

## 7. シーケンス（クリップボード変換）

```mermaid
sequenceDiagram
    participant Timer as PollingClipboardChangeMonitor
    participant VM as HomeViewModel
    participant CB as クリップボード
    participant UI as HomeView

    Timer->>VM: ContentChanged（UI スレッド）
    VM->>VM: SemaphoreSlim.WaitAsync(0) で排他取得
    alt クリップボード変換が無効 または 書き戻し中
        VM-->>Timer: 何もしない
    else 有効
        VM->>CB: GetTextAsync
        CB-->>VM: テキスト
        VM->>VM: BeforeText 更新 → ITextConverter.Convert
        alt 変換結果が元テキストと同一
            VM->>UI: ConvertedText = 「変換不要 (変更なし)」
        else 変化あり
            VM->>CB: SetText(ConvertedText)
            VM->>CB: Flush
            VM->>UI: ConvertedText 更新（バインド経由）
        end
    end
    VM->>VM: SemaphoreSlim.Release
```

## 8. ナビゲーション

- ナビゲーションペインは `ListBox`（オーナードロー）で、項目ごとにアイコンとラベルを描画します。
- 幅は展開時 104／折りたたみ時 44（論理ピクセル）で、タイトルバー左端の「☰」ボタンで切り替えます。
- 折りたたみ時はラベルを描画せず、アイコンのみを項目の中央へ描画します。
- `NavigationService` がタグ（"Home" / "Settings"）からビュー型を解決し、DI コンテナ経由で生成したインスタンスをキャッシュします。
- ビューの表示は `MainWindowViewModel.CurrentView` の変更を `MainForm` が購読して行います（キャッシュしたビューは破棄しません）。

## 9. カスタムタイトルバー

`FormBorderStyle=None` として装飾をアプリが描画します。

- 操作系コントロールは左から「ナビゲーション開閉（☰）→ アプリ名 → クリップボード変換スイッチ + ラベル → プリセット選択」、右端に「最小化 / 最大化・復元 / 閉じる」を配置します。
- ナビゲーション開閉ボタンとアプリ名の間に16 DIPの共有 `TextFont` アイコンを配置し、ウィンドウアイコンも同じSVGから生成します。
  ネイティブ exe とタスクバーのピン止めが参照するアイコンは、埋め込んだ `ZenHanConverter.ico` を使います。
- プリセット選択の幅は固定値ではなく、項目（プリセット名）の文字幅から求めます（最小 120／最大 300 論理ピクセル、文字幅には矢印・余白分の 32 を加算）。
  プリセットの増減で必要な幅が変わるため、一覧の変更時に配置をやり直します。
- スイッチとラベルは詰めて並べます。スイッチは自前描画のため、トラックの外側（四隅）を背景で塗りつぶして残像を防ぎます。
- 枠が無いウィンドウは既定でタスクバーを覆うため、最大化時に `MaximizedBounds` を作業領域へ設定します。

### 9.1 移動とリサイズの実装（枠を持たないウィンドウ固有の事情）

枠を持たないウィンドウでは Windows が移動・リサイズの操作を提供しません。また **`WM_NCHITTEST` はその領域を所有する子コントロールに送られる**ため、
子コントロールが覆う範囲に対してフォーム側でヒットテスト結果を返すことはできません。そこで次のように役割を分けています。

| 操作 | 担当 | 実装 |
| --- | --- | --- |
| 移動 | タイトルバーの余白 | マウス押下で `WM_NCLBUTTONDOWN` を `HTCAPTION` 付きで送り、OS のドラッグ操作を開始する（`WinWindowDrag.BeginDrag`。`EsUtil.Platform.Core`） |
| 最大化/復元 | タイトルバーの余白 | ダブルクリックで `WindowState` を切り替える |
| リサイズ | フォームが所有する外周 | `Padding` で枠の太さ分を確保し、`WM_NCHITTEST` に `HTLEFT` 等を返す |

- 移動を自前でマウス追跡せず OS のドラッグ操作へ委ねるため、スナップ・最大化・マルチモニタの挙動が OS と一致します。
- ドラッグの開始点はタイトルバーの余白・アプリ名ラベル・スイッチのラベルとします（操作系コントロールは自身の入力を受け取るため対象外）。
- タイトルバー内の配置を変えたあとは、以前の位置に残った子コントロールの描画を消すためタイトルバーを無効化（再描画）します。
- リサイズのヒットテストには `Padding` の実値をそのまま使います。`AutoScaleMode.Font` により枠の太さも同じ倍率で拡大されるため、DPI が一致します。
- 枠を持たないウィンドウは外周が描画されないため、`OnPaint` で上辺をタイトルバー・左辺をナビゲーションペインの背景に合わせて塗り、
  最外周に 1px の境界線を引いてウィンドウの範囲を示します。

## 10. ホーム画面（上下 2 分割）

- 上下のペインは `TableLayoutPanel` の割合（`SizeType.Percent`）で保持し、間に分割バー（`SizeType.Absolute`）を置きます。
- 比率を割合で保持するため、**ウィンドウの高さが変化しても上下の比率が維持されます**。
- 分割バーのドラッグ量は Presentation の `SplitLayout.RatioFromDrag` で比率へ換算し、上下限（0.1〜0.9）で補正します。
- 分割バーは 1px の区切り線のみを描き、残りの領域をドラッグの当たり判定に使用します（カーソルは上下方向のリサイズ）。

## 11. 設定画面

### 11.1 セグメント選択

- 各変換項目は「名称 + 選択肢」の 1 行で表示します。
- 選択肢は `SegmentButton`（`Appearance.Button` の `RadioButton`）で、排他選択は WinForms の既定動作（同一親要素内で排他）に任せます。
- 選択中の選択肢はアクセント色の背景と白文字で表示します。

### 11.2 カテゴリセクション

- `CategorySection` は 2 列の `TableLayoutPanel` です。名称列は AutoSize とし、グループ内で最も長い名称に合わせて幅が決まります。
- 見出し・説明・補足は全列を結合して配置し、折り返し幅をセクション幅へ追従させます。
- 変換項目は 1 行に 1 つ配置します（Avalonia UI 版の折り返し配置とは異なりますが、項目の並び順は同一です）。

### 11.3 文字列の置換

- 1 つの置換ルールは 4 列（検索文字列・置換文字列・正規表現・操作）と、その下のエラーメッセージ行で表示します。
- 編集内容は `ReplacePairItem`（INotifyPropertyChanged）へ双方向バインドし、検証は ViewModel 側で実行します。
- 一覧の変更（追加・削除・プリセット読み込み）に追従して行を作り直します。

### 11.4 設定の管理

- ヘッダー直下に固定し、スクロールしません。
- 左寄せにプリセット選択（`PresetComboBox`）と「プリセット編集」ボタン、右寄せに「エクスポート (JSON)」「インポート (JSON)」を配置します。

## 12. アイコンアセット

- アイコン形状は Core の `FluentIconData`（SVG のパスデータ。読み込みは `EsUtil.Platform.Core` の `SvgIconSource`）を唯一の定義元とし、MewUI 版・WinUI 3 版・Avalonia UI 版と共有します。
- GDI+ には SVG のパーサが無いため、解析と GDI+ の `GraphicsPath` への変換は `EsUtil.Ui.WinForms.Interop` の `SvgPathInterop` が行います（内部で `EsUtil.Platform.Core` の `SvgPathParser` を使用します。本アプリは解析を複製しません）。
- 塗りつぶし規則は nonzero（`FillMode.Winding`）です。SVG の既定どおり交差の向きで抜き（歯車のリング・中央の輪）を表します。
- 生成は初回アクセスのみで、アイコンは 2 種・サイズ固定のためキャッシュは自然に上限 2 件となります。
- ネイティブ exe のアイコンは共有の `ZenHanConverter.ico` を `Directory.Build.targets` の `ApplicationIcon` が埋め込みます。

## 13. 設定の保存と復元

- 保存先は `%LOCALAPPDATA%\ZenHanConverter\`（`AppSetting.json` / ユーザープリセット）で、他 UI と共有します。
- `SettingsPersistenceBase` のデバウンス付き自動保存（300ms）を利用します。
- 終了時はデバウンスを待たず、`CancelPendingSave` の後に同期で保存します。

## 14. ウィンドウ位置・サイズの復元と保存

- 位置とサイズは DIP で `AppSetting` へ保存し、表示時に DPI スケールで物理ピクセルへ換算します。
- 復元は `OnLoad`（自動スケーリング完了後・初回表示前）で行います。
- 保存位置が表示領域外の場合は Core の `ScreenVisibleArea.Clamp` で見える位置へ補正します。
- 最大化中に終了した場合は、通常状態での最後の位置とサイズを保存します。

## 15. クリップボード変換

- 変更検出は `System.Windows.Forms.Timer`（250ms）で `GetClipboardSequenceNumber` をポーリングし、`EsUtil.Platform.Core` の `WinClipboardChangeDetector` に判定を委譲します。
- タイマーは UI スレッドで動くため `ContentChanged` は常に UI スレッドで発行されます。共有の `HomeViewModel` は `IUiDispatcher` を通じて UI スレッドへ処理を戻します（本アプリの実装は `SynchronizationContextUiDispatcher`）。
- 読み書きは `EsUtil.Platform.Core` の `WinClipboard` へ委譲し、書き込めない場合は何もせず動作を継続します。

## 16. テストプロジェクト

`src/App.WinForms/tests` が `src/App.WinForms/src` の単体テストを持ちます。

| テスト | 対象 |
| --- | --- |
| `src/App.WinForms/tests/Helpers/FluentIcons.Tests.cs` | アイコン画像の生成 |

ホーム画面と設定画面の ViewModel は 4 UI で共有するため、テストは `src/App.Core.Presentation/tests` にあります。

## 17. 依存関係

本プロジェクトが直接参照するプロジェクトとパッケージです（版は `Directory.Packages.props` が単一所有します）。

| 種別 | 参照先 | 用途 |
| --- | --- | --- |
| プロジェクト | `ZenHanConverter.App.Core` | 設定モデル・変換設定の EsUtil への写像・共通基盤 |
| プロジェクト | `ZenHanConverter.App.Core.Presentation` | UI 非依存の ViewModel |
| パッケージ | `EsUtil.Ui.WinForms.Interop` | SVG パスデータの解析と GDI+ への変換 |
| パッケージ | `CommunityToolkit.Mvvm` | 変更通知とコマンド |
| パッケージ | `Microsoft.Extensions.Hosting` | DI コンテナ |

- 依存の版は `Directory.Packages.props` が単一所有し、復元は `packages.lock.json` で固定します（`.github/CONTRIBUTING.md`）。

## 18. 例外処理ポリシー

- `Program` が `Application.ThreadException`、`AppDomain.UnhandledException`、`TaskScheduler.UnobservedTaskException` を購読し、`Debug.WriteLine` へ出力します。
- クリップボードのアクセス拒否（`UnauthorizedAccessException` / `COMException` / `ExternalException`）は想定内の通常動作として握り潰します。

## 19. 他 UI（MewUI 版・WinUI 3 版・Avalonia UI 版）との差異

| 項目 | WinForms 版 | 理由 |
| --- | --- | --- |
| 配布方式 | 単一ファイル自己完結（AOT なし） | WinForms は Native AOT に対応せず、トリミングも非サポート（`NETSDK1175`） |
| アイコン描画 | SVG パスデータを EsUtil の `SvgPathInterop` で `GraphicsPath` へ変換して描画 | GDI+ に SVG のパーサが無いため（解析は共有ライブラリが単一所有） |
| 変換項目の配置 | 1 行に 1 項目（折り返しなし） | WinForms のレイアウトで折り返しを再現すると高さ計算が不安定になるため |
| ウィンドウの移動 | タイトルバーのマウス押下で `WM_NCLBUTTONDOWN`（`HTCAPTION`）を送って OS のドラッグ操作を開始 | 子コントロールが覆う領域には `WM_NCHITTEST` が届かないため |
| ウィンドウのリサイズ | フォームが `Padding` で確保した外周で `WM_NCHITTEST` に応答 | 同上 |
| ホーム画面の分割 | `TableLayoutPanel` の割合（`SizeType.Percent`）+ 自前の分割バー | 他 UI には分割の仕組みが標準で用意されているため |
| プリセット未選択の表示 | 空欄 | WinForms の `ComboBox` にプレースホルダーが無いため |
| 削除ボタンの表示 | `✕` の文字 | GDI+ の既定フォントで絵文字が描画できない場合があるため |
| ウィンドウ操作ボタンのグリフ | `—` / `□` / `❐` / `✕` の文字 | 他 UI と同じ文字表現を共有 |
