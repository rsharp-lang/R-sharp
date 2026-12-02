# ============================================================
# Parallel::parallel() 多循环符号并行回归测试
#
# 目的：验证多个循环符号（i 与 offset）会按索引对齐地同时分发到
#       各个工作进程，任务结果的顺序与调用者的输入顺序一致。
#
# 涉及 API：Parallel::parallel / DebugAudit
# 运行：
#   cd G:\GCModeller\src\R-sharp\App\net10.0
#   & ".\R#.exe" "G:\GCModeller\src\R-sharp\test\parallel\parallel_ipc_multi_symbol_test.R" --debug=none
# 前置：dotnet build "G:\GCModeller\src\R-sharp\R_system.NET5.slnx" -c Rsharp_app_release -p:Platform=x64
# ============================================================

imports "Parallel" from "snowFall";
imports "DebugAudit" from "devkit";

let workspace = "G:/GCModeller/src/R-sharp/test/parallel/workspace/multi_symbol";
let report = "G:/GCModeller/src/R-sharp/test/parallel/reports/parallel_ipc_multi_symbol_report.json";
let n_tasks = 3;

DebugAudit::reset();
DebugAudit::mark("parallel_ipc_multi_symbol begin");

if (!file.exists(workspace, ZERO_Nonexists = TRUE)) {
    dir.create(workspace, recursive = TRUE);
}

print("[STEP] 1/3 run parallel tasks with two loop symbols");

let result = parallel(i = 1:n_tasks, offset = c(100, 200, 300), n_threads = n_tasks) {
    let value = i + offset;
    let outfile = file.path(workspace, sprintf("out_%d.txt", i));

    writeLines(sprintf("%d", value), con = outfile);

    value;
}

print("[STEP] 2/3 verify the index alignment");
let values = unlist(result);
let expected = c(101, 202, 303);

print(values);

DebugAudit::are_equal(n_tasks, length(result), "the parallel result size should be equals to the task count");
DebugAudit::are_equal(expected, values, "the multi symbol task result should be aligned with the input index");

print("[STEP] 3/3 verify the task output files");

for(let idx in 1:n_tasks) {
    let outfile = file.path(workspace, sprintf("out_%d.txt", idx));
    let text = readLines(outfile);
    let expect = sprintf("%d", expected[idx]);

    DebugAudit::check(text[1] == expect, sprintf("task %d wrote '%s' but expected '%s'", idx, text[1], expect));
}

DebugAudit::mark("parallel_ipc_multi_symbol end");
DebugAudit::save_report(report);

let failures = DebugAudit::failure_count();

if (failures != 0) {
    stop(sprintf("[FAIL] parallel_ipc_multi_symbol: %d check(s) failed, see %s", failures, report));
}

print("[PASS] parallel_ipc_multi_symbol: loop symbols are aligned with the task index");
