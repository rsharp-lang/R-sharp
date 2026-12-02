#!/usr/bin/env bash
# ============================================================
# R# IPC 并行计算回归测试运行器（Linux / macOS）
#
# 按 SKILL.md 的要求先切换到 R# 运行时目录再执行脚本，并为每个用例
# 设置超时（R#.exe 没有内置超时机制）。
#
# 用法：
#   ./run_parallel_tests.sh            # 运行全部 *_test.R
#   ./run_parallel_tests.sh basic      # 只运行文件名包含 basic 的用例
#
# 环境变量：
#   RSCRIPT_HOME    R# 运行时目录，默认 ../../App/net10.0
#   TEST_TIMEOUT    单个用例的超时秒数，默认 1800
#   SNOWFALL_TEST_HOSTS / SNOWFALL_TEST_SSH  透传给分布式用例
# ============================================================

set -u

HERE="$(cd "$(dirname "$0")" && pwd)"
FILTER="${1:-}"

RSCRIPT_HOME="${RSCRIPT_HOME:-$HERE/../../App/net10.0}"
TIMEOUT_SEC="${TEST_TIMEOUT:-1800}"

if [ ! -d "$RSCRIPT_HOME" ]; then
    echo "[ERROR] R# runtime directory is not found: $RSCRIPT_HOME" >&2
    echo "        please run: dotnet build \"R_system.NET5.slnx\" -c Rsharp_app_release -p:Platform=x64" >&2
    exit 2
fi

RUNTIME="$(cd "$RSCRIPT_HOME" && pwd)"
EXE="$RUNTIME/R#.exe"

if [ ! -f "$EXE" ]; then
    echo "[ERROR] R#.exe is not found in the runtime directory: $RUNTIME" >&2
    exit 2
fi

shopt -s nullglob
TESTS=("$HERE"/*_test.R)
shopt -u nullglob

if [ ${#TESTS[@]} -eq 0 ]; then
    echo "[ERROR] no test script is matched in: $HERE" >&2
    exit 2
fi

PASS=0
FAIL=0
FAILED_NAMES=()

for TEST in "${TESTS[@]}"; do
    NAME="$(basename "$TEST" .R)"

    if [ -n "$FILTER" ] && [[ "$NAME" != *"$FILTER"* ]]; then
        continue
    fi

    LOG="$HERE/_run_$NAME.log"

    echo "==== $(basename "$TEST") ===="

    (
        cd "$RUNTIME" || exit 2
        timeout "$TIMEOUT_SEC" "$EXE" "$TEST" --debug=none
    ) > "$LOG" 2>&1

    RC=$?

    if [ $RC -eq 124 ]; then
        echo "[FAIL] $NAME : timeout after ${TIMEOUT_SEC}s (log=$LOG)"
        FAIL=$((FAIL + 1))
        FAILED_NAMES+=("$NAME")
        continue
    fi

    if grep -q '\[FAIL\]' "$LOG"; then
        echo "[FAIL] $NAME (exit=$RC, log=$LOG)"
        grep '\[FAIL\]' "$LOG" | head -n 5 | sed 's/^/        /'
        FAIL=$((FAIL + 1))
        FAILED_NAMES+=("$NAME")
    elif grep -q '\[PASS\]' "$LOG"; then
        echo "[PASS] $NAME"
        PASS=$((PASS + 1))
    else
        echo "[FAIL] $NAME : no [PASS] marker found (exit=$RC, log=$LOG)"
        FAIL=$((FAIL + 1))
        FAILED_NAMES+=("$NAME")
    fi
done

echo ""
echo "============================================================"
echo "SUMMARY: pass=$PASS, fail=$FAIL"

if [ $FAIL -gt 0 ]; then
    echo "failed cases:"
    for NAME in "${FAILED_NAMES[@]}"; do
        echo "  - $NAME"
    done
    exit 1
fi

echo "[PASS] all ipc parallel test cases are passed"
exit 0
