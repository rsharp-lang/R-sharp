---
name: rsharp-report-package
description: 在 R# (Rsharp) 脚本环境中使用 base 程序包的 report 模块（G:\GCModeller\src\R-sharp\Library\base\utils\report.vb）构建内容块并生成报告文档。当任务涉及 R# 脚本中的 require(report)、imports "report" from "base"、report::render，heading/paragraph/code/list_block/blockquote/hr/raw/link/image/math/table/tableOf/definitions/tasklist/footnote 等内容块工厂，markdown()/plainText() 文本渲染，渲染为 md/txt/html/docx/pdf/rtf/xps/oxps 文件，here() 输出路径，或基于 test/unitTest/report_test.R 的报告包测试与故障排查时使用。
---

# R# report 程序包：报告文档生成

## 用途

`report` 是 R# 运行时自带 `base.dll` 中的一个 `<Package("report")>` 模块，源码位于 `G:\GCModeller\src\R-sharp\Library\base\utils\report.vb`。它把 sciBASIC# 的 `Microsoft.VisualBasic.ApplicationServices.Report.Block` 内容块模型暴露为 R# ExportAPI，使 R# 脚本可以**用同一种块数组**生成 markdown、纯文本、HTML、DOCX、PDF、RTF、XPS/OXPS 报告。

本 skill 面向 **R# 脚本侧**（`*.R`），不覆盖 VB.NET 侧的渲染器实现；后者参见 `G:\GCModeller\src\runtime\sciBASIC#\docs\skills\scibasic-report-rendering`。运行、编译、测试 R# 脚本的通用规则见 `G:\GCModeller\src\R-sharp\SKILL.md`。

## 何时使用

- 需要在 R# 脚本中把分析结果写成 `.md` / `.txt` / `.html` / `.docx` / `.pdf` / `.rtf` / `.xps` / `.oxps` 报告。
- 需要先用 `markdown()` / `plainText()` 在控制台预览报告内容，再决定落盘格式。
- 已有 `NumericTable` 结果，想用 `tableOf()` 直接转成报告表格块。
- 需要调试 `report_test.R` 一类报告包测试脚本，或排查 `render()` 输出不符合预期。

## 关键路径事实

| 项目 | 路径 |
| --- | --- |
| report 模块源码 | `G:\GCModeller\src\R-sharp\Library\base\utils\report.vb`（`<Package("report")> Public Module report`） |
| 所在程序集 | `G:\GCModeller\src\R-sharp\App\net10.0\base.dll`（运行时启动时自动加载） |
| R# 运行时入口 | `G:\GCModeller\src\R-sharp\App\net10.0\R#.exe` |
| 参考测试脚本 | `G:\GCModeller\src\R-sharp\test\unitTest\report_test.R` |
| 实际运行日志 | `G:\GCModeller\src\R-sharp\test\unitTest\report_test_run.txt` |
| 通用运行规则 | `G:\GCModeller\src\R-sharp\SKILL.md` |

`report` 属于 R# 自带基础包，**不需要 `--attach`**；脚本里同时使用其它外部包时，才按 R# SKILL.md 的规则添加 `--attach <包根目录>`。

## 加载 report 包的两种方式

```r
# 方式 A：加载并附加包，之后直接调用导出函数（report_test.R 采用此方式）
require(report);
heading("标题");
render(blocks, file = here("out.md"));
```

```r
# 方式 B：只导入命名空间，用 report:: 前缀调用（与 base 内其它模块共存时更清晰）
imports "report" from "base";
report::render(blocks, here("out.md"));
```

- 命名空间名大小写敏感；`base` 是包（程序集）名，`report` 是 `<Package>` 名。
- `require(report)` 会在标准输出打印 `Loading required package: report` / `Attaching package: 'report'`，并可能提示 `link, plainText` 被 masked；这是正常的加载信息，不是失败。
- 不要把承载块的变量命名为 `report`：`report_test.R` 中的 `let report = [...]` 会遮蔽包名，遮蔽之后再写 `report::render(...)` 会解析失败。建议变量名用 `blocks` / `doc`。

## 选择入口（决策树）

1. **只想在控制台看内容** → 用 `markdown(blocks)` 或 `plainText(blocks)` 拿到字符串，配合 `print()`。
2. **要落盘为文本格式** → `render(blocks, file = ...)`，扩展名决定格式：`.md` / `.markdown`、`.txt` / `.text`、`.html` / `.htm`。
3. **要落盘为可打印文档** → 同一 `render()`，扩展名用 `.docx` / `.pdf` / `.rtf` / `.xps` / `.oxps`；可选 `title`、`author`、`toc`。
4. **内容是 NumericTable** → `tableOf(source, maxRows = N)` 生成表格块，再交给 `render()`。
5. **要做回归验证** → 用 `DebugAudit`（`devkit`）记录断言并导出 JSON 报告，见 `references/testing-and-troubleshooting.md`。

## 快速开始：复现 report_test.R

```r
# 依据 G:\GCModeller\src\R-sharp\test\unitTest\report_test.R；
# 这里把块变量改名为 blocks，避免原脚本中 let report 遮蔽包名。
require(report);

let blocks = [
    heading("report demo"),
    paragraph("paragraph test content"),
    hr(),
    list_block(c(6, 66, 666, 6666)),
    link("https://scibasic.net/", "scibasic.net framework")
];

print(markdown(blocks));
cat("\n\n\n\n\n\n");
print(plainText(blocks));

# here("x") 把相对路径解析到当前脚本所在目录
render(blocks, file = here("test_report.md"));
render(blocks, file = here("test_report.docx"));
```

运行命令（按 R# SKILL.md 的要求，必须先进入运行时目录）：

```powershell
cd G:\GCModeller\src\R-sharp\App\net10.0
& ".\R#.exe" "G:\GCModeller\src\R-sharp\test\unitTest\report_test.R" --debug=none
```

已验证结果（退出码 `0`）：控制台打印出 markdown 与纯文本两种形式，并在脚本目录生成 `test_report.md`（UTF-8 无 BOM）和 `test_report.docx`。markdown 输出中链接显示为 `[](https://scibasic.net/)`，原因见下方“已验证的陷阱”。

完整可运行示例：`assets/report_demo.R`。

## 内容块工厂 API 概览

| R# API | 块类型 | 关键参数 |
| --- | --- | --- |
| `heading(text, level = 1)` | `heading` | `level` 被裁剪到 1–6 |
| `paragraph(text)` | `paragraph` | 正文 |
| `code(text, language = "vbnet")` | `code` | markdown 渲染为围栏代码块 |
| `list_block(items, ordered = FALSE)` | `list` | `items` 为字符串向量 |
| `blockquote(text)` | `blockquote` | 按行加 `> ` |
| `hr()` | `hr` | 分隔线 |
| `raw(html)` | `html` | 原样嵌入，不转义 |
| `link(url, text = NULL)` | `link` | 见“已验证的陷阱” |
| `image(url, alt = NULL, title = NULL)` | `image` | 二进制格式要求本地文件或可访问 URL |
| `math(latex)` | `math` | LaTeX 文本 |
| `table(headers, rows, alignments = NULL)` | `table` | `rows` 为行数组的数组；`alignments` 取 `left/center/right` |
| `tableOf(source, maxRows = -1)` | `table` | 从 `NumericTable` 生成；`label:` 前缀标识标签列 |
| `definitions(terms, descriptions)` | `deflist` | 术语/定义两个平行向量 |
| `tasklist(items, checked = NULL)` | `tasklist` | `checked` 与 `items` 按位置对应 |
| `footnote(id, text)` | `footnote` | 脚注标识与内容 |
| `markdown(blocks)` / `plainText(blocks)` | — | 返回字符串，不落盘 |
| `render(blocks, file, title, author, toc)` | — | 按扩展名渲染并落盘，返回布尔值 |

逐个签名、块字段与渲染映射见 `references/api-reference.md`。

## 渲染与输出路径

```r
# 文本格式：不需要其它参数
render(blocks, file = here("report.md"));
render(blocks, file = here("report.txt"));
render(blocks, file = here("report.html"), title = "报告标题");

# 文档格式：title / author / toc 只在二进制渲染器中生效
render(blocks, file = here("report.docx"), title = "报告标题", author = "R#", toc = TRUE);
render(blocks, file = here("report.pdf"),  title = "报告标题", author = "R#", toc = TRUE);
```

- `render()` 内部对 `file` 调用 `GetFullPath`，并自动创建父目录；不支持的扩展名会抛出 `NotSupportedException`。
- 文本格式以 UTF-8 **无 BOM** 写入；DOCX/PDF/RTF/XPS 由对应渲染器打包保存。
- `here("x")` 把相对路径解析到**当前脚本所在目录**（`@dir` 注解提供脚本目录）。无参 `here()` 返回脚本目录本身；在程序包内部使用且无 `@dir` 时会回退到当前工作目录并给出警告。传绝对路径时原样返回并提示不生效。
- `here()` 依赖脚本上下文，务必通过 `R#.exe <脚本路径>` 方式运行，不要只靠 `-e` 内联表达式。

更多格式细节见 `references/rendering-and-output.md`。

## 开发流程

1. 确认变更范围：只写 `*.R` 脚本无需编译；若修改了 `Library\base\utils\report.vb`，按 R# SKILL.md 步骤 2 重新构建 `R_system.NET5.slnx` 并核对 `base.dll` 时间戳。
2. 用 `require(report)` 或 `imports "report" from "base"` 引入包，块数组变量避免命名为 `report`。
3. 先用 `markdown()` / `plainText()` 检查内容，再用 `render()` 写目标格式。
4. 需要表格时优先 `table()`；数据源已是 `NumericTable` 时用 `tableOf()`。
5. 用 `App\net10.0\R#.exe` 从运行时目录执行脚本，设置命令超时，检查 `[PASS]` / 退出码 / 生成文件。
6. 回归测试用 `DebugAudit` 记录断言与快照并保存 JSON 报告。

## 已验证的陷阱

- **`link()` 的文字在 markdown/HTML 中为空**：`report.vb` 的 `link(url, text)` 把文本写入 `Block.content`，但渲染器读取的是 `Block.alt`，因此实测输出为 `[](https://scibasic.net/)`。需要可见文字时改用 `raw("[文字](url)")`（markdown 场景）或 `paragraph("[文字](url)")`。
- **变量名遮蔽包名**：`let report = [...]` 之后不能再写 `report::render(...)`；用 `blocks` 等其它变量名。`report_test.R` 因使用无前缀调用，所以不受影响。
- **启动警告不是失败**：`ignore missing script engine module`、`no dll runtime module was found: ...MessagePack/...`、`--debug=none` 仍显示 `debug: logical TRUE` 都属于 R# 运行环境常态；结论以脚本输出和退出码为准。
- **退出码不能单独判定通过**：脚本自行捕获异常时仍可能返回 `0`，断言要显式 `stop()` 或使用 `DebugAudit::failure_count()`。
- **`list_block()` 接收的是字符串向量**：`c(6, 66)` 这类数值向量可转为字符串；`table()` 的 `rows` 必须是“每行一个字符串向量”的锯齿结构。
- **`heading()` 级别裁剪**：传入 `<1` 或 `>6` 会被裁剪到 1–6，不会产生 `#######`。
- **CLR 对象属性读取**：R# 不能通过 `$` 读 CLR 对象属性，需用 `[clr_obj]::property_name`（大小写敏感）。report 包返回的多为字符串/布尔值，通常无需此语法。

## 测试与故障定位

```powershell
cd G:\GCModeller\src\R-sharp\App\net10.0
& ".\R#.exe" "G:\GCModeller\src\R-sharp\skills\rsharp-report-package\assets\report_audit.R" --debug=none
```

- 退出码：`0` 正常，`500` 脚本错误（`stop()` / 语法错误 / CLR 异常），`404` 脚本路径不存在。
- 结果验证要同时检查：控制台 `[PASS]` 结论、`DebugAudit::failure_count()`、产出文件是否存在且非空。
- 常见故障与 DebugAudit 用法见 `references/testing-and-troubleshooting.md`。

## 资源

### references/

| 文件 | 内容 |
| --- | --- |
| `api-reference.md` | `report.vb` 全部 ExportAPI 的签名、参数默认值、对应块类型与渲染行为；`tableOf` 的 `NumericTable` 映射规则。 |
| `rendering-and-output.md` | `render()` 扩展名分派表、`title`/`author`/`toc` 的适用范围、`here()` 与路径处理、文本编码与实测输出。 |
| `testing-and-troubleshooting.md` | R# 脚本运行命令与退出码、`DebugAudit` 断言/报告写法、实测警告与故障排查表。 |

### assets/

| 路径 | 内容 |
| --- | --- |
| `report_demo.R` | 覆盖全部内容块工厂与多种输出格式的完整演示脚本。 |
| `report_audit.R` | 基于 `DebugAudit` 的回归测试脚本，写文本报告与 JSON 审计报告。 |

### 已验证记录

- `report_test.R`：退出码 `0`，生成 `test_report.md` 与 `test_report.docx`。
- `assets/report_demo.R`：退出码 `0`，生成 `test/unitTest/report_demo_out/` 下 md/txt/html/docx 四个文件。
- `assets/report_audit.R`：退出码 `0`，`failureCount = 0`，生成 `test/unitTest/report_audit_out/report_audit.md` 与 `report_audit.json`。

按需用搜索/读取工具加载某个参考文件，不要一次性加载全部。
