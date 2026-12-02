# ============================================================
# Parallel::parallel() 大载荷符号传输回归测试
#
# 目的：验证一个约 16MB 的全局符号（不是循环符号）在 master -> slave
#       的 `GetSymbol` 传输中不会被截断。这是 parallel-netcore5 的
#       socket 分帧修复的关键回归点：旧的实现只取第一个 tcp 分片，
#       大对象会出现数据截断。
#
# 涉及 API：Parallel::parallel / DebugAudit
# 运行：
#   cd G:\GCModeller\src\R-sharp\App\net10.0
#   & ".\R#.exe" "G:\GCModeller\src\R-sharp\test\parallel\parallel_ipc_large_payload_test.R" --debug=none
# 前置：dotnet build "G:\GCModeller\src\R-sharp\R_system.NET5.slnx" -c Rsharp_app_release -p:Platform=x64
# ============================================================

imports "Parallel" from "snowFall";
imports "DebugAudit" from "devkit";

let report = "G:/GCModeller/src/R-sharp/test/parallel/reports/parallel_ipc_large_payload_report.json";
let payload_size = 2000000;

DebugAudit::reset();
DebugAudit::mark("parallel_ipc_large_payload begin");

print("[STEP] 1/3 create the large payload symbol");
let big = 1:payload_size;

DebugAudit::are_equal(payload_size, length(big), "the payload symbol size is not correct");

print("[STEP] 2/3 transfer the payload to the work processes");
let t0 = now();
let result = parallel(i = 1:2, n_threads = 2, compress = TRUE) {
    let n = length(big);
    let last = big[n];

    # 闭包必须引用循环符号 `i`
    sprintf("%d|%d|%d", i, n, last);
}
let elapsed = now() - t0;

DebugAudit::mark("large payload transferred", sprintf("elapsed=%s", elapsed));
print(sprintf("large payload tasks finished in %s", elapsed));

print("[STEP] 3/3 verify the received payload size");
print(result);

let expected = c(
    sprintf("1|%d|%d", payload_size, payload_size),
    sprintf("2|%d|%d", payload_size, payload_size)
);
let values = unlist(result);
let ok = DebugAudit::are_equal(expected, values,
    "the received payload is truncated: the task side symbol length is not match the master side");

DebugAudit::mark("parallel_ipc_large_payload end");
DebugAudit::save_report(report);

let failures = DebugAudit::failure_count();

if (failures != 0) {
    stop(sprintf("[FAIL] parallel_ipc_large_payload: %d check(s) failed, see %s", failures, report));
}

print("[PASS] parallel_ipc_large_payload: the large symbol is transferred completely");
