# 開発者向け情報（ビルド・テスト・CI）

本ドキュメントは ZenHanConverter（リポジトリ名は `ZenHanConverter`）を**ビルド・テストする開発者**向けの情報です。
アプリの利用方法は [`../README.md`](../README.md)、各 UI の利用仕様は `../src/App.<UI>/README.md`（例: `../src/App.MewUI/README.md`）を参照してください。

- リリース手順は [`リリース規約.md`](リリース規約.md)、他のリポジトリへの流用方法は [`REUSING.md`](REUSING.md) に分離しています。

## リポジトリ構成

```text
.
├── Directory.Build.props           # 共通プロパティ（LangVersion / Nullable / ImplicitUsings / リリースバージョン）
├── global.json                     # .NET SDK のバージョンとテスト ランナー（ワークフローでは指定しない）
├── ZenHanConverter.slnx
├── .github/
│   ├── CONTRIBUTING.md            # 本ドキュメント（開発者向け）
│   ├── リリース規約.md                 # リリース手順
│   ├── REUSING.md                 # 他のリポジトリへの流用方法
│   ├── release-config.json        # リリース設定（UI 定義・ソリューション・ブランチ等の単一ソース）
│   ├── dependabot.yml             # GitHub Actions / NuGet の更新 PR
│   ├── actions/read-config/       # release-config.json を読む共通アクション
│   ├── rulesets/tag-version.json  # Tag ruleset の定義（Settings へインポートする）
│   ├── workflows/build.yml        # push / PR でビルド・テスト（配布物は作らない）
│   ├── workflows/publish.yml      # 全 UI の publish（release から呼ばれる共通ワークフロー）
│   ├── workflows/release.yml      # 手動実行で検証・publish・タグ・Release 作成
│   ├── verify/                    # 合否を出すスクリプト（verify.ps1 が唯一の入口。 verifyDocs / verifyPublish / verifyInfoStyle / VerifyCommon / verify-release-version / markdownlint.json）
│   └── scripts/                   # 状態を作る操作（version.ps1（バージョン規則） / set-version.ps1 / show-current-versions.ps1 / updateLocks.ps1 / generateSbom.ps1 / installWindowsAppRuntime.ps1）
├── buildScript/             # 配布物を作る手順（リポジトリルートを基準に動作する）
│   ├── clean_intermediates.ps1     # 中間ファイル（bin / obj）をすべて削除する
│   ├── publish_ui.bat              # 発行の共通手順（UI ごとのスクリプトから呼ぶ）
│   ├── publish_All.bat             # 中間ファイルを削除してから、4 UI の発行を順に実行する
│   ├── publish_MewUI.bat           # MewUI 版（Native AOT）
│   ├── publish_WinUI3.bat          # WinUI 3 版（Native AOT + ネイティブ DLL + XAML リソース）
│   ├── publish_AvaloniaUI.bat      # Avalonia UI 版（Native AOT + ネイティブ DLL）
│   ├── publish_WinForms.bat        # WinForms 版（自己完結・単一 exe）
│   └── BannedSymbols.txt           # 使用を禁止する API の一覧（アナライザーが読む）
├── src/
│   ├── App.MewUI/           # MewUI アプリ本体（MewUI 依存）
│   │   ├── README.md / docs/SPEC_ExtFunc.md / docs/SPEC_System.md
│   ├── App.WinUI3/          # WinUI 3 アプリ本体（WinUI 3 依存）
│   │   ├── README.md / docs/SPEC_ExtFunc.md / docs/SPEC_System.md
│   ├── App.AvaloniaUI/      # Avalonia UI アプリ本体（Avalonia UI 依存）
│   │   ├── README.md / docs/SPEC_ExtFunc.md / docs/SPEC_System.md
│   ├── App.WinForms/        # WinForms アプリ本体（Windows Forms 依存）
│   │   ├── README.md / docs/SPEC_ExtFunc.md / docs/SPEC_System.md
│   ├── App.Core/            # 共有コア（設定モデル・変換設定の EsUtil への写像・カテゴリ定義・Win32 API・アイコン。UI 非依存）
│   │   ├── README.md / docs/SPEC_ExtFunc.md / docs/SPEC_System.md
│   └── App.Core.Presentation/   # 共有プレゼンテーション層（設定画面の ViewModel。UI 非依存）
│       ├── README.md / docs/SPEC_ExtFunc.md / docs/SPEC_System.md
└── test/                    # 単体テスト（xUnit v3 の 4 系 / Microsoft Testing Platform）
    ├── App.MewUI/           # App.MewUI のテスト
    ├── App.WinUI3/          # App.WinUI3 のテスト
    ├── App.AvaloniaUI/      # App.AvaloniaUI のテスト
    ├── App.WinForms/        # App.WinForms のテスト
    ├── App.Core/            # App.Core のテスト（UI フレームワーク非依存）
    └── App.Core.Presentation/   # App.Core.Presentation のテスト（UI フレームワーク非依存。ホーム画面と設定画面の共有 ViewModel）
```

## プロジェクト

| プロジェクト | 説明 |
| --- | --- |
| `src/App.Core` | 設定モデル・変換設定の EsUtil への写像・変換カテゴリ定義・表示領域の補正・アイコンデータ（`CharConverter`, `ConvertConfig`, `SegmentDefinitions`, `ScreenVisibleArea`, `FluentIconData` など）。UI フレームワークに依存しない。変換エンジン・置換ルール・正規表現タイムアウト・変換ペア・Win32 実装は EsUtil が単一所有する。 |
| `src/App.Core.Presentation` | 4 つの UI が共有する設定画面の ViewModel（`SettingsViewModel`, `ZenHanConvertItem`, `SegmentOption`, `ReplacePairItem`, `PresetEditDialogViewModel`）。UI フレームワークに依存しない。 |
| `src/App.MewUI` | MewUI アプリ本体。クリップボード監視・ホーム/設定画面。 |
| `src/App.WinUI3` | WinUI 3 アプリ本体。同上。 |
| `src/App.AvaloniaUI` | Avalonia UI アプリ本体。同上。 |
| `src/App.WinForms` | Windows Forms アプリ本体。同上。 |
| `test/App.Core` | `src/App.Core` の単体テスト。ソースファイル 1 つにつき `{対象ソースファイル名}Tests.cs` を作成する。 |
| `src/App.MewUI/uitests` | `src/App.MewUI` の手動確認項目（`SPEC_ManualTest.md`）。UIUnitTestプロジェクトはまだ持たない。 |
| `src/App.WinUI3/uitests` | `src/App.WinUI3` の手動確認項目（`SPEC_ManualTest.md`）。UIUnitTestプロジェクトはまだ持たない。 |
| `src/App.AvaloniaUI/uitests` | `src/App.AvaloniaUI` の手動確認項目（`SPEC_ManualTest.md`）。UIUnitTestプロジェクトはまだ持たない。 |
| `src/App.WinForms/uitests` | `src/App.WinForms` の手動確認項目（`SPEC_ManualTest.md`）。UIUnitTestプロジェクトはまだ持たない。 |
| `test/App.Core.Presentation` | `src/App.Core.Presentation` の単体テスト。 |

## ビルド

```powershell
dotnet build ZenHanConverter.slnx
```

### 名前空間と using

- 名前空間のルートは `EsUtil` 配下の製品名フォルダーです（例: `AppSetting` は `EsUtil.ZenHanConverter.App.Core.Models` にあります）。
- アセンブリ名・exe 名・設定ファイルの保存先（`%LOCALAPPDATA%\ZenHanConverter`）は `ZenHanConverter` のままです（**リポジトリ名 `ZenHanConverter` とは別**。 利用者の設定と配布物の互換性を保つため）。
- 暗黙の global using（`ImplicitUsings`）は無効です。各ソースファイルが使用する名前空間を `using` で明示し、プロジェクト共通の `GlobalUsings.cs` は置きません。

### 依存パッケージ

**版は [`Directory.Packages.props`](../Directory.Packages.props) が単一所有し、固定の版で指定します**（範囲・浮動版は書きません。 `packages.lock.json` で復元結果を固定します）。 規則の所有者は [`ビルド設定規約.md`](ビルド設定規約.md) §1「パッケージの版と復元」です。

- EsUtil のパッケージ（`EsUtil.Feature.ZenHan.Core` / `EsUtil.Feature.StyledText.Core` / `EsUtil.Platform.Core` / `EsUtil.Feature.ColumnPacking.Core` / `EsUtil.Ui.WinUI3.ColumnPacking`）は nuget.org の公開版を参照します（版は `Directory.Build.props` の `EsUtilVersion`）。
  **未公開の版を参照すると CI は復元に失敗します。** 未公開の版を試すときは、その環境でだけ取得元を足します（[`NuGet.config`](../NuGet.config) は `nuget.org` だけを指定します）。
- 版を上げるときは `Directory.Packages.props` を直し、`dotnet restore` で `packages.lock.json` を更新して一緒にコミットします。 更新の有無は `dotnet list ZenHanConverter.slnx package --outdated` で確認できます（プレリリースも見る場合は `--include-prerelease`）。
- **推移依存（`SkiaSharp` など）は親パッケージが指定する範囲の最小版が選ばれます。** 直接参照で強制すると
  （例: Avalonia 12 に対する `SkiaSharp` 4 系・`HarfBuzzSharp` 14 系）描画や Native AOT が壊れる恐れがあるため、更新しません。
- テストは **xunit.v3 4 系**（Microsoft.Testing.Platform）を使用します。VSTest 専用の `Microsoft.NET.Test.Sdk` / `xunit.runner.visualstudio` / `coverlet.collector` は参照しません。
- .NET SDK のバージョンとテスト ランナーはリポジトリルートの `global.json` が単一所有します（ワークフローへ `dotnet-version` を書きません）。
  - **.NET SDK は `global.json` が単一所有します**（ランナー イメージに .NET 11 SDK が含まれないため、CI は `actions/setup-dotnet` で導入します）。
    イメージの SDK は `C:\Program Files\dotnet` に入り PATH も通っているため、そのまま `dotnet` を実行できます。
    `global.json` は `rollForward: latestFeature` のため、同じ 11.0 系のより新しい機能帯の SDK がイメージにあれば要件を満たします。
  - キャッシュは NuGet の復元のみを対象にします（最も時間を使う工程）。**`build.yml` は共通の 1 つ**（全 13 プロジェクトをビルドするため約 1.9GB が必要）、
    **`publish.yml` は UI ごと**（4 ジョブが同時に走るため共通キャッシュを 4 重に復元すると競合し、不要な分まで復元することになる。MewUI は約 50MB、Avalonia UI は約 1.2GB）です。
  - 参考実測（`build.yml`）: 内訳は NuGet キャッシュの復元 約 41 秒 / ビルド 45 秒 / テスト・その他 30 秒です。
    **支配的なのは NuGet キャッシュの復元**で、`Avalonia.Skia` が Linux / WebAssembly のネイティブ アセット（約 480MB）を
    無条件に要求するため、build.yml ではこれ以上減らせません（`publish.yml` は UI ごとの分割で対応済み）。
- リリースバージョン（`<Version>`）は `Directory.Build.props` が単一所有します。自動インクリメントは行わず、リリース時にワークフローが設定します（詳細は [`リリース規約.md`](リリース規約.md)）。
- 復元結果は `project.assets.json`（`obj/` 配下）に記録されます。固定したい場合は `obj/` を削除するか `dotnet restore --force-evaluate` を実行します。

## テスト

UnitTest は UI を起動せずに全ビルドで実行します。UIUnitTest は `-UiTests`でUI変更時・影響確認時・リリース前に実行します。SPEC_ManualTest.md は **AI モデルによる実施を基本**とし（画面キャプチャとキー・ポインターの自動入力で実施する）、AI では実施できない項目は人が実施する場合があります。 AI へ指示されたとき（または人が実施する場合）だけ実施します。

```powershell
# ソリューション全体（UnitTest を既定で実行）
dotnet test --solution ZenHanConverter.slnx

# UIUnitTest（UI の変更時・影響確認時・リリース前）
pwsh -NoProfile -File .github/verify/verify.ps1 -UiTests

# 個別に実行する場合（プロジェクトは --project で指定する）
dotnet test --project test\App.Core\App.Core.Tests.csproj
dotnet test --project test\App.Core.Presentation\App.Core.Presentation.Tests.csproj
dotnet test --project test\App.MewUI\App.MewUI.Tests.csproj
dotnet test --project test\App.WinUI3\App.WinUI3.Tests.csproj
dotnet test --project test\App.AvaloniaUI\App.AvaloniaUI.Tests.csproj
dotnet test --project test\App.WinForms\App.WinForms.Tests.csproj
```

**対象の指定には `--solution` / `--project` を使ってください。** xunit.v3 4 系は Microsoft.Testing.Platform（MTP）で
実行され、位置引数（`dotnet test ZenHanConverter.slnx`）はテスト アプリへの引数として扱われて
**0 件・終了コード 5** になります（実行基盤の指定は `global.json` の `test.runner` が単一所有します）。

**WinUI 3 を参照するテスト（`src/App.WinUI3/uitests`）から WinRT（Windows App SDK）を起動しないでください。**
UI 型の実処理（`DispatcherQueue.GetForCurrentThread()` など）は Windows App SDK の初期化を伴い、`CoreMessagingXP.dll` を
読み込みます。UI を持たない CI（非対話セッション）ではこれが**出力を出さないまま停止**します（Windows App Runtime が
インストール済みのローカルでは再現しません）。UI スレッドへの依存は UI 層（`DependencyInjectionExtensions` が生成する
`IUiDispatcher`）からコンストラクターで受け取り、ViewModel 側で静的に取得しないでください。

**`src/App.WinUI3` は Windows App Runtime を同梱しません**（`WindowsAppSDKSelfContained=false`）。代わりに
アセンブリの自動初期化を止め（`WindowsAppSdkBootstrapInitialize=false`）、`Program.Main` が
`EsUtil.Ui.WinUI3.Interop` の `WindowsAppRuntimeBootstrap` で有無の確認と導入を行います。自動初期化を
有効にすると、このアセンブリを読み込むテストが Windows App Runtime の無い CI で導入ダイアログ待ちのまま
停止します。テスト用プロジェクト側は `WindowsAppSdkAutoInitialize=false` で自動初期化を無効にしています。

`test/App.Core` は `src/App.Core` のみを参照し、UI フレームワークに依存しないことを保証します。  
`test/App.Core.Presentation` は `src/App.Core.Presentation` のみを参照し、同じく UI フレームワークに依存しないことを保証します。  
設定ファイルを書き込むテストは、実ユーザーの `%LOCALAPPDATA%` 配下を汚さないよう
自動保存先を一時ディレクトリへ差し替えます。

## 実行

```powershell
# MewUI 版
dotnet run --project src/App.MewUI/App.MewUI.csproj

# WinUI 3 版
dotnet run --project src/App.WinUI3/App.WinUI3.csproj

# Avalonia UI 版
dotnet run --project src/App.AvaloniaUI/App.AvaloniaUI.csproj

# WinForms 版
dotnet run --project src/App.WinForms/App.WinForms.csproj
```

### 配布用ビルド

スクリプトは `buildScript/`（配布物を作る）と `.github/verify/`（合否を出す）と `.github/scripts/`（状態を作る操作）に置いてあります。**カレントディレクトリに関係なく**リポジトリルートを基準に動作します。

| スクリプト（`buildScript/` 配下） | 対象 | 方式 | 出力先 | 出力物 |
| --- | --- | --- | --- | --- |
| `publish_All.bat` | 4 UI | 最初に中間ファイル（`bin` / `obj`）をすべて削除し、個別スクリプトを順に実行 | 各 UI の出力先 | 各 UI の配布物 |
| `publish_MewUI.bat` | MewUI 版 | Native AOT（`aot`） | `publish\mewui-<RID>-aot\` | exe 1 個 |
| `publish_WinUI3.bat` | WinUI 3 版 | Native AOT（`aot`） | `publish\winui3-<RID>-aot\` | exe 1 個 + ネイティブ DLL 3 個 + XAML リソース |
| `publish_AvaloniaUI.bat` | Avalonia UI 版 | Native AOT（`aot`） | `publish\avaloniaui-<RID>-aot\` | exe 1 個 + ネイティブ DLL |
| `publish_WinForms.bat` | WinForms 版 | 自己完結＋単一ファイル（`single`） | `publish\winforms-<RID>-single\` | exe 1 個 |

- 第 1 引数に RID を渡すと対象を変更できます（既定: `win-x64`）。 `publish_All.bat` にも同じ RID を渡し、4 UI を順に発行します。
- `publish_All.bat` は実行の最初に全プロジェクトの中間ファイル（`bin` / `obj`）を削除します（`buildScript/clean_intermediates.ps1`）。 各 `publish_<UI>.bat` のビルドと VS Code のデバッグ実行（`.vscode/launch.json` の `preLaunchTask`）は増分ビルド（`dotnet publish` / `dotnet build` の既定）で行います。
- 中間ファイルだけを削除したい場合は `pwsh -NoProfile -File buildScript\clean_intermediates.ps1` を実行するか、`.vscode/launch.json` の先頭にある「クリーン: 中間ファイルをすべて削除」を実行します。
- MewUI 版は Native AOT のため完全な単一バイナリです。
- WinUI 3 版は発行時に Windows App SDK の未使用ペイロード（AI / ML / Search / Widgets / WebView2 / `UniversalBGTask.dll`、`WebView2Loader.dll` を含む）を自動除外します（削減量は `.github/verify/verifyPublish.ps1` が実測して表示します。詳細は `src/App.WinUI3/docs/SPEC_System.md`）。
- WinUI 3 版は Native AOT で発行します（Windows App Runtime は同梱しないため、exe 単体ではなくフォルダー単位で配布します。詳細は `src/App.WinUI3/docs/SPEC_System.md`）。
- Avalonia UI 版は Native AOT ですが、描画に使う SkiaSharp のネイティブ DLL を exe へ同梱できないため、**exe 単体ではなくフォルダー単位で配布**します（`libSkiaSharp.dll` / `av_libglesv2.dll` / `libHarfBuzzSharp.dll` を同じフォルダーに置きます。詳細は `src/App.AvaloniaUI/docs/SPEC_System.md`）。
- WinForms 版は Native AOT に対応せず、トリミングもサポートされないため（`NETSDK1175`）、単一ファイル化のみを行います（詳細は `src/App.WinForms/docs/SPEC_System.md`）。
- WinUI 3 版の exe 名は `ZenHanConverter.WinUI3.exe`、WinForms 版は `ZenHanConverter.WinForms.exe` です（アセンブリ名は `<製品名>.<UI名>` で、プロジェクト名 `App.WinUI3` とは一致しません。 名前空間は `EsUtil.ZenHanConverter.App.WinUI3` のままです）。
- ここでの出力は展開済みの状態です。**Release に添付する配布物はすべて zip**（`release-config.json` の `uis[].zip`。`release.yml` が publish 後に zip 化）です。

### Release ビルドと実行

発行（publish）を行わず、Release 構成のビルドと実行だけを行うスクリプトです。AOT・単一ファイル化を伴わないため短時間で確認できます。

| スクリプト（`buildScript/` 配下） | 対象 | 出力先 |
| --- | --- | --- |
| `publish_MewUI.bat` | MewUI 版 | `src\App.MewUI\bin\Release\net11.0-windows10.0.17763.0\` |
| `publish_WinUI3.bat` | WinUI 3 版 | `src\App.WinUI3\bin\Release\net11.0-windows10.0.19041.0\win-x64\` |
| `publish_AvaloniaUI.bat` | Avalonia UI 版 | `src\App.AvaloniaUI\bin\Release\net11.0-windows10.0.17763.0\` |
| `publish_WinForms.bat` | WinForms 版 | `src\App.WinForms\bin\Release\net11.0-windows10.0.17763.0\` |

- 生成物はフレームワーク依存のため、実行には .NET 11 ランタイムが必要です。
  - ただし **WinUI 3 版は .NET ランタイムが自己完結**（`SelfContained`）です。 Windows App Runtime は同梱せず、
    起動時に有無を確認して無ければ導入します（実行には出力フォルダーごと必要です）。
- 配布用の exe が必要な場合は `buildScript/publish_<UI>.bat` を使用してください（発行の手順は `buildScript/publish_ui.bat` が単一所有します）。

## CI（ビルドとテスト）

[`workflows/build.yml`](workflows/build.yml) が、`main` / `dev` / `release/**` への push、`main` 向け Pull Request、手動実行のたびに次を実行します（`windows-latest`）。

1. 復元（`dotnet restore <solutionFile> -p:RestoreLockedMode=true`）
2. 検証（`pwsh -NoProfile -File .github/verify/verify.ps1 -Solution <solutionFile> -Configuration Release -NoRestore`）
   - ビルド（0 警告 / 0 エラー）、テスト全件、NuGet の健全性、文書とコードの走査（合計 36 項目）
   - 配布物の作成は行いません（リリースの `publish.yml` が担当します）

- 対象のソリューション ファイルは `release-config.json` の `solutionFile` が単一所有します（ワークフローには書きません）。
- **`dev` への push でも実行します**（**開発〜dry-run までの確認は `dev` で行う**ため）。 **`main` へは PR でのみ**反映します（ruleset `Protect main` が直接 push を拒否し、`build` の成功をマージ条件にします）。 **公開（release）は `main` からのみ**です。
- **配布物は作成しません。** publish（Native AOT を含む重い処理）は、手動実行の [`workflows/release.yml`](workflows/release.yml) が
  [`workflows/publish.yml`](workflows/publish.yml) を通じて**リリース時に 1 度だけ**行います。
- GitHub Release への**登録は行いません**。

この実行結果はリリースの**前提（ゲート）**です。`release.yml` は、リリース対象コミットに対する `build.yml` の成功実行が存在することを確認してから Release を作成します（[`リリース規約.md`](リリース規約.md) を参照）。
`README.md` 先頭の build バッジはこのワークフローの状態を表示します。

### ワークフローの分担

| ワークフロー | 実行契機 | 責務 |
| --- | --- | --- |
| [`workflows/publish.yml`](workflows/publish.yml) | `workflow_call`（`release.yml` からのみ） | 全 UI の publish と保管。**UI の定義と publish 手順の単一実装** |
| [`workflows/build.yml`](workflows/build.yml) | `main` / `dev` / `release/**` への push、`main` 向け PR、手動 | ビルドとテスト（リリースのゲート。 **PR では必須チェック `build`**） |
| [`workflows/release.yml`](workflows/release.yml) | 手動のみ | リリース（検証 → 全 UI の publish → バージョンコミット → タグ + Release 作成） |

UI を追加・変更する場合は、**`release-config.json` の `uis` を編集するだけ**です（ワークフローの変更は不要）。

publish と同等の条件（クリーンな状態）で事前確認する場合:

```powershell
git clean -xdf -- src test
dotnet restore ZenHanConverter.slnx
dotnet build ZenHanConverter.slnx -c Release --no-restore
dotnet test --solution ZenHanConverter.slnx -c Release --no-build
```
