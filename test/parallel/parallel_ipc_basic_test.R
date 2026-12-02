# ============================================================
# Parallel::parallel() 基础循环符号并行回归测试
#
# 目的：验证 `Parallel::parallel(i = 1:N, n_threads = K)` 能把每个
#       循环符号分发到独立的工作进程，并且每个任务都能拿到正确的
#       下标值、把结果写回主进程并落盘（模拟 Daisy 的长任务模式）。
#
# 涉及 API：Parallel::parallel / Parallel::detectCores / DebugAudit
# 运行：
#   cd G:\GCModeller\src\R-sharp\App\net10.0
#   & ".\R#.exe" "G:\GCModeller\src\R-sharp\test\parallel\parallel_ipc_basic_test.R" --debug=none
# 前置：dotnet build "G:\GCModeller\src\R-sharp\R_system.NET5.slnx" -c Rsharp_app_release -p:Platform=x64
# ============================================================

imports "Parallel" from "snowFall";
imports "DebugAudit" from "devkit";

let case_name = "basic";
let workspace = "G:/GCModeller/src/R-sharp/test/parallel/workspace/basic";
let report = "G:/GCModeller/src/R-sharp/test/parallel/reports/parallel_ipc_basic_report.json";
let n_tasks = 4;
let n_threads = 4;

DebugAudit::reset();
DebugAudit::mark("parallel_ipc_basic begin");

if (!file.exists(workspace, ZERO_Nonexists = TRUE)) {
    dir.create(workspace, recursive = TRUE);
}

print("[STEP] 1/4 detect cpu cores");
let cores = Parallel::detectCores();
DebugAudit::check(cores > 0, "detectCores should return a positive cpu core number");
print(sprintf("cpu cores = %d", cores));

print("[STEP] 2/4 run parallel tasks");
let t0 = now();
let result = parallel(i = 1:n_tasks, n_threads = n_threads) {
    let value = i * 7 + 3;
    let outfile = file.path(workspace, sprintf("out_%d.txt", i));

    writeLines(sprintf("%d", value), con = outfile);

    value;
}
let elapsed = now() - t0;

DebugAudit::mark("parallel tasks done", sprintf("elapsed=%s", elapsed));
print(sprintf("parallel tasks finished in %s", elapsed));

print("[STEP] 3/4 verify task result");
let sizeOk = DebugAudit::are_equal(n_tasks, length(result), "the parallel result size should be equals to the task count");
let values = unlist(result);
let expected = c(10, 17, 24, 31);
let valueOk = DebugAudit::are_equal(expected, values, "the parallel task result values should be equals to the sequential computation");

print(sprintf("result size = %d", length(result)));
print(values);

print("[STEP] 4/4 verify task outputs");
for(let idx in 1:n_tasks) {
    let outfile = file.path(workspace, sprintf("out_%d.txt", idx));
    let exists = file.exists(outfile, ZERO_Nonexists = TRUE);

    if (exists != TRUE) {
        stop(sprintf("[FAIL] missing task output file: %s", outfile));
    }

    let text = readLines(outfile);
    let actual = text[1];
    let expect = sprintf("%d", idx * 7 + 3);

    DebugAudit::check(actual == expect, sprintf("task %d wrote '%s' but expected '%s'", idx, actual, expect));
}

DebugAudit::mark("parallel_ipc_basic end");
DebugAudit::save_report(report);

let failures = DebugAudit::failure_count();

if (failures != 0) {
    stop(sprintf("[FAIL] parallel_ipc_basic: %d check(s) failed, see %s", failures, report));
}

print(sprintf("[PASS] parallel_ipc_basic: %d tasks finished with expected results", n_tasks));
