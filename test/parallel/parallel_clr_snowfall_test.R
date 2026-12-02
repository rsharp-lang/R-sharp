# ============================================================
# snowFall 包 CLR 侧并行 API 回归测试
#
# 目的：验证 snowFall 包提供的 CLR 侧接口没有被 IPC 传输层的改动影响：
#       - Parallel::detectCores()
#       - Parallel::makeCluster()  规范化计算节点描述
#       - R# 基础包的 parLapply()  CLR 线程并行通道
#
# 涉及 API：Parallel::detectCores / Parallel::makeCluster / parLapply / DebugAudit
# 运行：
#   cd G:\GCModeller\src\R-sharp\App\net10.0
#   & ".\R#.exe" "G:\GCModeller\src\R-sharp\test\parallel\parallel_clr_snowfall_test.R" --debug=none
# 前置：dotnet build "G:\GCModeller\src\R-sharp\R_system.NET5.slnx" -c Rsharp_app_release -p:Platform=x64
# ============================================================

imports "Parallel" from "snowFall";
imports "DebugAudit" from "devkit";

let report = "G:/GCModeller/src/R-sharp/test/parallel/reports/parallel_clr_snowfall_report.json";

DebugAudit::reset();
DebugAudit::mark("parallel_clr_snowfall begin");

print("[STEP] 1/3 detectCores");
let cores = Parallel::detectCores();

print(sprintf("cpu cores = %d", cores));
DebugAudit::check(cores > 0, "detectCores should return a positive cpu core number");

print("[STEP] 2/3 makeCluster");
let cluster = Parallel::makeCluster(c("build@node1:22", "node2"));

print(cluster);
DebugAudit::are_equal(2, length(cluster), "makeCluster should returns two normalized node specifications");
DebugAudit::are_equal("build@node1:22", cluster[1], "makeCluster should keep the user and port of the node specification");
DebugAudit::check(nchar(cluster[2]) > 0, "makeCluster should normalize the bare host name");

print("[STEP] 3/3 parLapply (CLR thread parallel)");
let inputs = as.list(1:6);
let squares = parLapply(inputs, function(x) {
    x ^ 2;
}, n_threads = 2);
let values = unlist(squares);

print(values);
DebugAudit::are_equal(c(1, 4, 9, 16, 25, 36), values, "the parLapply result is not correct");

DebugAudit::mark("parallel_clr_snowfall end");
DebugAudit::save_report(report);

let failures = DebugAudit::failure_count();

if (failures != 0) {
    stop(sprintf("[FAIL] parallel_clr_snowfall: %d check(s) failed, see %s", failures, report));
}

print("[PASS] parallel_clr_snowfall: the CLR side parallel api is working");
