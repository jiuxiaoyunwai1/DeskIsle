#Requires -Version 5.1
<#
.SYNOPSIS
    构建 桌屿 · DeskIsle for Windows（WPF / .NET 8）。

.DESCRIPTION
    1. 运行核心模型单元测试（除非指定 -SkipTests）。
    2. 发布自包含、单文件 win-x64 可执行文件到 dist\DeskIsle\DeskIsle.exe。
       发布产物不需要本机安装 .NET 运行时。

    脚本优先使用仓库内 tools\dotnet 的本地 .NET 8 SDK；找不到时回退到 PATH 中的 dotnet。
#>
param(
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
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

if (-not $SkipTests) {
    Write-Host '==> 核心单元测试'
    & $dotnet run --project 'DeskIsleWin.Tests\DeskIsleWin.Tests.csproj' -c Release -nologo -v quiet
    if ($LASTEXITCODE -ne 0) {
        Write-Host '单元测试失败，停止构建。' -ForegroundColor Red
        exit $LASTEXITCODE
    }
}

Write-Host '==> 发布自包含单文件 exe'
$dist = Join-Path $root 'dist\DeskIsle'
if (Test-Path $dist) {
    Remove-Item -Recurse -Force $dist
}

& $dotnet publish 'DeskIsleWin\DeskIsleWin.csproj' `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none -p:DebugSymbols=false `
    -nologo -v minimal -o $dist

if ($LASTEXITCODE -ne 0) {
    Write-Host '发布失败。' -ForegroundColor Red
    exit $LASTEXITCODE
}

$exe = Join-Path $dist 'DeskIsle.exe'
if (-not (Test-Path $exe)) {
    Write-Host '发布完成但没有找到 DeskIsle.exe。' -ForegroundColor Red
    exit 1
}

Write-Host ''
Write-Host ('构建完成：' + $exe)
Write-Host ('大小：{0:N1} MB' -f ((Get-Item $exe).Length / 1MB))
