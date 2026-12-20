Imports System.Text
Imports Microsoft.VisualBasic.ApplicationServices.Report
Imports Microsoft.VisualBasic.CommandLine.Reflection
Imports Microsoft.VisualBasic.Data
Imports Microsoft.VisualBasic.MIME.application.pdf
Imports Microsoft.VisualBasic.MIME.Office.WordDocument
Imports Microsoft.VisualBasic.MIME.OpenXPS
Imports Microsoft.VisualBasic.MIME.RTF
Imports Microsoft.VisualBasic.Scripting.MetaData
Imports SMRUCC.Rsharp.Runtime
Imports SMRUCC.Rsharp.Runtime.Components
Imports SMRUCC.Rsharp.Runtime.Internal.[Object]
Imports SMRUCC.Rsharp.Runtime.Interop

<Package("report")>
Public Module report

    ReadOnly Utf8 As New UTF8Encoding(encoderShouldEmitUTF8Identifier:=False)

    ' ======================================================== 内容块工厂

    ''' <summary>标题块，级别 1-6。</summary>
    ''' 
    <ExportAPI("heading")>
    Public Function heading(text As String, Optional level As Integer = 1) As Block
        Return New Block With {
            .type = "heading",
            .level = If(level < 1, 1, If(level > 6, 6, level)),
            .content = text
        }
    End Function

    ''' <summary>段落块。</summary>
    ''' 
    <ExportAPI("paragraph")>
    Public Function paragraph(text As String) As Block
        Return New Block With {.type = "paragraph", .content = text}
    End Function

    ''' <summary>代码块。</summary>
    ''' 
    <ExportAPI("code")>
    Public Function code(text As String, Optional language As String = "vbnet") As Block
        Return New Block With {.type = "code", .content = text, .language = language}
    End Function

    ''' <summary>列表块；<paramref name="ordered"/> 为 True 时输出有序列表。</summary>
    ''' 
    <ExportAPI("list_block")>
    Public Function listblock(items As String(), Optional ordered As Boolean = False) As Block
        Return New Block With {.type = "list", .items = items, .ordered = ordered}
    End Function

    ''' <summary>引用块。</summary>
    ''' 
    <ExportAPI("blockquote")>
    Public Function blockquote(text As String) As Block
        Return New Block With {.type = "blockquote", .content = text}
    End Function

    ''' <summary>分隔线。</summary>
    ''' 
    <ExportAPI("hr")>
    Public Function hr() As Block
        Return New Block With {.type = "hr"}
    End Function

    ''' <summary>原样嵌入的 html 片段（不会被转义）。</summary>
    ''' 
    <ExportAPI("raw")>
    Public Function raw(html As String) As Block
        Return New Block With {.type = "html", .content = html}
    End Function

    ''' <summary>链接块。</summary>
    ''' 
    <ExportAPI("link")>
    Public Function link(url As String, Optional text As String = Nothing) As Block
        Return New Block With {
            .type = "link",
            .url = url,
            .content = If(text, url)
        }
    End Function

    ''' <summary>图片块；<paramref name="url"/> 必须是磁盘上存在的图片路径或可访问的 URL。</summary>
    ''' 
    <ExportAPI("image")>
    Public Function image(url As String, Optional alt As String = Nothing, Optional title As String = Nothing) As Block
        Return New Block With {
            .type = "image",
            .url = url,
            .alt = If(alt, ""),
            .title = title
        }
    End Function

    ''' <summary>数学公式块（latex 文本）。</summary>
    ''' 
    <ExportAPI("math")>
    Public Function math(latex As String) As Block
        Return New Block With {.type = "math", .content = latex}
    End Function

    ''' <summary>表格块。</summary>
    ''' 
    <ExportAPI("table")>
    Public Function table(headers As String(), rows As String()(), Optional alignments As String() = Nothing) As Block
        Return New Block With {
            .type = "table",
            .headers = headers,
            .rows = rows,
            .alignments = alignments
        }
    End Function

    ''' <summary>
    ''' 由统一二维表生成表格块（行名作为第一列、标签列以 ``label:`` 前缀出现在表头）。
    ''' </summary>
    ''' 
    <ExportAPI("tableOf")>
    Public Function tableOf(source As NumericTable, Optional maxRows As Integer = -1) As Block
        If source Is Nothing OrElse source.nsamples = 0 Then
            Return table({"empty"}, New String()() {New String() {"-"}})
        End If

        Dim n As Integer = source.nsamples
        If maxRows > 0 AndAlso n > maxRows Then
            n = maxRows
        End If

        Dim headers As New List(Of String) From {""}
        Call headers.AddRange(source.featureNames)
        ' a table may carry no label column at all (e.g. a feature selection result)
        Call headers.AddRange(If(source.labelNames, New String() {}).Select(Function(name) "label:" & name))

        Dim rows(n - 1)() As String

        For i As Integer = 0 To n - 1
            Dim cells As New List(Of String) From {source.GetRowName(i)}

            For Each v As Double In source.features(i)
                Call cells.Add(FormatValue(v))
            Next

            If source.labels IsNot Nothing Then
                For Each v As Double In source.labels(i)
                    Call cells.Add(FormatValue(v))
                Next
            End If

            rows(i) = cells.ToArray
        Next

        Return table(headers.ToArray, rows,
                     Enumerable.Repeat("left", 1).Concat(Enumerable.Repeat("right", headers.Count - 1)).ToArray)
    End Function

    Private Function FormatValue(v As Double) As String
        If Double.IsNaN(v) Then
            Return "NA"
        End If

        Return v.ToString("G6")
    End Function

    ''' <summary>术语/定义块。</summary>
    <ExportAPI("definitions")>
    Public Function definitions(terms As String(), descriptions As String()) As Block
        Return New Block With {.type = "deflist", .terms = terms, .definitions = descriptions}
    End Function

    ''' <summary>任务列表块。</summary>
    ''' 
    <ExportAPI("tasklist")>
    Public Function tasklist(items As String(), Optional checked As Boolean() = Nothing) As Block
        Return New Block With {.type = "tasklist", .items = items, .checked = checked}
    End Function

    ''' <summary>脚注块。</summary>
    ''' 
    <ExportAPI("footnote")>
    Public Function footnote(id As String, text As String) As Block
        Return New Block With {.type = "footnote", .id = id, .content = text}
    End Function

    ' ======================================================== 渲染

    ''' <summary>渲染为 markdown 文本。</summary>
    ''' 
    <ExportAPI("markdown")>
    Public Function markdown(blocks As Block()) As String
        Return If(blocks, New Block() {}).ToMarkdown
    End Function

    ''' <summary>渲染为纯文本（去掉所有标记）。</summary>
    ''' 
    <ExportAPI("plainText")>
    Public Function plainText(blocks As Block()) As String
        Return If(blocks, New Block() {}).ToPlainText
    End Function

    ''' <summary>
    ''' 把内容块渲染成目标文档并落盘，返回文件的绝对路径。
    ''' <para>
    ''' 支持的扩展名：<c>.md</c> / <c>.markdown</c> / <c>.txt</c> / <c>.html</c> /
    ''' <c>.docx</c> / <c>.pdf</c> / <c>.rtf</c> / <c>.xps</c> / <c>.oxps</c>。
    ''' </para>
    ''' </summary>
    ''' <param name="blockSet">
    ''' a collection of the report <see cref="Block"/>
    ''' </param>
    ''' 
    <ExportAPI("render")>
    <RApiReturn(TypeCodes.boolean)>
    Public Function render(<RRawVectorArgument(GetType(Block))> blockSet As Object, file As String,
                           Optional title As String = Nothing,
                           Optional author As String = Nothing,
                           Optional toc As Boolean = False,
                           Optional env As Environment = Nothing) As Object

        Dim path As String = file.GetFullPath
        Dim content As Block()
        Dim ext As String = path.ExtensionSuffix(dotPrefix:=True)
        Dim list As PipeIterator(Of Block) = pipeline.Stream(Of Block)(blockSet, env)

        If list.isError Then
            Return list.getError
        Else
            content = list.ToArray
        End If

        Call path.ParentPath.MakeDir

        Select Case ext
            Case ".md", ".markdown"
                Return content.ToMarkdown.SaveTo(path, Utf8)
            Case ".txt", ".text"
                Return content.ToPlainText.SaveTo(path, Utf8)
            Case ".html", ".htm"
                Return content.ToHtml(If(title, path.BaseName)).SaveTo(path, Utf8)
            Case ".docx"
                Dim renderer As New WordRender With {
                    .DocumentTitle = If(title, ""),
                    .Author = If(author, ""),
                    .TableOfContents = toc
                }

                Call renderer.Render(content)
                Call renderer.Save(path)
            Case ".pdf"
                Dim renderer As New PdfRender With {
                    .DocumentTitle = If(title, ""),
                    .Author = If(author, ""),
                    .TableOfContents = toc
                }

                Call renderer.Render(content)
                Call renderer.Save(path)
            Case ".rtf"
                Dim renderer As New RtfRender With {
                    .DocumentTitle = If(title, ""),
                    .Author = If(author, ""),
                    .TableOfContents = toc
                }

                Call renderer.Render(content)
                Call renderer.Save(path)
            Case ".xps", ".oxps"
                Dim renderer As New XpsRender With {
                    .DocumentTitle = If(title, ""),
                    .Author = If(author, ""),
                    .TableOfContents = toc
                }

                Call renderer.Render(content)
                Call renderer.Save(path)
            Case Else
                Throw New NotSupportedException($"the report format '{ext}' of '{path}' is not supported; use md/html/txt/docx/pdf/rtf/xps")
        End Select

        Return True
    End Function

End Module
