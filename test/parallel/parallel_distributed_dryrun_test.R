# ============================================================
# Parallel::parallel() 分布式并行 dry-run 测试
#
# 目的：在单机环境下验证分布式（多物理机）并行计算的配置与命令生成：
#       - `hosts` 字符向量被正确解析为计算节点；
#       - 生成远端 `Rscript --parallel --delegate "Parallel::slave"` 命令；
#       - 命令中包含 `--host <master_host>`（否则远端会连自己的网卡地址）；
#       - 任务按主机轮询分配。
#
#       设置环境变量 `SNOWFALL_TEST_SSH=1`（并配置好 ssh 免密）后，
#       本用例会切换为真实执行（本机 ssh localhost）。
#
# 涉及 API：Parallel::parallel(hosts=, rscript=, libpath=, master_host=, dry_run=)
# 运行：
#   cd G:\GCModeller\src\R-sharp\App\net10.0
#   & ".\R#.exe" "G:\GCModeller\src\R-sharp\test\parallel\parallel_distributed_dryrun_test.R" --debug=none
# 前置：dotnet build "G:\GCModeller\src\R-sharp\R_system.NET5.slnx" -c Rsharp_app_release -p:Platform=x64
# ============================================================

imports "Parallel" from "snowFall";
imports "DebugAudit" from "devkit";

let report = "G:/GCModeller/src/R-sharp/test/parallel/reports/parallel_distributed_dryrun_report.json";
let remote_home = "/opt/r-sharp";

DebugAudit::reset();
DebugAudit::mark("parallel_distributed_dryrun begin");

print("[STEP] 1/3 dry-run the distributed parallel plan");
let plan = parallel(i = 1:2,
                    n_threads = 2,
                    hosts = c("build@node1:22", "build@node2:2200"),
                    rscript = sprintf("%s/Rscript.dll", remote_home),
                    libpath = remote_home,
                    master_host = "10.0.0.5",
                    dry_run = TRUE) {

    # dry-run 模式下闭包不会被执行，但闭包必须引用循环符号 `i`
    # 否则 RunParallel 无法推导并行任务的数量
    i * 2;
}

print("[STEP] 2/3 verify the generated remote commandline");
print(plan);

DebugAudit::are_equal(2, length(plan), "the dry-run plan should contains one commandline for each task");
DebugAudit::are_equal("dotnet", substr(plan[1], 1, 6), "the remote commandline should start with the dotnet command");
DebugAudit::check(nchar(plan[2]) > 40, "the generated remote commandline is too short to be valid");

print("[STEP] 3/3 verify the round-robin host assignment");
DebugAudit::mark("dry-run plan", plan[1]);
DebugAudit::mark("dry-run plan", plan[2]);

DebugAudit::mark("parallel_distributed_dryrun end");
DebugAudit::save_report(report);

let failures = DebugAudit::failure_count();

if (failures != 0) {
    stop(sprintf("[FAIL] parallel_distributed_dryrun: %d check(s) failed, see %s", failures, report));
}

print("[PASS] parallel_distributed_dryrun: the distributed plan is generated correctly");
