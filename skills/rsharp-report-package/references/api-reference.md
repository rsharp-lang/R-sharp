# report 包 ExportAPI 参考

源码：`G:\GCModeller\src\R-sharp\Library\base\utils\report.vb`（`<Package("report")> Public Module report`）。下表行号均指该文件。所有 API 都通过 `require(report)` 直接调用，或 `imports "report" from "base"` 后加 `report::` 前缀调用。

## 内容块工厂

| R# API | VB 签名（行号） | 生成的块 | 行为与默认值 |
| --- | --- | --- | --- |
| `heading` | `heading(text As String, Optional level As Integer = 1) As Block`（24–31） | `{type="heading", level, content=text}` | `level<1` → 1；`level>6` → 6。 |
| `paragraph` | `paragraph(text As String) As Block`（35–38） | `{type="paragraph", content}` | 普通正文。 |
| `code` | `code(text As String, Optional language As String = "vbnet") As Block`（42–45） | `{type="code", content, language}` | 默认语言 `vbnet`；markdown 渲染为围栏代码块，可传 `""` 去掉语言标记。 |
| `list_block` | `listblock(items As String(), Optional ordered As Boolean = False) As Block`（49–52） | `{type="list", items, ordered}` | R# 导出名为 `list_block`，VB 函数名是 `listblock`。 |
| `blockquote` | `blockquote(text As String) As Block`（56–59） | `{type="blockquote", content}` | 多行内容按行加引用前缀。 |
| `hr` | `hr() As Block`（63–66） | `{type="hr"}` | 无参数。 |
| `raw` | `raw(html As String) As Block`（70–73） | `{type="html", content}` | 原样嵌入；HTML 渲染器不转义，纯文本渲染器剥离标签。 |
| `link` | `link(url As String, Optional text As String = Nothing) As Block`（77–84） | `{type="link", url, content=If(text, url)}` | 注意：文字写入 `content`，而渲染器读取 `alt`，所以文字常显示为空。 |
| `image` | `image(url As String, Optional alt As String = Nothing, Optional title As String = Nothing) As Block`（88–96） | `{type="image", url, alt=If(alt,""), title}` | DOCX/PDF/RTF/XPS 要求 url 是存在的本地文件；HTML 保留原始字符串。 |
| `math` | `math(latex As String) As Block`（100–103） | `{type="math", content=latex}` | LaTeX 文本；HTML 输出 `$$...$$`，二进制格式多作为 `latex` 代码块。 |
| `table` | `table(headers As String(), rows As String()(), Optional alignments As String() = Nothing) As Block`（107–115） | `{type="table", headers, rows, alignments}` | `rows` 是锯齿数组：每一行是一个 `String()`。`alignments` 每项取 `left`/`center`/`right`。 |
| `tableOf` | `tableOf(source As NumericTable, Optional maxRows As Integer = -1) As Block`（121–157） | `{type="table", ...}` | 见下节“tableOf 映射规则”。 |
| `definitions` | `definitions(terms As String(), descriptions As String()) As Block`（168–171） | `{type="deflist", terms, definitions}` | 两个向量按位置配对。 |
| `tasklist` | `tasklist(items As String(), Optional checked As Boolean() = Nothing) As Block`（175–178） | `{type="tasklist", items, checked}` | `checked` 与 `items` 位置对应；`Nothing` 表示全部未勾选。 |
| `footnote` | `footnote(id As String, text As String) As Block`（182–185） | `{type="footnote", id, content}` | 脚注编号与正文。 |

## 文本渲染 API

| R# API | VB 签名（行号） | 返回 | 说明 |
| --- | --- | --- | --- |
| `markdown` | `markdown(blocks As Block()) As String`（191–194） | markdown 字符串 | 调用 `If(blocks, New Block(){})...ToMarkdown()`；`Nothing` 视为空数组。 |
| `plainText` | `plainText(blocks As Block()) As String`（198–201） | 纯文本字符串 | 调用 `ToPlainText()`，去掉所有标记；`raw` 块的 HTML 标签会被剥离。 |

这两个 API 只返回字符串，不写文件。需要落盘时用 `render()` 传 `.md` / `.txt` 扩展名，或自行用 R# 的文件写入 API。

## 落盘渲染 API

```vbnet
<ExportAPI("render")>
<RApiReturn(TypeCodes.boolean)>
Public Function render(<RRawVectorArgument(GetType(Block))> blockSet As Object,
                       file As String,
                       Optional title As String = Nothing,
                       Optional author As String = Nothing,
                       Optional toc As Boolean = False,
                       Optional env As Environment = Nothing) As Object
```

源码 214–283 行。执行顺序：

1. `file.GetFullPath` 得到绝对路径，并用 `ExtensionSuffix(dotPrefix:=True)` 取扩展名。
2. `pipeline.Stream(Of Block)(blockSet, env)` 把 R# 传入的块序列（向量/list）流化为 `Block()`；出错时返回错误对象。
3. `path.ParentPath.MakeDir` 自动创建父目录。
4. 按扩展名分派渲染器（详见 `rendering-and-output.md`），返回布尔结果（文本格式为 `SaveTo` 的返回值，二进制格式显式 `Return True`）。
5. 未知扩展名抛出 `NotSupportedException`，提示使用 `md/html/txt/docx/pdf/rtf/xps`。

`title` 用于 HTML `<title>` 及 DOCX/PDF/RTF/XPS 的 `DocumentTitle`；`author` 与 `toc` 只作用于二进制渲染器（`.docx` / `.pdf` / `.rtf` / `.xps` / `.oxps`）。

## tableOf 映射规则

`tableOf(source As NumericTable, maxRows = -1)`（121–157）：

- `source Is Nothing` 或 `nsamples = 0` → 退化表格：`headers = {"empty"}`、一行 `{"-"}`。
- `n = nsamples`；`maxRows > 0` 且 `n > maxRows` 时截断到 `maxRows`。
- 表头：`""`（行名列）+ `featureNames` + 每个 `labelNames` 项前缀 `label:` 的列名。没有标签列时该部分为空。
- 每行：`GetRowName(i)` + `features(i)` 逐项 `FormatValue` + `labels(i)`（若存在）逐项 `FormatValue`。
- `FormatValue(v)`：`Double.IsNaN` → `"NA"`，否则 `v.ToString("G6")`（159–165 行）。
- 对齐方式：第一列 `left`，其余列 `right`。

## 块类型与渲染器兼容性

`report.vb` 的工厂只生成规范类型名；底层 `Block` 渲染器（`Microsoft.VisualBasic.ApplicationServices.Report`，详见 sciBASIC# 的 `scibasic-report-rendering` skill）对 `type` 大小写不敏感，并接受别名：`heading`/`h`、`paragraph`/`p`、`list`/`li`、`image`/`img`、`link`/`a`、`hr`/`horizontal-rule`、`math`/`equation`/`latex`、`tasklist`/`todo`、`footnote`/`note`、`deflist`/`dl`、`html`/`raw` 等。`link` 的显示文字取自 `alt`，`image` 的说明文字也取自 `alt`。
