# R# IPC 并行计算回归测试

本目录用于验证 `snowFall`（`Parallel::parallel` / `Parallel::slave`）在
`parallel-netcore5` 传输层改造之后仍然保持正确的行为，并覆盖新加入的
多物理机分布式并行配置。

测试方法遵循 `G:\GCModeller\src\R-sharp\SKILL.md`（`rsharp-package-testing`）：
**编译程序包 → 刷新运行时 → 在 `App/net10.0` 目录下用 `R#.exe` 执行脚本**。

## 1. 前置构建

```powershell
# 步骤 1 + 步骤 2：编译并刷新 R# 运行时（snowFall 属于该解决方案）
dotnet build "G:\GCModeller\src\R-sharp\R_system.NET5.slnx" -c Rsharp_app_release -p:Platform=x64

# 确认程序集已经刷新
Get-ChildItem "G:\GCModeller\src\R-sharp\App\net10.0\snowFall.dll" | Select-Object Name,LastWriteTime,Length
```

> 注意：`snowFall-netcore5.vbproj` 开启了 `TreatWarningsAsErrors`，构建必须零警告。

## 2. 运行测试

```powershell
# Windows
.\run_parallel_tests.cmd
.\run_parallel_tests.cmd basic        # 只跑文件名包含 basic 的用例
```

```bash
# Linux / macOS
./run_parallel_tests.sh
./run_parallel_tests.sh dryrun
```

环境变量：

| 变量 | 默认 | 说明 |
| --- | --- | --- |
| `RSCRIPT_HOME` | `../../App/net10.0` | R# 运行时目录（含 `R#.exe`） |
| `TEST_TIMEOUT` / `-TimeoutSec` | `1800` | 单个用例超时秒数（`R#.exe` 没有内置超时） |
| `SNOWFALL_TEST_HOSTS` | 空 | 分布式用例的真实计算节点，例如 `user@node1,user@node2` |
| `SNOWFALL_TEST_SSH` | 空 | 设为 `1` 时分布式用例切换为真实执行 |

也可以手工执行单个用例：

```powershell
cd G:\GCModeller\src\R-sharp\App\net10.0
& ".\R#.exe" "G:\GCModeller\src\R-sharp\test\parallel\parallel_ipc_basic_test.R" --debug=none
```

## 3. 用例清单

| 脚本 | 覆盖点 |
| --- | --- |
| `parallel_ipc_basic_test.R` | 基础循环符号并行，结果与顺序计算逐项比对 + 任务落盘 |
| `parallel_ipc_multi_symbol_test.R` | 多个循环符号（`i`、`offset`）的索引对齐与结果顺序 |
| `parallel_ipc_large_payload_test.R` | 约 16MB 全局符号的 `GetSymbol` 传输不截断（分帧重组回归） |
| `parallel_ipc_large_result_test.R` | 工作进程返回大向量结果，`PushResult` 传输完整 |
| `parallel_ipc_error_test.R` | 任务错误在 `ignoreError=FALSE` 时抛出、`TRUE` 时降级为 warning |
| `parallel_ipc_sequential_test.R` | `n_threads=1` / `slaveParallel=FALSE` 的顺序调试模式 |
| `parallel_clr_snowfall_test.R` | `detectCores` / `makeCluster` / `parLapply` 等 CLR 侧接口 |
| `parallel_distributed_dryrun_test.R` | `hosts=` 分布式配置的命令生成与轮询分配（dry-run，默认不启动进程） |

## 4. 判定标准

- 每个脚本都必须输出 `[PASS] ...`，且 **不能** 出现 `[FAIL]`；
- 每个脚本都会把 `DebugAudit` 的结构化报告写到 `reports/<case>_report.json`，
  同时校验 `DebugAudit::failure_count() == 0`；
- 运行器会汇总 `pass/fail` 并给出非零退出码；
- 单看进程退出码不够（脚本内部捕获异常时退出码仍可能为 0），因此运行器以
  `[PASS]`/`[FAIL]` 标记为准。

## 5. 产物目录

```
test/parallel/
├── workspace/<case>/       # 各用例的任务产物（每次运行覆盖）
├── reports/<case>_report.json  # DebugAudit 结构化报告
├── _run_<case>.log         # 运行器收集的标准输出/错误
└── _run_<case>.log.err
```

## 6. 分布式（多物理机）说明

- 远端节点需要部署**相同版本**的 R# 运行时（`Rscript.dll` + `snowFall.dll` 及其依赖）；
- 主节点需要能通过 `ssh` 免密登录各计算节点（`BatchMode=yes`）；
- 输入数据（闭包里引用到的文件路径）必须通过共享存储（如 NFS）在各节点可见，
  `parallel(..., hosts=, preflight=TRUE)` 会在启动前用 `ssh ... test -e` 做校验；
- `master_host` 必须是计算节点可以访问到的主节点地址（多网卡/VPN 机器务必显式指定），
  否则远端的工作进程会连接失败；
- 先用 `dry_run=TRUE` 确认生成的命令与节点分配正确，再运行真实任务。

```r
let plan = parallel(i = 1:8,
                    n_threads = 8,
                    hosts = c("build@node1:22", "build@node2:22"),
                    rscript = "/opt/r-sharp/Rscript.dll",
                    libpath = "/opt/r-sharp",
                    master_host = "10.0.0.5",
                    dry_run = TRUE) {

    # 真实任务内容
    i
}
```

## 7. 常见问题

| 现象 | 原因 | 处理 |
| --- | --- | --- |
| `we can not found any namespace called` | 命名空间大小写错误或运行时未刷新 | 核对 `imports` 写法并重新构建 `R_system.NET5.slnx` |
| 任务全部返回错误 / `error while get remote symbol` | 运行时仍是旧程序集 | 重新执行步骤 1、2，并核对 `snowFall.dll` 时间戳 |
| `the work process ... is exited before the run environment is initialized` | 子进程无法连接 bootstrap socket（通常是 `--host`/防火墙/NAT） | 显式设置 `master_host`，检查端口可达性 |
| 分布式用例报 `missing shared path` | 远端看不到输入文件 | 使用共享存储，或在 `parallel()` 中设置 `preflight = FALSE` 自行保证 |
| 命令挂起无输出 | R# 没有内置超时 | 使用运行器（自带超时）或缩小数据量 |
