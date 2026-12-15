# 進捗は Write-Host で出す（ワークフローのログで読むためのもので、パイプラインへ返す値ではない）。
[Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSAvoidUsingWriteHost', '', Justification = 'CI のログへ進捗を出すため、パイプラインへ返さず Write-Host を使う')]
<#
.SYNOPSIS
CI のランナーへ Windows App Runtime を導入する。

.DESCRIPTION
WinUI 3 版は Windows App Runtime へフレームワーク依存で動く（WinUI 3 版のプロジェクトの
`WindowsAppSDKSelfContained=false`）ため、テストと配布物の起動検証にはランナーへランタイムが要る。
ランナーのイメージには 1.6 / 1.8 しか無く、本アプリが使う版が無いため、公式のインストーラーで導入する。
規則は `.github/検証規約.md` §17。

**アプリ自身も起動時に確認して導入する**（`EsUtil.Ui.WinUI3.Interop` の `Bootstrapping.WindowsAppRuntimeBootstrap`。
無ければ利用者へ案内する）。 CI でここで導入するのは、テスト（アプリを起動しない）にランタイムが要ることと、
配布物の起動検証で案内 UI を出さずに済ませるためである。

導入する版は `Directory.Packages.props` の `Microsoft.WindowsAppSDK` の版から導く（`2.7.2` なら `2.7`）。
**要求版以上が既に入っていれば導入しません**（2.x は名前を共有し、2.7 のランタイムで 2.6 向けの AOT 版が
起動できることを実測で確認している）。 **インストーラーは版を明示した URL から取得します**
（`.../<系列>/latest/...` は、ある時点で別の系列のインストーラーを返すことがあった。 実測 2026-12-13:
`2.6/latest` を実行したランナーへ 2.7.0.0 が入った）。

.PARAMETER RepoRoot
リポジトリのルート。 既定は本スクリプトの 1 つ上の階層。

.EXAMPLE
pwsh -NoProfile -File .github/scripts/installWindowsAppRuntime.ps1
#>
[CmdletBinding()]
param(
    [string]$RepoRoot
)

$ErrorActionPreference = 'Stop'

if (-not $RepoRoot) { $RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path }

$propsPath = Join-Path $RepoRoot 'Directory.Packages.props'
if (-not (Test-Path -LiteralPath $propsPath)) { throw "パッケージの版の所有ファイルがありません: $propsPath" }

[xml]$props = Get-Content -LiteralPath $propsPath -Raw
$sdkVersion = (@($props.Project.ItemGroup.PackageVersion) |
    Where-Object { $_.Include -eq 'Microsoft.WindowsAppSDK' } |
    Select-Object -First 1).Version
if (-not $sdkVersion) { throw "Microsoft.WindowsAppSDK の版がありません: $propsPath" }

$majorMinor = ($sdkVersion -split '\.')[0..1] -join '.'
$major = ($majorMinor -split '\.')[0]
$versionParts = @(($sdkVersion -split '\.') + @('0', '0', '0'))[0..3]
$required = [version]($versionParts -join '.')

# パッケージ名は 1.x が `Microsoft.WindowsAppRuntime.<major>.<minor>`、2.x が `Microsoft.WindowsAppRuntime.<major>` である
# （実測 2026-11-07: `Microsoft.WindowsAppRuntime.2.6*` では 2.6 を検出できない）。
# 要求版以上なら足りる（2.x は名前を共有し、2.7 のランタイムで 2.6 向けの AOT 版が起動できることを実測で確認している）。
function Get-AllRuntimePackages {
    $packages = @(Get-AppxPackage -Name 'Microsoft.WindowsAppRuntime.*')
    if ($packages.Count -eq 0) {
        # 現在のユーザーに登録が無い場合（別のユーザー向けにだけ入っている場合）も見る
        $packages = @(Get-AppxPackage -Name 'Microsoft.WindowsAppRuntime.*' -AllUsers -ErrorAction SilentlyContinue)
    }

    return $packages
}

function Get-InstalledRuntimeVersions {
    return @(Get-AllRuntimePackages | Where-Object {
            $_.Name -eq "Microsoft.WindowsAppRuntime.$majorMinor" -or $_.Name -eq "Microsoft.WindowsAppRuntime.$major"
        } | Where-Object { $_.Version -ge $required } | ForEach-Object { $_.Version })
}

function Show-InstalledRuntimes([string]$label) {
    $all = @(Get-AllRuntimePackages)
    $list = if ($all.Count -eq 0) { '（なし）' } else { ($all | ForEach-Object { "$($_.Name) $($_.Version)" } | Sort-Object -Unique) -join ', ' }
    Write-Host "$label : $list"
}

$versions = @(Get-InstalledRuntimeVersions)
if ($versions.Count -gt 0) {
    Write-Host "Windows App Runtime $majorMinor 系の $required 以上が導入済みです（導入しません）"
    ($versions | Sort-Object -Unique | ForEach-Object { "Microsoft.WindowsAppRuntime.$major $($_)" }) | Write-Host
    return
}

Show-InstalledRuntimes '導入前の Windows App Runtime'

$installer = Join-Path ([IO.Path]::GetTempPath()) "windowsappruntimeinstall-$([guid]::NewGuid().ToString('N')).exe"
$uri = "https://aka.ms/windowsappsdk/$majorMinor/$sdkVersion/windowsappruntimeinstall-x64.exe"
Write-Host "Windows App Runtime $majorMinor 系を導入します: $uri"
Invoke-WebRequest $uri -OutFile $installer
try {
    # `--force` は WindowsAppSDK のプロセスを止めて MSIX を更新する（プロセスが残っていても失敗させない）
    & $installer --quiet --force
    Write-Host "インストーラーの終了コード: $LASTEXITCODE"
    if ($LASTEXITCODE -ne 0) { throw "Windows App Runtime の導入に失敗しました（exit $LASTEXITCODE）" }
}
finally {
    Remove-Item $installer -Force -ErrorAction SilentlyContinue
}

Show-InstalledRuntimes '導入後の Windows App Runtime'

# 導入されたことを確かめる（系列が一致し、要求版以上であること）。
$versions = @(Get-InstalledRuntimeVersions)
if ($versions.Count -eq 0) {
    throw "Windows App Runtime $majorMinor 系の $required 以上を導入できませんでした"
}
($versions | Sort-Object -Unique | ForEach-Object { "Microsoft.WindowsAppRuntime.$major $($_)" }) | Write-Host
