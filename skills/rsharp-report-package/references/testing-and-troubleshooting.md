# 测试、验证与故障排查

通用规则见 `G:\GCModeller\src\R-sharp\SKILL.md`；本文件只补充 `report` 包相关细节。

## 运行命令与退出码

```powershell
cd G:\GCModeller\src\R-sharp\App\net10.0
& ".\R#.exe" "G:\GCModeller\src\R-sharp\test\unitTest\report_test.R" --debug=none
```

| 退出码 | 含义 |
| --- | --- |
| `0` | 脚本正常执行完毕（**不等于断言全部通过**） |
| `500` | 脚本内错误：`stop()`、语法错误、CLR 异常 |
| `404` | 脚本路径不存在 |

`R#.exe` 无内置超时，需给命令设置超时。脚本自行捕获异常并正常结束时仍返回 `0`，因此结论必须以脚本输出的 `[PASS]` / `[FAIL]` 或 `DebugAudit::failure_count()` 为准。

## DebugAudit 回归测试

`devkit.dll` 在运行时自动加载，无需 `--attach`。测试脚本写法：

```r
imports "DebugAudit" from "devkit";
require(report);

DebugAudit::reset();

let blocks = [
    heading("audit title"),
    paragraph("AUDIT-MARKER"),
    hr(),
    list_block(c("one", "two"))
];

let md = markdown(blocks);
DebugAudit::check(md != "", "markdown output not empty");
DebugAudit::check(grepl("AUDIT-MARKER", md, fixed = TRUE), "markdown carries marker");

let file = here("report_audit_output.md");
let ok = render(blocks, file = file);
DebugAudit::check(ok == TRUE, "render returned TRUE");
DebugAudit::capture("output.file", file);

DebugAudit::save_report(here("report_audit.json"));
print(DebugAudit::dump());

if (DebugAudit::failure_count() != 0) {
    stop("[FAIL] unexpected audit failures");
}
print("[PASS] report package audit");
```

完整可运行示例：`assets/report_audit.R`（实测退出码 `0`，`failureCount = 0`）。其 JSON 报告由 `DebugAudit::save_report()` 产生，文本表格由 `DebugAudit::dump()` 打印；产物位于 `test/unitTest/report_audit_out/`。

R# 侧 DebugAudit 的关键约束（来自 R# SKILL.md）：

- 脚本里没有 VB 的 `Call` 关键字，直接写 `DebugAudit::reset();`。
- `require()`（DebugAudit 的 fail-fast 断言）失败会直接终止脚本；需要可捕获的错误断言用 `check_throws()`。
- 结论以 `failure_count()` 与 `[PASS]`/`[FAIL]` 为准，失败断言会以 warning 形式打印，属于预期行为。
- 不要用 `$` 读 CLR 对象属性；用 `[clr_obj]::property_name`（大小写敏感）。

若报告的是 VB.NET 控制台测试程序（非 R# 脚本），按项目规则使用 `G:\GCModeller\src\runtime\sciBASIC#\Microsoft.VisualBasic.Core\src\ApplicationServices\Debugger\DebugAudit.vb` 记录测试结果；R# 脚本则只用 `devkit` 暴露的 ExportAPI。

## 实测警告（非失败）

运行 `report_test.R` 时标准输出会出现下列信息，均不影响结论：

- `ignore missing script engine module: ...`
- `no dll runtime module was found: Microsoft.VisualBasic.Data.IO.MessagePack/...`
- `no dll runtime module was found: Microsoft.VisualBasic.Math.Statistics/...`
- `Loading required package: report` / `Attaching package: 'report'` / `The following object is masked from 'package:report': link, plainText`
- `--debug=none` 环境下仍显示 `debug: logical TRUE`（`--debug` 任一形式都会令 `Rscript.debug=TRUE`）

## 故障排查表

| 现象 | 最可能的原因 | 处理 |
| --- | --- | --- |
| `we can not found any namespace called: 'report'` | `imports` 的包名写错（写成 `base` 之外的值）或大小写不符；未加载 `base.dll` | 用 `imports "report" from "base";` 或 `require(report);` |
| `report::render` 报符号不存在 | 之前 `let report = [...]` 遮蔽了包名 | 变量改名为 `blocks` / `doc` |
| `NotSupportedException: the report format '...' is not supported` | `file` 扩展名不在支持列表 | 改用 `.md`/`.txt`/`.html`/`.docx`/`.pdf`/`.rtf`/`.xps`/`.oxps` |
| 输出文件不在预期位置 | 用了相对路径但工作目录不是脚本目录 | 用 `here("x.md")`，或检查 `@dir` / 当前工作目录 |
| markdown 链接文字为空 `[](url)` | `link()` 写入 `content`，渲染器读 `alt` | 改用 `raw("[文字](url)")` 或 `paragraph("[文字](url)")` |
| markdown 里 `###` 变成 `#######` 以外结果 | `heading(level=...)` 超出 1–6 被裁剪 | 传 1–6 之间的整数 |
| `MissingMethodException` / `TypeLoadException` | 改了 `report.vb` 但 `base.dll` 未重编 | 按 R# SKILL.md 步骤 2 构建 `R_system.NET5.slnx`，核对 `App\net10.0\base.dll` 时间戳 |
| 原生 dll / runtimeconfig 错误 | 运行目录不是 `App\net10.0` | `cd G:\GCModeller\src\R-sharp\App\net10.0` 后重跑 |
| 命令挂起无输出 | R# 无超时机制，计算或渲染量大 | 设置命令超时，缩小内容块数量/数据量 |
| 退出码 0 但内容错误 | 脚本捕获了异常，或只看了退出码 | 核对 `[PASS]`/`[FAIL]`、`failure_count()`、产出文件内容 |

## 编译前置条件

只修改 `*.R` 脚本时不需要编译。若修改了 `Library\base\utils\report.vb`，按 R# SKILL.md 执行：

```powershell
dotnet build "G:\GCModeller\src\R-sharp\R_system.NET5.slnx" -c Rsharp_app_release -p:Platform=x64
```

然后确认 `App\net10.0\base.dll` 的时间戳晚于 `report.vb`，再运行测试脚本。
