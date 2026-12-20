# ============================================================
# R# report package regression audit (DebugAudit)
# 运行：
#   cd G:\GCModeller\src\R-sharp\App\net10.0
#   & ".\R#.exe" "G:\GCModeller\src\R-sharp\skills\rsharp-report-package\assets\report_audit.R" --debug=none
# 产物：test/unitTest/report_audit_out/report_audit.md 与 report_audit.json
# ============================================================

imports "DebugAudit" from "devkit";
require(report);

DebugAudit::reset();

let blocks = [
    heading("Audit Report Title"),
    paragraph("AUDIT-MARKER"),
    hr(),
    list_block(c("one", "two")),
    tasklist(c("done", "todo"), checked = c(TRUE, FALSE)),
    footnote("1", "audit note")
];

let md = markdown(blocks);
let plain = plainText(blocks);

DebugAudit::capture("markdown.text", md);
DebugAudit::capture("plain.text", plain);

DebugAudit::check(md != "", "markdown output is not empty");
DebugAudit::check(plain != "", "plain text output is not empty");
DebugAudit::check(grepl("AUDIT-MARKER", md, fixed = TRUE), "markdown carries audit marker");
DebugAudit::check(grepl("AUDIT-MARKER", plain, fixed = TRUE), "plain text carries audit marker");
DebugAudit::check(grepl("[x] done", plain, fixed = TRUE), "tasklist checked item rendered");

let mdFile = "G:/GCModeller/src/R-sharp/test/unitTest/report_audit_out/report_audit.md";
let ok = render(blocks, file = mdFile);

DebugAudit::check(ok == TRUE, "render returned TRUE");
DebugAudit::check(file.exists(mdFile), "rendered markdown file exists");
DebugAudit::capture("output.file", mdFile);

DebugAudit::save_report("G:/GCModeller/src/R-sharp/test/unitTest/report_audit_out/report_audit.json");
print(DebugAudit::dump());

if (DebugAudit::failure_count() != 0) {
    stop("[FAIL] unexpected audit failures");
}
print("[PASS] report package audit");
