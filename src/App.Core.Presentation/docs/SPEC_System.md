# App.Core.Presentation システム仕様書

本ドキュメントは `src/App.Core.Presentation`（UI フレームワーク非依存のプレゼンテーション層）の内部設計を記載します。
メソッド内部のコードは記載しません。

## 目次 <!-- omit from toc -->

- [1. システム概要](#1-システム概要)
- [2. 技術スタック](#2-技術スタック)
- [3. 位置づけ](#3-位置づけ)
- [4. アーキテクチャ](#4-アーキテクチャ)
- [5. コンポーネント構成](#5-コンポーネント構成)
- [6. 排他選択の同期](#6-排他選択の同期)
- [7. 置換ルールの即時反映](#7-置換ルールの即時反映)
- [8. プリセット選択を所有する型](#8-プリセット選択を所有する型)
- [9. テストプロジェクト](#9-テストプロジェクト)
- [10. 依存関係](#10-依存関係)
- [11. 例外処理ポリシー](#11-例外処理ポリシー)
- [12. 各 UI との関係](#12-各-ui-との関係)

## 1. システム概要

設定画面とホーム画面の ViewModel を 4 つの UI 実装（MewUI 版 / WinUI 3 版 / Avalonia UI 版 / WinForms 版）で共有するためのライブラリです。
UI フレームワークの型を一切参照せず、`src/App.Core` と `CommunityToolkit.Mvvm` のみに依存します。

## 2. 技術スタック

- .NET 11
- CommunityToolkit.Mvvm（`ObservableObject` / `[ObservableProperty]` / `[RelayCommand]`）
- `src/App.Core`（設定モデル・変換設定の EsUtil への写像・カテゴリ定義）

## 3. 位置づけ

```text
┌──────────────────────────────────────────────────────────────┐
│ App 層（UI フレームワーク依存）                               │
│   App.MewUI / App.WinUI3 / App.AvaloniaUI / App.WinForms      │
│   ・View（画面の構築）                                        │
│   ・IUiDispatcher の実装（UI スレッドへの委譲）               │
│   ・Services（クリップボード監視・ナビゲーション）            │
└───────────────────────────┬──────────────────────────────────┘
                            │ 一方向依存（参照のみ）
┌───────────────────────────▼──────────────────────────────────┐
│ Presentation 層（本プロジェクト・UI フレームワーク非依存）    │
│   HomeViewModel（IUiDispatcher 経由で UI スレッドへ委譲）     │
│   SettingsViewModel / ZenHanConvertItem / SegmentOption       │
│   SegmentItem / SegmentDefine / SegmentDefinitions            │
│   ReplacePairItem / PresetEditDialogViewModel                 │
│   PresetNameValidator / SplitLayout                           │
│   HomeDisplayText（共有する表示文言）                         │
└───────────────────────────┬──────────────────────────────────┘
                            │ 一方向依存（参照のみ）
┌───────────────────────────▼──────────────────────────────────┐
│ Core 層（UI フレームワーク非依存）                            │
│   ConvertConfig / CharConverter                              │
│   ScreenVisibleArea / FluentIconData ほか                     │
└──────────────────────────────────────────────────────────────┘
```

逆方向の依存はありません。Presentation 層は UI の型（`Control` / `Window` / `Dispatcher` 等）を参照しないため、
ヘッドレスで単体テストできます。

## 4. アーキテクチャ

```mermaid
classDiagram
    direction TB
    class SettingsViewModel {
        +ConvertConfig ConvertConfig
        +IList~ZenHanConvertItem~ NumberItems
        +IList~ZenHanConvertItem~ AlphabetItems
        +IList~ZenHanConvertItem~ KanaItems
        +IList~ZenHanConvertItem~ SymbolItems
        +IList~ZenHanConvertItem~ EtcZenHanAsciiItems
        +IList~ZenHanConvertItem~ EtcBackslashYenItems
        +IList~ZenHanConvertItem~ EtcSpecialItems
        +IList~ZenHanConvertItem~ EtcMultiSpaceItems
        +ObservableCollection~string~ PresetNames
        +ObservableCollection~ReplacePairItem~ ReplaceItems
        +string? SelectedPresetName
    }
    class ZenHanConvertItem {
        +string Label
        +bool IsEnabled
        +IReadOnlyList~SegmentOption~ Options
        +string SelectedLabel
    }
    class SegmentOption {
        +string Content
        +string GroupName
        +bool IsEnabled
        +bool IsSelected
    }
    class ReplacePairItem {
        +string Search
        +string Replace
        +bool IsRegex
        +string? ErrorMessage
    }
    class PresetEditDialogViewModel {
        +string PresetName
        +string? ErrorMessage
        +bool CanSave
        +bool CanDelete
    }
    class ConvertConfig
    class SegmentDefinitions
    class ZenHanReplacementRule

    SettingsViewModel --> ZenHanConvertItem : 生成
    SettingsViewModel --> ReplacePairItem : 監視
    SettingsViewModel --> ConvertConfig : 読み書き
    SettingsViewModel --> SegmentDefinitions : 定義を参照
    PresetEditDialogViewModel --> SettingsViewModel : 保存・削除を委譲
    ZenHanConvertItem --> SegmentOption : 生成
    ZenHanConvertItem --> ConvertConfig : 選択値を反映
    ReplacePairItem --> ZenHanReplacementRule : 変換
    ReplacePairItem ..> ZenHanReplacementRule : 正規表現の検証を委譲
```

## 5. コンポーネント構成

| コンポーネント | 責務 |
| --- | --- |
| `HomeViewModel` | ホーム画面のクリップボード監視・自動変換・書き戻しを担い、UI スレッドへの委譲だけを `IUiDispatcher` に任せる |
| `SettingsViewModel` | 8 カテゴリの変換設定、置換ルール、プリセット、JSON 入出力の状態を保持し、`ConvertConfig` と同期する |
| `ZenHanConvertItem` | 1 つの変換設定に対応する表示項目。排他選択の確定を単一所有する |
| `SegmentOption` | 排他選択の表示状態のみを持つ（設定値は持たない） |
| `SegmentItem` / `SegmentDefine` | セグメント選択肢と1変換項目の表示定義を保持する |
| `SegmentDefinitions` | 8カテゴリのセグメント表示定義を一括提供する |
| `ReplacePairItem` | 置換ルール 1 行の編集値と検証結果を保持する |
| `PresetEditDialogViewModel` | プリセット名の検証と保存・削除の可否を判断する |
| `PresetNameValidator` | プリセット名の正規化・組込み判定・禁止文字・予約語・既存名を検証する |
| `SplitLayout` | 分割比率の上下限・上下重量・ドラッグ換算を行う |
| `HomeDisplayText` | ホーム画面が共有する表示文言の単一所有元 |

## 6. 排他選択の同期

排他選択は、UI フレームワークによって表現方法が異なります。本プロジェクトは 2 つの窓口を提供し、
どちらからでも同じ設定値へ到達できるようにしています。

```mermaid
sequenceDiagram
    participant UI as View
    participant Item as ZenHanConvertItem
    participant Option as SegmentOption
    participant Config as ConvertConfig

    Note over UI,Config: 経路 1: 選択肢ごとのコントロール（Avalonia UI 版・WinForms 版）
    UI->>Option: IsSelected = true
    Option->>Item: PropertyChanged(IsSelected)
    Item->>Config: ModePropDef.Set（型安全なデリゲート）
    Item->>Item: SyncOptionsFromConfig で他の選択肢を解除

    Note over UI,Config: 経路 2: 選択値を 1 つで表すコントロール（MewUI 版・WinUI 3 版）
    UI->>Item: SelectedLabel = "半角"
    Item->>Config: ModePropDef.Set
    Item->>Item: SyncOptionsFromConfig
    UI->>Option: IsSelected を双方向バインドで受け取る

    Note over UI,Config: 経路 3: 設定側からの変更（プリセット読み込み・インポート）
    Config->>Item: PropertyChanged
    Item->>Item: SyncOptionsFromConfig
    Item->>UI: SelectedLabel / Options の変更通知
```

循環更新は `_isSyncing` フラグで防止します。

## 7. 置換ルールの即時反映

`SettingsViewModel` は `ReplacePairItem` の変更通知を購読し、編集内容を検証して設定へ反映します。

```mermaid
sequenceDiagram
    participant UI as View
    participant Item as ReplacePairItem
    participant VM as SettingsViewModel
    participant Config as ConvertConfig

    UI->>Item: Search / Replace / IsRegex を設定
    Item->>VM: PropertyChanged
    VM->>Item: Validate()
    Note right of VM: エラーメッセージ自身の変更では<br/>再検証しない（無限ループ防止）
    VM->>Config: 有効な行のみを EsUtil の ReplacePairs へ反映
    Item->>UI: ErrorMessage の変更通知（バインドで表示）
```

`ReloadReplaceItemsFromConfig` で一覧を作り直す場合は、作り直す前に必ず全行の購読を解除します
（解除しないと古い行が購読され続けます）。

## 8. プリセット選択を所有する型

`SelectedPresetName` は本プロジェクトの `SettingsViewModel` が保持し、タイトルバーと設定画面の双方が同じ値をバインドします。
再帰的な読み込みは `_isUpdatingSelection` フラグで防止します。

| 変更の発生源 | 動作 |
| --- | --- |
| UI のドロップダウンで選択 | `LoadPreset` を実行して設定へ反映 |
| 設定が変更された（プリセットと一致） | `FindMatchingPreset` の結果を名前へ自動設定 |
| 設定が変更された（一致なし） | 名前を未選択にする |

- **設定が変わるたびに照合が走ります**（置換行の 1 文字入力でも `ConvertConfig` の変更通知から呼ばれます）。 そのため照合の側で「組み込みプリセットの適用結果」と「ユーザー プリセットの読み込み結果」を覚えます（`ConvertConfig.FindMatchingPreset`）。 ユーザー プリセットはファイルの最終更新日時と長さを鍵にするため、保存・削除・外部からの編集のいずれでも読み直します。
- **プリセット一覧（`RefreshPresets`）は差分が無ければ何もしません**。 1 件ずつ足すと一覧の再読み込みのたびに UI が件数分だけ作り直しを要求されます（MewUI は通知ごとに全件を複製し、WinForms は毎回配列へ写して比較します）。

## 9. テストプロジェクト

`test/App.Core.Presentation` が本プロジェクトの単体テストを持ちます。

```text
test/App.Core.Presentation
├── AssemblyInfo.cs                          並列実行の無効化（プリセット保存先がプロセス全体で共有されるため）
└── ViewModels/
    ├── SettingsViewModelTests.cs            項目生成・設定同期・置換ルール・プリセット・JSON 入出力
    ├── ZenHanConvertItemTests.cs            排他選択・設定同期・通知・破棄
    ├── ReplacePairItemTests.cs              既定値・検証・変換・変更通知
    ├── PresetEditDialogViewModelTests.cs    名前の検証状態遷移・保存・削除
    └── SettingsInitPerformanceTests.cs      初期化と Expression.Compile のコスト計測
```

ファイルを書き込むテストは、実ユーザーの設定を汚さないよう
`SettingsPersistenceBase.AutoSaveFileName` と `ConvertConfig.PresetDirectory` を一時ディレクトリへ差し替えます。

## 10. 依存関係

本プロジェクトが直接参照するプロジェクトとパッケージです（版は `Directory.Packages.props` が単一所有します）。

| 種別 | 参照先 | 用途 |
| --- | --- | --- |
| プロジェクト | `ZenHanConverter.App.Core` | 設定モデル・変換設定の EsUtil への写像・共通基盤 |
| パッケージ | `CommunityToolkit.Mvvm` | 変更通知とコマンド |

- 依存の版は `Directory.Packages.props` が単一所有し、復元は `packages.lock.json` で固定します（`.github/CONTRIBUTING.md`）。

## 11. 例外処理ポリシー

- 設定ファイルの読み書きは Core の `SettingsPersistenceBase` が握り潰します（自動保存はベストエフォート）。
- 本プロジェクトが独自に例外を送出するのは、置換ルールの検証結果を返す場合のみです（戻り値で表現し、例外は投げません）。

## 12. 各 UI との関係

| 項目 | 内容 |
| --- | --- |
| 参照方法 | 各アプリの ViewModel・View が `using EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels;` を宣言する |
| XAML からの参照 | `xmlns:vm="using:EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels"` |
| `HomeViewModel` | **本プロジェクトに含める**（UI スレッドへの委譲は `IUiDispatcher` に抽象化し、各 UI が実装する） |
| `MainWindowViewModel` | 本プロジェクトに含めない（画面解決が UI の型に依存するため） |
| ナビゲーション項目 | アイコン表現が UI の型（`Geometry` / `NavigationIcon` 等）に依存するため各アプリに残す |
