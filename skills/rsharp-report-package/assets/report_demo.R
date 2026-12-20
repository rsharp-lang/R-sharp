# ============================================================
# R# report package demo
# 运行：
#   cd G:\GCModeller\src\R-sharp\App\net10.0
#   & ".\R#.exe" "G:\GCModeller\src\R-sharp\skills\rsharp-report-package\assets\report_demo.R" --debug=none
# 前置：report 位于 base.dll，运行时自动加载；只运行脚本无需编译。
# ============================================================

require(report);

print(here());

let blocks = [
    heading("R# report 包演示", level = 1),
    paragraph("内容块数组可以统一渲染为 markdown、纯文本、HTML 与多种文档格式。"),
    heading("二级标题", level = 2),
    code("print(markdown(blocks));", language = "r"),
    blockquote("引用块：多行内容按行渲染。"),
    list_block(c("第一项", "第二项")),
    list_block(c("step 1", "step 2"), ordered = TRUE),
    tasklist(c("已完成", "未完成"), checked = c(TRUE, FALSE)),
    definitions(c("R#", "Block"), c("R 语言解释器", "报告内容块模型")),
    math("E = mc^2"),
    footnote("1", "脚注内容"),
    hr(),
    raw("[scibasic.net framework](https://scibasic.net/)"),
    paragraph("正文段落。")
];

print(markdown(blocks));
cat("\n\n\n");
print(plainText(blocks));

let out = "G:/GCModeller/src/R-sharp/test/unitTest/report_demo_out/";

render(blocks, file = paste0(out, "report_demo.md"));
render(blocks, file = paste0(out, "report_demo.txt"));
render(blocks, file = paste0(out, "report_demo.html"), title = "R# report 演示");
render(blocks, file = paste0(out, "report_demo.docx"), title = "R# report 演示", author = "R#", toc = TRUE);

print("[PASS] report demo rendered to md/txt/html/docx");
