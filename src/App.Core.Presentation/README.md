# ZenHanConverter.App.Core.Presentation

4 つの UI 実装（MewUI 版 / WinUI 3 版 / Avalonia UI 版 / WinForms 版）が共有する**UI フレームワーク非依存のプレゼンテーション層**です。

## 1. 目的

設定画面の ViewModel は、共有コア（`src/App.Core`）と `CommunityToolkit.Mvvm` だけに依存し、
UI フレームワークの型を一切参照しません。 4 つの UI 版は**この 1 つの実装を共有**するため、
同じコードを 4 か所で保守する必要がなく、**変換結果や設定仕様がアプリごとにずれません**。

## 2. 収録する ViewModel

| 型 | 責務 |
| --- | --- |
| `HomeViewModel` | ホーム画面のデータ管理（クリップボード変更の監視・自動変換・書き戻し・分割比率。UI スレッドへの委譲は `IUiDispatcher` に任せる） |
| `SettingsViewModel` | 設定画面のデータ管理（8 カテゴリの変換設定・置換ルール・プリセット・JSON 入出力） |
| `ZenHanConvertItem` | 変換項目 1 件（ラベル・有効状態・排他選択・選択インデックス） |
| `SegmentOption` | 排他選択の選択肢 1 件（表示テキスト・選択状態） |
| `SegmentItem` / `SegmentDefine` | 設定画面のセグメント表示定義（ラベル・モード・有効状態・高さ） |
| `SegmentDefinitions` | 8 カテゴリのセグメント表示定義の一括提供 |
| `SegmentLabelLayout` | セグメント行のラベルを名称部と記号部へ分割する表示ロジック |
| `ReplacePairItem` | 置換ルール 1 行（検索文字列・置換文字列・正規表現・検証エラー） |
| `PresetEditDialogViewModel` | プリセット編集ダイアログ（名前の検証・保存・削除） |
| `HomeDisplayText` | ホーム画面が共有する表示文言（「変換不要 (変更なし)」） |
| `SplitLayout` | 上下分割比率の補正・重量・ドラッグ換算 |

ホーム画面の ViewModel も本プロジェクトが唯一の実装です。 UI フレームワーク固有の処理は、
`App.Core` の `IUiDispatcher` と、EsUtil Platform Core の `IClipboardService` / `IClipboardChangeMonitor` を各 UI または共通基盤へ注入します。

## 3. 排他選択の 2 通りの使い方

`ZenHanConvertItem` は、UI フレームワークごとに異なる排他選択の表現に対応するため、次の 2 つの窓口を持ちます。

| 窓口 | 用途 | 使用している UI |
| --- | --- | --- |
| `Options`（`SegmentOption` の一覧） | 選択肢ごとにコントロールを並べる UI へ、`IsSelected` を双方向バインドする | Avalonia UI 版・WinForms 版 |
| `SelectedLabel`（文字列） | 選択肢を 1 つのコントロールで表す UI へ、選択値として双方向バインドする | MewUI 版・WinUI 3 版 |

どちらの経路から変更しても設定へ反映され、設定側からの変更は双方へ再同期されます。

## 4. 依存方向

```text
App（App.MewUI / App.WinUI3 / App.AvaloniaUI / App.WinForms）
  └──> Presentation（本プロジェクト）
         └──> Core（設定モデル・変換設定の写像・Win32 API）
```

本プロジェクトが UI フレームワークへ依存することはありません。逆方向の依存もありません。

## 5. ビルド

```powershell
dotnet build src/App.Core.Presentation/src/App.Core.Presentation.csproj
```

## 6. テスト

`src/App.Core.Presentation/tests` が本プロジェクトの単体テストを持ちます。

```powershell
dotnet test --project src/App.Core.Presentation/tests/App.Core.Presentation.Tests.csproj
```

詳細な設計は `docs/SPEC_System.md`、公開 API は `docs/SPEC_ExtFunc.md` を参照してください。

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
