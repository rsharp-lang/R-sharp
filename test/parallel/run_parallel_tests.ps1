# ============================================================
# R# IPC 并行计算回归测试运行器（PowerShell）
#
# 该脚本按 SKILL.md 的要求，把工作目录切换到 R# 运行时目录后再执行脚本，
# 并为每个用例设置超时（R#.exe 没有内置超时机制）。
#
# 用法：
#   powershell -ExecutionPolicy Bypass -File run_parallel_tests.ps1 [-Filter basic] [-TimeoutSec 1800]
# ============================================================

param(
    [string]$Filter = "",
    [string]$RscriptHome = "",
    [int]$TimeoutSec = 1800
)

$ErrorActionPreference = "Continue"

$here = Split-Path -Parent $MyInvocation.MyCommand.Path

if ([string]::IsNullOrEmpty($RscriptHome)) {
    $RscriptHome = Join-Path $here "..\..\App\net10.0"
}

if (-not (Test-Path $RscriptHome)) {
    Write-Host "[ERROR] R# runtime directory is not found: $RscriptHome" -ForegroundColor Red
    Write-Host "        please run: dotnet build `"G:\GCModeller\src\R-sharp\R_system.NET5.slnx`" -c Rsharp_app_release -p:Platform=x64"
    exit 2
}

$runtime = (Resolve-Path $RscriptHome).Path
$exe = Join-Path $runtime "R#.exe"

if (-not (Test-Path $exe)) {
    Write-Host "[ERROR] R#.exe is not found in the runtime directory: $runtime" -ForegroundColor Red
    exit 2
}

$tests = Get-ChildItem -Path $here -Filter "*_test.R" | Sort-Object Name

if (-not [string]::IsNullOrEmpty($Filter)) {
    $tests = $tests | Where-Object { $_.Name -like "*$Filter*" }
}

if ($tests.Count -eq 0) {
    Write-Host "[ERROR] no test script is matched in: $here" -ForegroundColor Red
    exit 2
}

Write-Host "runtime : $runtime"
Write-Host "tests   : $($tests.Count)"
Write-Host ""

$passed = New-Object System.Collections.ArrayList
$failed = New-Object System.Collections.ArrayList

foreach ($test in $tests) {
    $name = $test.BaseName
    $log = Join-Path $here ("_run_$name.log")
    $err = "$log.err"

    Write-Host "==== $($test.Name) ===="

    if (Test-Path $log) {
        Remove-Item -Path $log -Force -ErrorAction SilentlyContinue
    }

    if (Test-Path $err) {
        Remove-Item -Path $err -Force -ErrorAction SilentlyContinue
    }

    # 判定依据是 DebugAudit 的结构化报告，先删除上一次运行留下的报告
    $reportName = ($name -replace "_test$", "") + "_report.json"
    $reportPath = Join-Path (Join-Path $here "reports") $reportName

    if (Test-Path $reportPath) {
        Remove-Item -Path $reportPath -Force -ErrorAction SilentlyContinue
    }

    $proc = $null

    try {
        $proc = Start-Process -FilePath $exe `
            -ArgumentList @("`"$($test.FullName)`"", "--debug=none") `
            -WorkingDirectory $runtime `
            -NoNewWindow -PassThru `
            -RedirectStandardOutput $log -RedirectStandardError $err
    } catch {
        Write-Host "[FAIL] unable to start R#: $($_.Exception.Message)" -ForegroundColor Red
        $failed.Add($name) | Out-Null
        continue
    }

    if ($null -eq $proc) {
        Write-Host "[FAIL] unable to start R#: the process object is nothing" -ForegroundColor Red
        $failed.Add($name) | Out-Null
        continue
    }

    $finished = $proc.WaitForExit($TimeoutSec * 1000)

    if (-not $finished) {
        try {
            $proc.Kill($true)
        } catch {
        }

        Write-Host "[FAIL] $name : timeout after $TimeoutSec seconds" -ForegroundColor Red
        $failed.Add($name) | Out-Null
        continue
    }

    $proc.WaitForExit()

    # 以 DebugAudit 的结构化报告作为判定依据：
    # R#.exe 会把它解析出来的脚本源码打印到标准输出，源码里的 `[FAIL]` 字样会
    # 造成误判，所以不能直接 grep 日志里的 `[FAIL]`。
    $failureCount = -1

    if (Test-Path $reportPath) {
        try {
            $json = Get-Content $reportPath -Raw | ConvertFrom-Json
            $failureCount = [int]$json.failureCount
        } catch {
            $failureCount = -1
        }
    }

    if ($failureCount -eq 0) {
        Write-Host "[PASS] $name" -ForegroundColor Green
        $passed.Add($name) | Out-Null
    } else {
        if ($failureCount -lt 0) {
            Write-Host "[FAIL] $name : the DebugAudit report is missing or invalid: $reportPath" -ForegroundColor Red
        } else {
            Write-Host "[FAIL] $name : $failureCount check(s) failed, report: $reportPath" -ForegroundColor Red
        }

        if (Test-Path $log) {
            Get-Content $log -Tail 12 | ForEach-Object {
                Write-Host "        $_" -ForegroundColor Red
            }
        }

        $failed.Add($name) | Out-Null
    }
}

Write-Host ""
Write-Host "============================================================"
Write-Host "SUMMARY: pass=$($passed.Count), fail=$($failed.Count)"

if ($failed.Count -gt 0) {
    Write-Host "failed cases:" -ForegroundColor Red

    foreach ($name in $failed) {
        Write-Host "  - $name" -ForegroundColor Red
    }

    exit 1
}

Write-Host "[PASS] all ipc parallel test cases are passed"
exit 0
