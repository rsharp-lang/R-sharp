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

    $stdout = New-Object System.IO.StreamWriter($log, $false, [System.Text.Encoding]::UTF8)
    $stderr = New-Object System.IO.StreamWriter($err, $false, [System.Text.Encoding]::UTF8)

    try {
        $proc = Start-Process -FilePath $exe `
            -ArgumentList @("`"$($test.FullName)`"", "--debug=none") `
            -WorkingDirectory $runtime `
            -NoNewWindow -PassThru `
            -RedirectStandardOutput $log -RedirectStandardError $err
    } catch {
        Write-Host "[FAIL] unable to start R#: $($_.Exception.Message)" -ForegroundColor Red
        $failed.Add($name) | Out-Null
        $stdout.Dispose()
        $stderr.Dispose()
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
        $stdout.Dispose()
        $stderr.Dispose()
        continue
    }

    $proc.WaitForExit()
    $stdout.Dispose()
    $stderr.Dispose()

    $text = ""

    if (Test-Path $log) {
        $text = Get-Content $log -Raw -ErrorAction SilentlyContinue
    }

    $error_text = ""

    if (Test-Path $err) {
        $error_text = Get-Content $err -Raw -ErrorAction SilentlyContinue
    }

    $hasPass = $text -match "\[PASS\]"
    $hasFail = ($text -match "\[FAIL\]") -or ($error_text -match "\[FAIL\]")

    if ($hasPass -and -not $hasFail) {
        Write-Host "[PASS] $name" -ForegroundColor Green
        $passed.Add($name) | Out-Null
    } else {
        Write-Host "[FAIL] $name (exit=$($proc.ExitCode), log=$log)" -ForegroundColor Red

        if ($hasFail) {
            ($text -split "`n" | Where-Object { $_ -match "\[FAIL\]" }) | Select-Object -First 5 | ForEach-Object {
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
