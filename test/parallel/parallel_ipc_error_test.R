# ============================================================
# Parallel::parallel() 错误传播回归测试
#
# 目的：验证工作进程抛出的错误
#       1. 在 `ignoreError = FALSE`（默认）时会作为错误抛回主进程；
#       2. 在 `ignoreError = TRUE` 时降级为 warning，其余任务继续完成。
#
# 涉及 API：Parallel::parallel / DebugAudit::check_throws
# 运行：
#   cd G:\GCModeller\src\R-sharp\App\net10.0
#   & ".\R#.exe" "G:\GCModeller\src\R-sharp\test\parallel\parallel_ipc_error_test.R" --debug=none
# 前置：dotnet build "G:\GCModeller\src\R-sharp\R_system.NET5.slnx" -c Rsharp_app_release -p:Platform=x64
# ============================================================

imports "Parallel" from "snowFall";
imports "DebugAudit" from "devkit";

let workspace = "G:/GCModeller/src/R-sharp/test/parallel/workspace/error";
let report = "G:/GCModeller/src/R-sharp/test/parallel/reports/parallel_ipc_error_report.json";

DebugAudit::reset();
DebugAudit::mark("parallel_ipc_error begin");

if (!file.exists(workspace, ZERO_Nonexists = TRUE)) {
    dir.create(workspace, recursive = TRUE);
}

print("[STEP] 1/3 the task error should be raised when ignoreError = FALSE");
let thrown = DebugAudit::check_throws(parallel(i = 1:2, n_threads = 2) {
    if (i == 1) {
        stop("boom-from-task-1");
    }

    "ok";
}, "any", "the task error should be raised when ignoreError = FALSE");

if (thrown != TRUE) {
    DebugAudit::check(FALSE, "the task error is not raised from the parallel call");
}

print("[STEP] 2/3 with ignoreError = TRUE the other tasks should continue");
let result = parallel(i = 1:3, n_threads = 3, ignoreError = TRUE) {
    if (i == 2) {
        stop("boom-from-task-2");
    }

    let outfile = file.path(workspace, sprintf("out_%d.txt", i));
    writeLines(sprintf("%d", i), con = outfile);

    i;
}

print(sprintf("result size with ignoreError = TRUE: %d", length(result)));
DebugAudit::are_equal(3, length(result), "the parallel result size should still be equals to the task count");

print("[STEP] 3/3 verify the side effect of the successful tasks");
for(let idx in c(1, 3)) {
    let outfile = file.path(workspace, sprintf("out_%d.txt", idx));
    let exists = file.exists(outfile, ZERO_Nonexists = TRUE);

    if (exists != TRUE) {
        stop(sprintf("[FAIL] missing task output file of the successful task: %s", outfile));
    }
}

let failed_file = file.path(workspace, "out_2.txt");
DebugAudit::check(!file.exists(failed_file, ZERO_Nonexists = TRUE), "the failed task should not write its output file");

DebugAudit::mark("parallel_ipc_error end");
DebugAudit::save_report(report);

let failures = DebugAudit::failure_count();

if (failures != 0) {
    stop(sprintf("[FAIL] parallel_ipc_error: %d check(s) failed, see %s", failures, report));
}

print("[PASS] parallel_ipc_error: task errors are propagated as expected");
