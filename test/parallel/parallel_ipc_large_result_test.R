# ============================================================
# Parallel::parallel() 大结果回传回归测试
#
# 目的：验证工作进程返回的大向量结果（单个任务约 0.4MB ~ 0.8MB）在
#       slave -> master 的 `PushResult` 传输中不会丢失或截断。
#
# 涉及 API：Parallel::parallel / DebugAudit
# 运行：
#   cd G:\GCModeller\src\R-sharp\App\net10.0
#   & ".\R#.exe" "G:\GCModeller\src\R-sharp\test\parallel\parallel_ipc_large_result_test.R" --debug=none
# 前置：dotnet build "G:\GCModeller\src\R-sharp\R_system.NET5.slnx" -c Rsharp_app_release -p:Platform=x64
# ============================================================

imports "Parallel" from "snowFall";
imports "DebugAudit" from "devkit";

let report = "G:/GCModeller/src/R-sharp/test/parallel/reports/parallel_ipc_large_result_report.json";
let chunk = 100000;

DebugAudit::reset();
DebugAudit::mark("parallel_ipc_large_result begin");

print("[STEP] 1/3 run tasks which returns a large vector");
let t0 = now();
let result = parallel(i = 1:2, n_threads = 2) {
    # 任务 #1 返回 10 万个元素，任务 #2 返回 20 万个元素
    1:(chunk * i);
}
let elapsed = now() - t0;

DebugAudit::mark("large result transferred", sprintf("elapsed=%s", elapsed));
print(sprintf("large result tasks finished in %s", elapsed));

print("[STEP] 2/3 verify the result size");
let flat = unlist(result);

print(sprintf("flatten result size = %d", length(flat)));
DebugAudit::are_equal(chunk * 3, length(flat), "the returned vector result size is not match");

print("[STEP] 3/3 verify the result contents");
DebugAudit::are_equal(1, flat[1], "the first element of the returned vector is not correct");
DebugAudit::are_equal(chunk, flat[chunk], sprintf("the last element of the task#1 result should be %d", chunk));
DebugAudit::are_equal(chunk * 2, flat[length(flat)], sprintf("the last element of the task#2 result should be %d", chunk * 2));

DebugAudit::mark("parallel_ipc_large_result end");
DebugAudit::save_report(report);

let failures = DebugAudit::failure_count();

if (failures != 0) {
    stop(sprintf("[FAIL] parallel_ipc_large_result: %d check(s) failed, see %s", failures, report));
}

print("[PASS] parallel_ipc_large_result: the large vector result is transferred completely");
