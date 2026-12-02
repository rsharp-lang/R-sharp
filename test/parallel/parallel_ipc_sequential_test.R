# ============================================================
# Parallel::parallel() 顺序/调试模式回归测试
#
# 目的：验证 `n_threads = 1` 与 `slaveParallel = FALSE` 的顺序执行模式
#       （本地调试模式）仍然可以正常完成单个任务。
#
# 涉及 API：Parallel::parallel / DebugAudit
# 运行：
#   cd G:\GCModeller\src\R-sharp\App\net10.0
#   & ".\R#.exe" "G:\GCModeller\src\R-sharp\test\parallel\parallel_ipc_sequential_test.R" --debug=none
# 前置：dotnet build "G:\GCModeller\src\R-sharp\R_system.NET5.slnx" -c Rsharp_app_release -p:Platform=x64
# ============================================================

imports "Parallel" from "snowFall";
imports "DebugAudit" from "devkit";

let workspace = "G:/GCModeller/src/R-sharp/test/parallel/workspace/sequential";
let report = "G:/GCModeller/src/R-sharp/test/parallel/reports/parallel_ipc_sequential_report.json";

DebugAudit::reset();
DebugAudit::mark("parallel_ipc_sequential begin");

if (!file.exists(workspace, ZERO_Nonexists = TRUE)) {
    dir.create(workspace, recursive = TRUE);
}

print("[STEP] 1/2 run a single task in the sequential mode");
let result = parallel(i = 1:1, n_threads = 1, slaveParallel = FALSE) {
    let value = i * 2;
    let outfile = file.path(workspace, "out_1.txt");

    writeLines(sprintf("%d", value), con = outfile);

    value;
}

print("[STEP] 2/2 verify the sequential task result");
let values = unlist(result);

DebugAudit::are_equal(1, length(result), "the sequential mode result size should be 1");
DebugAudit::are_equal(2, values[1], "the sequential mode task result is not correct");

let outfile = file.path(workspace, "out_1.txt");
let exists = file.exists(outfile, ZERO_Nonexists = TRUE);

DebugAudit::check(exists == TRUE, "the sequential mode task did not write its output file");

DebugAudit::mark("parallel_ipc_sequential end");
DebugAudit::save_report(report);

let failures = DebugAudit::failure_count();

if (failures != 0) {
    stop(sprintf("[FAIL] parallel_ipc_sequential: %d check(s) failed, see %s", failures, report));
}

print("[PASS] parallel_ipc_sequential: the sequential debug mode is still works");
