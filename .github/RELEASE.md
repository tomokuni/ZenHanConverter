# リリース規約（ZenHanConverter 固有）

**リリースの汎用原則は [`.github/standards/release.md`](standards/release.md) が所有者である**。 本ドキュメントは、ZenHanConverter のブランチ、ワークフロー、配布物、承認、復旧手順だけを持つ。

## 1. リリース手順

1. [`Directory.Build.props`](../Directory.Build.props)の `<Version>`と `CHANGELOG.md`の見出しを確定する。
2. `dev`から `main`へ Pull Requestを作り、`ci`と dry-run を確認する。
3. 最新の `main`へ追随し、Merge commitでマージする。
4. `main`で `release.yml`を手動実行し、`dry-run`または `dry-run-pack`を選ぶ。
5. 配布物と実行名を確認し、`release`モードへ進む。
6. `release`環境で承認し、公開、タグ、GitHub Release、配布物の添付を完了する。
7. 公開後に `dev`を公開済みのコミットへ fast-forwardできるか確認する。

- バージョンを自動インクリメントしない。
- `dry-run`は公開しない。
- `dry-run-pack`は配布物と SBOM を作って検証し、公開とタグ付けはしない。
- `release`は承認後に公開し、公開が成功した後だけタグと Release を作る。

## 2. ブランチとモード

| モード | 許可されるブランチ |
| --- | --- |
| `dry-run` | `main` / `dev` |
| `dry-run-pack` | `main` / `dev` |
| `release` | `main` |

- CI は `main`向け Pull Requestと手動実行だけで行い、pushでは実行しない。
- `main`へ直接 pushしない。
- `release`は同じコミット SHAの成功した `DryRun*`実行が必要である。 実行名は `DryRun <ブランチ> <SHA>`または `DryRun+Pack <ブランチ> <SHA>`で、別のコミットや失敗実行は参照しない。

## 3. 配布物

配布物の定義は [`.github/release-config.json`](release-config.json)が所有する。

| UI | exe | zip |
| --- | --- | --- |
| AvaloniaUI | `ZenHanConverter.AvaloniaUI.exe` | `ZenHanConverter.AvaloniaUI.{version}.zip` |
| MewUI | `ZenHanConverter.MewUI.exe` | `ZenHanConverter.MewUI.{version}.zip` |
| WinForms | `ZenHanConverter.WinForms.exe` | `ZenHanConverter.WinForms.{version}.zip` |
| WinUI3 | `ZenHanConverter.WinUI3.exe` | AOT: `ZenHanConverter.WinUI3.{version}.zip` / Single: `ZenHanConverter.WinUI3.Single.{version}.zip` |

- AvaloniaUI / MewUI は Native AOT、WinForms は単一ファイル、WinUI3 は AOT / Single の2形態とする。
- 配布物はリリース実行で作成し、exe と設定ファイルの往復を検査する。
- SBOM は CycloneDXで作成し、リリースへ添付する。

## 4. リポジトリの設定

- `main`の ruleset は直接 pushを禁止し、`ci`を必須チェック、Merge commitだけを許可する。
- `release` Environmentには Required reviewersを設定する。
- 版のタグは Tag rulesetで更新と削除を禁止する。
- 長期の公開キーはリポジトリへ埋め込まない。

## 5. 復旧

| 失敗 | 復旧 |
| --- | --- |
| 版・タグ・CHANGELOGの検証 | 原因を直してリリース実行をやり直す |
| 配布物の作成・検証 | 配布物を作り直し、公開しない |
| 公開 | 未公開の成果物だけを再実行し、公開済みの版は省略する |
| タグ | 公開済みの版へタグだけを作る |
| `dev`の追随 | 公開済みのコミットへ手動で fast-forwardする |

## 関連ドキュメント

- リリースの汎用原則 … [`.github/standards/release.md`](standards/release.md)
- バージョンとブランチ … [`コミット規約.md`](コミット規約.md)
- 配布物の検証 … [`検証手順.md`](検証手順.md)
- ビルド設定 … [`ビルド設定規約.md`](ビルド設定規約.md)
