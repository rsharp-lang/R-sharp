require(report);

let report = [

	heading("report demo"),
	paragraph("paragraph test content"),
	hr(),
	list_block(c(6,66,666,6666)),
	link("https://scibasic.net/","scibasic.net framework")

];

print(markdown(report));
cat("\n\n\n\n\n\n");
print(plainText(report));

# here means the direcotry of current script where it is

render(report, file = here("test_report.md"));
render(report, file = here("test_report.docx"));