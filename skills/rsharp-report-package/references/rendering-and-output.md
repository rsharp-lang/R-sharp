# 渲染格式、输出路径与实测输出

源码依据：`report.vb` 的 `render`（214–283 行）与 `Utf8` 字段（18 行）；`here()` 实现位于 `R#\Runtime\Internal\internalInvokes\env.vb:740-797`。

## 扩展名分派表

`render()` 取 `file.GetFullPath` 的扩展名（含前导点），按如下规则分派：

| 扩展名 | 渲染路径 | 返回 |
| --- | --- | --- |
| `.md` / `.markdown` | `content.ToMarkdown().SaveTo(path, Utf8)` | `SaveTo` 的布尔结果 |
| `.txt` / `.text` | `content.ToPlainText().SaveTo(path, Utf8)` | `SaveTo` 的布尔结果 |
| `.html` / `.htm` | `content.ToHtml(If(title, path.BaseName)).SaveTo(path, Utf8)` | `SaveTo` 的布尔结果 |
| `.docx` | `New WordRender With {.DocumentTitle=If(title,""), .Author=If(author,""), .TableOfContents=toc}` → `Render` → `Save` | `True` |
| `.pdf` | `New PdfRender`（同上三项）→ `Render` → `Save` | `True` |
| `.rtf` | `New RtfRender`（同上三项）→ `Render` → `Save` | `True` |
| `.xps` / `.oxps` | `New XpsRender`（同上三项）→ `Render` → `Save` | `True` |
| 其它 | `Throw New NotSupportedException` | 异常 |

注意：

- HTML 的 `title` 未提供时使用文件基名（`path.BaseName`），不传 `title` 也能得到合理标题。
- `author`、`toc` 对文本格式无影响；只有二进制格式读取它们。
- 文本格式用 `New UTF8Encoding(encoderShouldEmitUTF8Identifier:=False)` 写入，即 **UTF-8 无 BOM**。
- `path.ParentPath.MakeDir` 会自动创建输出文件的父目录，无需预先 `mkdir`。

## here() 与路径处理

```vbnet
<ExportAPI("here")>
Public Function relative_work_alias(Optional file As String = Nothing,
                                    Optional strict As Boolean? = Nothing,
                                    Optional env As Environment = Nothing) As Object
```

- 无参 `here()`：返回当前脚本所在目录（由 `@dir` 注解提供的 `ScriptFolder`）。
- `here("x.md")`：返回当前脚本目录下 `x.md` 的完整路径。
- 传入以 `/` 或 Windows 盘符开头的绝对路径时，原样返回并打印“not working”警告。
- 在程序包代码内部使用、缺少脚本目录上下文时：默认回退到当前工作目录并警告；`strict=TRUE` 时报错停止。
- 结论：`here()` 依赖"由 `R#.exe <脚本路径>` 启动"的上下文，适合把产物写在脚本旁。

`report_test.R` 中 `here("test_report.md")` 解析到 `G:\GCModeller\src\R-sharp\test\unitTest\test_report.md`。

## 实测输出（report_test.R）

运行命令：

```powershell
cd G:\GCModeller\src\R-sharp\App\net10.0
& ".\R#.exe" "G:\GCModeller\src\R-sharp\test\unitTest\report_test.R" --debug=none
```

退出码 `0`。`markdown(blocks)` 打印：

```markdown
# report demo

paragraph test content

---

- 6
- 66
- 666
- 6666

[](https://scibasic.net/)
```

`plainText(blocks)` 打印：

```text
report demo

paragraph test content

----------

• 6
• 66
• 666
• 6666

https://scibasic.net/
```

生成文件：

| 文件 | 说明 |
| --- | --- |
| `test_report.md` | UTF-8 无 BOM，内容与上面 markdown 输出一致（103 字节） |
| `test_report.docx` | Word 文档，约 3.5 KB |

## 链接文字为空的原因与规避

`report.vb:78-83` 的 `link()`：

```vbnet
Return New Block With {
    .type = "link",
    .url = url,
    .content = If(text, url)
}
```

而 markdown 渲染器读取 `Block.alt` 作为显示文字，纯文本渲染器在 `alt` 为空时退化为输出 `url`。因此传入的 `text` 参数不会出现在 markdown / HTML 输出中：`link("https://scibasic.net/", "scibasic.net framework")` → `[](https://scibasic.net/)`。

规避方式（按目标格式选择）：

```r
# markdown：直接嵌入 markdown 链接 markup
raw("[scibasic.net framework](https://scibasic.net/)");

# 纯文本/二进制文档：写成普通段落，渲染为 "[文字](url)"
paragraph("[scibasic.net framework](https://scibasic.net/)");
```

## 运行时工作目录要求

`R#.exe` 的原生 dll、`R#.runtimeconfig.json` 与依赖解析都相对 `App\net10.0`，必须：

```powershell
cd G:\GCModeller\src\R-sharp\App\net10.0
& ".\R#.exe" "<脚本绝对路径>" --debug=none
```

在其它目录执行会因找不到原生库失败。`--debug=none` 仍会令 `Rscript.debug=TRUE`，控制台会显示初始化信息与警告，这不代表脚本失败。脚本没有内置超时，长时间计算需自行设置命令超时。
