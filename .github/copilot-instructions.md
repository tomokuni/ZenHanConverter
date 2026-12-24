# Custom Instructions

本リポジトリの規約は**主題ごとに 1 文書**へ分けている。 本ドキュメントは**索引**であり、規則を重複して記載しない（規則の所有者は各文書である）。

## 1. 規約の一覧（主題ごとの所有者）

| 主題 | 所有者 |
| --- | --- |
| コーディング（設計原則・記述スタイル・型設計・性能・非同期/UI・コメント・文章作法） | 汎用: [`.github/standards/coding.md`](standards/coding.md) / 固有: [`.github/コーディング規約.md`](コーディング規約.md) |
| 命名（名前空間・フォルダ・ファイル・型・メンバー・ログ名・テスト名・用語） | 汎用: [`.github/standards/naming.md`](standards/naming.md) / 固有: [`.github/命名規約.md`](命名規約.md) |
| テスト（xUnit v3 の 4 系・Microsoft Testing Platform・構造・網羅・ヘルパー・実行） | 汎用: [`.github/standards/testing.md`](standards/testing.md) / 固有: [`.github/テスト規約.md`](テスト規約.md) |
| ログ（レベル・接頭辞・所有者・書式・定義） | 汎用: [`.github/standards/logging.md`](standards/logging.md) / 固有: [`.github/ログ規約.md`](ログ規約.md) |
| ドキュメント（README / SPEC_ExtFunc / SPEC_System の役割・配置・更新・記載範囲） | 汎用: [`.github/standards/documentation.md`](standards/documentation.md) / 固有: [`.github/ドキュメント規約.md`](ドキュメント規約.md) |
| 依存関係（プロジェクト参照の許可範囲） | [`.github/依存関係.md`](依存関係.md) |
| ビルド設定（MSBuild プロパティ・TFM・抑止の一覧） | 汎用: [`.github/standards/build.md`](standards/build.md) / 固有: [`.github/ビルド設定規約.md`](ビルド設定規約.md) |
| 例外処理（送出・捕捉・翻訳） | 汎用: [`.github/standards/exceptions.md`](standards/exceptions.md) / 固有: [`.github/例外処理規約.md`](例外処理規約.md) |
| 検証（ビルド・テスト・lint の手順と合否基準） | 汎用: [`.github/standards/verification.md`](standards/verification.md) / 固有: [`.github/検証規約.md`](検証規約.md) |
| コミット（メッセージ・ブランチ・タグ・版の上げ方） | 汎用: [`.github/standards/commits.md`](standards/commits.md) / 固有: [`.github/コミット規約.md`](コミット規約.md) |
| リファクタリングの指針（よくある指摘） | 汎用: [`.github/standards/refactoring.md`](standards/refactoring.md) / 固有: [`.github/リファクタリング指針.md`](リファクタリング指針.md) |
| リリース（CI・バージョン・配布物） | 汎用: [`.github/standards/release.md`](standards/release.md) / 固有: [`.github/リリース規約.md`](リリース規約.md) |
| 他のリポジトリへの流用 | [`.github/REUSING.md`](REUSING.md) |
| プロジェクト構成と層の帰属 | [`../README.md`](../README.md) |

**汎用の規則（複数のリポジトリで同じ内容を使う規範）は `.github/standards/` が所有者である**（正本は隣の共有リポジトリ。 規則は [`standards/README.md`](standards/README.md)）。 **スキル（手順だけを持つ。 規則は上表が持つ）**: `.github/skills/dotnet-app-verify` など。

## 2. GitHub Copilot の動作に関する指示

- 回答は日本語で行う。
- GitHub 操作の許可範囲は [`.github/コミット規約.md`](コミット規約.md) と [`.github/リリース規約.md`](リリース規約.md) が所有する。
- ファイルや出力を生成・編集する場合、文字コードは UTF-8 を使う。
- C# / .NET の専門家の視点で回答する。
- **提案が複数ある場合は、おすすめ順で並べて提示する**。
- コード変更は、Model / ViewModel / View の複数レイヤーを修正する必要がある場合でも実施する。
- **作業の前に、対象の規約（上表）を読む**。 規約と実装が食い違う場合は、**規約を先に更新してから**実装を直す。
- **実測してから書く**（推測でドキュメント・規約を書かない）。
- **検証は `pwsh -NoProfile -File .github/verify/verify.ps1` を 1 回実行する**（合否基準は [`.github/検証規約.md`](検証規約.md) が所有する。 手順を手作業で書き起こさない）。
- **手動確認書（`uitests/SPEC_ManualTest.md`）の実施は AI モデルを基本とする**（画面キャプチャとキー・ポインターの自動入力で実施し、AI では実施できない項目だけ人が実施する場合がある。 規則の所有者は [`.github/standards/documentation.md`](standards/documentation.md) §12）。
- **リリースできる状態に整えるときは、版の確定と `CHANGELOG.md` の更新だけでなく、各ドキュメントとコード中のドキュメント コメント・コード コメントが陳腐化していないかを AI にてチェックする**（[`リリース規約.md`](リリース規約.md) §1。 ドキュメントの直し方は [`ドキュメント規約.md`](ドキュメント規約.md)、コメントの直し方は [`コーディング規約.md`](コーディング規約.md)）。
- **GitHub の Pull Request レビューには `MAI Code 2 Flash` を指定する**（[`リファクタリング指針.md`](リファクタリング指針.md) §2。 レビュー用のエージェント定義はリポジトリへ置かない）。

## 3. このワークスペース/ソリューションに固有の事項

**本節は「このリポジトリの事実（〜である）」だけを持つ**。 規範（〜する）は各規約が所有する（分担は [`ドキュメント規約.md`](ドキュメント規約.md) が定める）。

### 3.1 ソリューションの構成

ZenHanConverter は Windows デスクトップの全角/半角変換アプリである（実行ファイルは Avalonia UI 版・MewUI 版・WinUI 3 版・WinForms 版の 4 つ）。

**再利用可能な層（共通基盤・変換の定義・UI コントロール）は隣のリポジトリ [`EsUtil`](../../EsUtil/README.md) へ分離されている**。 本ソリューションはそれを通常は**公開パッケージ（`PackageReference`）**で参照する（版は `EsUtilVersion` が単一所有する。 [`.github/依存関係.md`](依存関係.md) §2）。 現在は EsUtil の未公開 API を使うため、**一時的に `ProjectReference`** で参照している。

| 区分 | プロジェクト | 所在 |
| --- | --- | --- |
| 共通基盤（可搬） | `EsUtil.Platform.Core` / `EsUtil.Feature.ZenHan.Core` / `EsUtil.Feature.StyledText.Core` / `EsUtil.Feature.ColumnPacking.Core` | `../EsUtil` |
| UI コントロール（可搬） | `EsUtil.Ui.WinUI3.ColumnPacking` | `../EsUtil` |
| 共有層（製品固有） | `App.Core` / `App.Core.Presentation` | 本リポジトリ |
| アプリ | `App.AvaloniaUI` / `App.MewUI` / `App.WinUI3` / `App.WinForms` | 本リポジトリ |

| 知りたいこと | 所有者 |
| --- | --- |
| プロジェクト間の参照の許可 | [`依存関係.md`](依存関係.md) |
| 名前空間・フォルダ・アセンブリ名の対応 | [`命名規約.md`](命名規約.md) |
| ログの接頭辞 | [`ログ規約.md`](ログ規約.md) |
| 対象フレームワークの割り当て | [`ビルド設定規約.md`](ビルド設定規約.md) §4 |

### 3.2 このリポジトリ固有の事実

- **リポジトリは 2 つで、ワークスペースへ両方を載せる**（[`../ZenHanConverter.code-workspace`](../ZenHanConverter.code-workspace) が `../EsUtil` を含む）。 ライブラリ側の規約は [EsUtil の作業指示](../../EsUtil/.github/copilot-instructions.md) が所有する。
- **実行ファイルの名前は `<製品名>.<UI名>` とする**（`App.MewUI` → `ZenHanConverter.MewUI.exe`。 `<AssemblyName>` で指定する）。 配布物の zip は **`<製品名>.<UI名>.<版>.zip`**（例: `ZenHanConverter.MewUI.0.7.1.zip`。 `release-config.json` の `asset` が `{version}` を持つ）にし、exe の stem と揃える。 ライブラリはプロジェクト名と一致させる（`App.Core` → `ZenHanConverter.App.Core`）。
- **文字コードは UTF-8（BOM なし）**で統一する（[`.editorconfig`](../.editorconfig) の `charset = utf-8`）。
- **作業ツリーの改行コードは CRLF**（[`.editorconfig`](../.editorconfig) の `end_of_line = crlf`）。
- **設定の保存先は `%LOCALAPPDATA%\ZenHanConverter`** である（`App.Core` の `AppPaths` が単一所有する。 旧名のフォルダーからは初回起動時に移行する）。
- **CI は GitHub Actions で実行する**（`main` 向け PR と手動実行。 **push では実行しない**。 必須チェックは集約ジョブ `ci`）。 **公開（release）は `main` からのみ**行う（dry-run は `dev` でも実行できる）。
- **`EsUtil` 側の検証は EsUtil リポジトリで実行する**（本リポジトリの走査は `src/` と `test/` 配下だけを対象にし、EsUtil の文書は走査しない）。
