# App.Core.Presentation 外部機能仕様書

本ドキュメントは `src/App.Core.Presentation`（UI フレームワーク非依存のプレゼンテーション層）の公開 API 仕様を記載します。
メソッド内部のコードは記載しません。外部利用者に関係する情報のみを扱います。

## 目次 <!-- omit from toc -->

- [1. 共有コア](#1-共有コア)
- [2. 公開型一覧](#2-公開型一覧)
  - [2.1 ViewModels（`EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels`）](#21-viewmodelsesutilzenhanconverterappcorepresentationviewmodels)
    - [2.1.1 `HomeViewModel : ObservableObject, IDisposable`](#211-homeviewmodel--observableobject-idisposable)
    - [2.1.2 `SettingsViewModel : ObservableObject`](#212-settingsviewmodel--observableobject)
    - [2.1.3 `ZenHanConvertItem : ObservableObject, IDisposable`](#213-zenhanconvertitem--observableobject-idisposable)
    - [2.1.4 `SegmentOption : ObservableObject`](#214-segmentoption--observableobject)
    - [2.1.5 `ReplacePairItem : ObservableObject`](#215-replacepairitem--observableobject)
    - [2.1.6 `PresetEditDialogViewModel : ObservableObject`](#216-preseteditdialogviewmodel--observableobject)
    - [2.1.7 `HomeDisplayText`（静的クラス）](#217-homedisplaytext静的クラス)
    - [2.1.8 `SegmentItem` / `SegmentDefine`（レコード）](#218-segmentitem--segmentdefineレコード)
    - [2.1.9 `SegmentDefinitions`（静的クラス）](#219-segmentdefinitions静的クラス)
    - [2.1.10 `PresetNameValidationKind` / `PresetNameValidation` / `PresetNameValidator`](#2110-presetnamevalidationkind--presetnamevalidation--presetnamevalidator)
    - [2.1.11 `SplitLayout`（静的クラス）](#2111-splitlayout静的クラス)

## 1. 共有コア

設定モデル・変換設定の EsUtil への写像・Win32 API・アイコンデータは `src/App.Core`（UI 非依存）が提供します。
プリセット名検証、分割比率、変換カテゴリの表示定義と ViewModel は本プロジェクトが提供し、変換エンジンと置換ルールは EsUtil が所有します。
公開 API は `../../App.Core/docs/SPEC_ExtFunc.md` を参照してください。

## 2. 公開型一覧

### 2.1 ViewModels（`EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels`）

4 つの UI（MewUI 版 / WinUI 3 版 / Avalonia UI 版 / WinForms 版）が共有します。

#### 2.1.1 `HomeViewModel : ObservableObject, IDisposable`

ホーム画面のデータ管理。 4 つの UI が同じ実装を共有します。

- `string BeforeText` — 変換前のテキスト（変更時に自動変換）
- `string ConvertedText` — 変換後のテキスト（変化がない場合は「変換不要 (変更なし)」）
- `double SplitRatio` — 上ペインが占める分割比率
- `void SetSplitRatio(double ratio)` — 分割比率を上下限へ補正して設定
- `void BeginSplitRatioDrag()` — ドラッグ開始時の分割比率を保持
- `void UpdateSplitRatioFromDragStart(double deltaY, double trackHeight)` — ドラッグ開始点からの移動量で更新
- `void UpdateSplitRatioFromDelta(double deltaY, double trackHeight)` — 前回通知からの移動量で更新
- `void Dispose()` — クリップボードのイベント購読の解除（重複呼び出しは安全）

コンストラクターは `ITextConverter` / `EsUtil.Platform.Core.Native.IClipboardService` /
`EsUtil.Platform.Core.Native.IClipboardChangeMonitor` / `AppSetting` / `IUiDispatcher` を受け取ります。
クリップボードの読み取りと書き戻しは `AppSetting.IsClipboardConvertEnabled` が true の場合だけ行い、
全角/半角変換は常に有効です（`ConvertConfig.IsZenHanEnabled` は参照しません）。
`IUiDispatcher` は UI スレッドへの委譲だけを担い、各 UI が実装します。

#### 2.1.2 `SettingsViewModel : ObservableObject`

設定画面のデータ管理。

- `ConvertConfig ConvertConfig` — 変換設定
- `IList<ZenHanConvertItem> NumberItems` / `AlphabetItems` / `KanaItems` / `SymbolItems` — 各カテゴリの変換アイテム一覧
- `IList<ZenHanConvertItem> EtcZenHanAsciiItems` / `EtcBackslashYenItems` / `EtcSpecialItems` / `EtcMultiSpaceItems` — その他の変換アイテム一覧
- `ObservableCollection<string> PresetNames` — プリセット名一覧
- `ObservableCollection<ReplacePairItem> ReplaceItems` — 置換ルール一覧
- `string? SelectedPresetName` — 選択中のプリセット名（変更時にプリセットを読み込む）
- `void ValidateAllAndSyncToConfig()` — 全置換行を検証し、有効な行のみを設定へ反映
- `void ValidateItemAndSync(ReplacePairItem item)` — 指定行を検証して全体を反映
- `void ReloadReplaceItemsFromConfig()` — 置換ルール一覧を設定から再構築
- `void RefreshPresets()` — プリセット一覧を更新
- `void ExportSettings(string filePath)` — 設定のエクスポート
- `string? ImportSettings(string filePath)` — 設定のインポート（成功時 null / 失敗時メッセージ）
- `void SavePreset(string name)` — プリセットの保存（空・空白のみは何もしない）
- `void LoadPreset(string? name)` — プリセットの読み込み（null・空は何もしない）
- `void DeletePreset(string? name)` — プリセットの削除（null・空・組込みプリセットは何もしない）
- `IRelayCommand AddReplaceRowCommand` — 置換行の追加
- `IRelayCommand DeleteReplaceRowCommand` — 置換行の削除

置換ルールの編集は `ReplacePairItem` の変更通知を購読して自動で検証・反映するため、
UI 側から `ValidateItemAndSync` を呼ぶ必要はありません（公開しているのは再同期を明示したい場合のためです）。

#### 2.1.3 `ZenHanConvertItem : ObservableObject, IDisposable`

設定画面の変換項目（1 つの変換設定に対応）。

- `string Label` — 項目ラベル
- `bool IsEnabled` — 有効状態
- `bool? ForceEnableState` — 強制的な有効状態（指定がない場合は null）
- `IReadOnlyList<SegmentOption> Options` — 選択肢ごとにコントロールを並べる UI 用の一覧
- `string SelectedLabel` — 選択肢を 1 つのコントロールで表す UI 用の選択値（変更時は設定へ反映）
- `void Dispose()` — イベント購読の解除（重複呼び出しは安全）

#### 2.1.4 `SegmentOption : ObservableObject`

排他選択の選択肢 1 件。

- `string Content` — 表示テキスト
- `string GroupName` — 排他選択のグループ名（同一行内で同一・行間で異なる）
- `bool IsEnabled` — この選択肢が有効かどうか
- `bool IsSelected` — 選択状態（`ZenHanConvertItem` が設定と同期する）

#### 2.1.5 `ReplacePairItem : ObservableObject`

文字列置換ペアの編集項目。

- `string Search` — 検索文字列（空不可）
- `string Replace` — 置換文字列（空不可）
- `bool IsRegex` — 正規表現を使用するかどうか
- `string? ErrorMessage` — バリデーションエラーメッセージ（null ならエラーなし）
- `string? Validate()` — バリデーションの実行（正常時は null）
- `ZenHanReplacementRule ToPair()` — EsUtil の置換ルールへの変換（事前に `Validate` の呼び出しが必要）

#### 2.1.6 `PresetEditDialogViewModel : ObservableObject`

プリセット編集ダイアログのデータと検証。

- `string PresetName` — 入力されたプリセット名（変更時に検証）
- `string? ErrorMessage` — 検証エラーメッセージ
- `bool CanSave` / `bool CanDelete` — 各操作の可否
- `void SetCloseAction(Action closeAction)` — ダイアログを閉じるアクションの登録
- `IRelayCommand SaveCommand` / `DeleteCommand` / `CloseCommand`

プリセット名の検証・正規化は本プロジェクトの `PresetNameValidator` が所有し、この ViewModel は検証結果をメッセージとボタンの有効/無効へ写します。

検証結果の組み合わせは次のとおりです。

| 条件 | メッセージ | 保存 | 削除 |
| --- | --- | --- | --- |
| 空文字 | なし | 無効 | 無効 |
| 組込みプリセット | 組込みプリセットです。 | 無効 | 無効 |
| 使用不可文字を含む | 使用できない文字が含まれます。 | 無効 | 既存なら有効 |
| built-in / builtin を含む | built-in または builtin は使用できません。 | 無効 | 既存なら有効 |
| 既存ユーザープリセット | 既に存在します。 | 有効 | 有効 |
| 新規の有効な名前 | なし | 有効 | 無効 |

#### 2.1.7 `HomeDisplayText`（静的クラス）

ホーム画面が共有する表示文言の単一所有元。

- `const string NoChange` — 変換結果が元テキストと同一の場合に表示する文言（「変換不要 (変更なし)」）

4 つの UI が共有する `HomeViewModel` がこの定数を参照します。テストは仕様の固定のため、定数ではなくリテラルで期待値を記述します。

#### 2.1.8 `SegmentItem` / `SegmentDefine`（レコード）

設定画面のセグメント表示定義を保持します。

- `SegmentItem(string Content, object Value, bool IsEnabled = true)` — 個別セグメント（表示テキスト・設定値・有効状態）
- `SegmentDefine(string Label, ModePropDef Mode, double Height = NaN, SegmentItem[]? Segments = null, bool? ForceEnableState = null)` — 1変換項目の定義（ラベル・モード・高さ・セグメント配列・強制有効状態）

#### 2.1.9 `SegmentDefinitions`（静的クラス）

設定画面の変換カテゴリ定義を提供します。

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `NumberDefs` / `AlphabetDefs` | `SegmentDefine[]` | 数字・英字の変換項目 |
| `KanaDefs` | `SegmentDefine[]` | かな（半角カナ・全角カタカナ・全角ひらがな）の変換項目 |
| `SymbolDefs` | `SegmentDefine[]` | 記号の変換項目 |
| `EtcZenHanAsciiDefs` / `EtcBackslashYenDefs` | `SegmentDefine[]` | 約物・バックスラッシュ・円記号の変換項目 |
| `EtcSpecialDefs` / `EtcMultiSpaceDefs` | `SegmentDefine[]` | 特殊文字・連続スペースの変換項目 |

#### 2.1.10 `PresetNameValidationKind` / `PresetNameValidation` / `PresetNameValidator`

プリセット編集のViewModelがプリセット名を検証するための型と純粋検証入口です。

- `PresetNameValidationKind` — `Valid` / `Empty` / `BuiltIn` / `InvalidFileNameChars` / `ReservedKeyword` / `ExistingUserPreset`
- `PresetNameValidation` — `Kind` / `Name` / `IsExistingUserPreset`
- `static PresetNameValidation Validate(string? name, IEnumerable<string>? userPresetNames = null)` — 名前を正規化して検証します。
- `static bool ContainsInvalidFileNameChars(string name)` — ファイル名に使用できない文字を含むか判定します。
- `static bool ContainsBuiltInKeyword(string name)` — `built-in` / `builtin` を正規化して判定します。

組込みプリセット名の判定には `App.Core.Models.ConvertConfig` を参照します。

#### 2.1.11 `SplitLayout`（静的クラス）

上下 2 分割レイアウトの分割比率を Presentation 層で扱います。

| メンバー | 型 | 説明 |
| --- | --- | --- |
| `DefaultRatio` | `double`（const） | 既定の分割比率（0.5） |
| `MinRatio` / `MaxRatio` | `double`（const） | 分割比率の下限 0.1 / 上限 0.9 |
| `ClampRatio(double ratio)` | `double` | 比率を有効範囲へ補正する（NaN は既定値） |
| `RatioFromDrag(double startRatio, double deltaY, double trackHeight)` | `double` | ドラッグ量から新しい分割比率を求める |
| `TopWeight(double ratio)` / `BottomWeight(double ratio)` | `double` | 上ペイン / 下ペインの割合（合計 1.0）を求める |
