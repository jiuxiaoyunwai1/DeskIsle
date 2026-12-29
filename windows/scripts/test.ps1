#Requires -Version 5.1
<#
.SYNOPSIS
    运行桌面版全部自动化验证：核心单元测试 + 界面自检。

.DESCRIPTION
    界面自检（--check-ui）会在一个独立的临时配置上启动应用，驱动分页、启动应用、
    尺寸/配色、管理窗口、重命名/删除对话框、应用选择器、显示/隐藏、锁定与配置持久化，
    并把自身窗口渲染为 PNG（RenderTargetBitmap）。它不截屏、不需要辅助功能权限、
    不会最小化或激活其它窗口，适合在有交互桌面的 Windows 会话中运行。

    结果写入 test-output\selfcheck\report.txt，截图写入同目录。
#>
param(
    [switch]$SkipUnit
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
Set-Location $root

$localDotnet = Join-Path $root 'tools\dotnet\dotnet.exe'
if (Test-Path $localDotnet) {
    $dotnet = $localDotnet
    $env:DOTNET_ROOT = Join-Path $root 'tools\dotnet'
}
else {
    $dotnet = 'dotnet'
}

$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'

if (-not $SkipUnit) {
    Write-Host '==> 核心单元测试'
    & $dotnet run --project 'DeskIsleWin.Tests\DeskIsleWin.Tests.csproj' -c Release -nologo -v quiet
    if ($LASTEXITCODE -ne 0) {
        Write-Host '单元测试失败。' -ForegroundColor Red
        exit $LASTEXITCODE
    }
}

Write-Host '==> 构建界面程序与启动探针'
& $dotnet build 'DeskIsleWin\DeskIsleWin.csproj' -c Release -nologo -v quiet
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& $dotnet build 'tools\LaunchProbe\LaunchProbe.csproj' -c Release -nologo -v quiet
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$out = Join-Path $root 'test-output\selfcheck'
if (Test-Path $out) {
    Remove-Item -Recurse -Force $out
}
New-Item -ItemType Directory -Force -Path $out | Out-Null

# 使用发布版 exe（如果存在），否则使用刚构建的 Release 版。
$published = Join-Path $root 'dist\DeskIsle\DeskIsle.exe'
$debugExe = Join-Path $root 'DeskIsleWin\bin\Release\net8.0-windows\DeskIsle.exe'
$exe = if (Test-Path $published) { $published } else { $debugExe }

$env:DESKISLE_PROBE = Join-Path $root 'tools\LaunchProbe\bin\Release\net8.0\LaunchProbe.exe'
$env:DESKISLE_PROBE_MARKER = Join-Path $out 'launched.txt'

Write-Host '==> 界面自检（--check-ui）'
Write-Host ("    可执行文件：" + $exe)
$argLine = '--check-ui --out "' + $out + '"'
$process = Start-Process -FilePath $exe -ArgumentList $argLine -PassThru -WorkingDirectory $root
if (-not $process.WaitForExit(180000)) {
    Write-Host '界面自检超时，终止进程。' -ForegroundColor Red
    try { $process.Kill() } catch { }
    exit 1
}

$report = Join-Path $out 'report.txt'
if (Test-Path $report) {
    Get-Content $report -Encoding UTF8 | Select-Object -Last 4 | ForEach-Object { Write-Host $_ }
    Write-Host ("报告：" + $report)
}
else {
    Write-Host '没有生成 report.txt。' -ForegroundColor Red
}

exit $process.ExitCode
