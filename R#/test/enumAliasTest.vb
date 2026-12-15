Imports System.ComponentModel
Imports System.Linq
Imports System.Reflection
Imports Microsoft.VisualBasic.ApplicationServices.Debugging
Imports Microsoft.VisualBasic.ComponentModel.DataSourceModel
Imports SMRUCC.Rsharp.Interpreter
Imports SMRUCC.Rsharp.Runtime.Internal.Object.Converts
Imports SMRUCC.Rsharp.Runtime.Interop

Module enumAliasTest

    Enum AliasedAlgorithm
        <EnumNames("nsga-ii", "ga")> NSGA2 = 1
        <EnumNames("moea/d")> <Description("multi objective")> MOEAD = 2
        <EnumNames("moead", "multi objective")> SPEA2 = 3
        <EnumNames("dup", "dup2")> FIRST = 4
        <EnumNames("dup")> SECOND = 5
    End Enum

    Public lastResolved As AliasedAlgorithm

    Public Function enumAliasCapture(value As AliasedAlgorithm) As Integer
        lastResolved = value
        Return CInt(value)
    End Function

    Function Main() As Integer
        Call DebugAudit.Reset()

        Dim type As Type = GetType(AliasedAlgorithm)
        Dim [enum] As REnum = REnum.GetEnumList(type)

        Call DebugAudit.AreEqual(Of AliasedAlgorithm)(
            AliasedAlgorithm.NSGA2,
            DirectCast(RCType.CastToEnum("nsga-ii", type, Nothing), AliasedAlgorithm),
            "alias string cast")
        Call DebugAudit.AreEqual(Of AliasedAlgorithm)(
            AliasedAlgorithm.NSGA2,
            DirectCast(RCType.CastToEnum("NSGA-II", type, Nothing), AliasedAlgorithm),
            "alias cast is case insensitive")
        Call DebugAudit.AreEqual(Of AliasedAlgorithm)(
            AliasedAlgorithm.MOEAD,
            DirectCast(RCType.CastToEnum("multi objective", type, Nothing), AliasedAlgorithm),
            "description cast")
        Call DebugAudit.AreEqual(Of AliasedAlgorithm)(
            AliasedAlgorithm.MOEAD,
            DirectCast([enum].GetByName("moead"), AliasedAlgorithm),
            "canonical name takes precedence over alias")
        Call DebugAudit.AreEqual(Of AliasedAlgorithm)(
            AliasedAlgorithm.FIRST,
            DirectCast([enum].GetByName("dup"), AliasedAlgorithm),
            "first declared duplicate alias wins")
        Call DebugAudit.AreEqual(Of AliasedAlgorithm)(
            AliasedAlgorithm.FIRST,
            DirectCast([enum].GetByName("DUP2"), AliasedAlgorithm),
            "second alias of same member resolves")
        Call DebugAudit.AreEqual(Of Long)(2L, [enum].IntValue("moea/d"), "alias integer value")
        Call DebugAudit.AreEqual(Of Integer)(6, [enum].values.Count(), "aliases are not added to enum values")
        Call DebugAudit.Test(Not [enum].hasName("unknown"), "unknown name is not resolved")

        Dim R As New RInterpreter With {.debug = False}
        Dim method As MethodInfo = GetType(enumAliasTest).GetMethod(NameOf(enumAliasCapture))

        Call R.Add("enumAliasCapture", method, target:=Nothing)
        Call R.Evaluate("enumAliasCapture('nsga-ii')")
        Call DebugAudit.AreEqual(Of AliasedAlgorithm)(AliasedAlgorithm.NSGA2, lastResolved, "R# alias argument")

        Call R.Evaluate("enumAliasCapture('MOEAD')")
        Call DebugAudit.AreEqual(Of AliasedAlgorithm)(AliasedAlgorithm.MOEAD, lastResolved, "R# canonical argument")

        Call R.Evaluate("enumAliasCapture(1)")
        Call DebugAudit.AreEqual(Of AliasedAlgorithm)(AliasedAlgorithm.NSGA2, lastResolved, "R# integer argument")

        Dim report As String = IO.Path.Combine(AppContext.BaseDirectory, "enum_alias_test_report.json")

        Call DebugAudit.SaveReport(report)
        Call Console.WriteLine(DebugAudit.Dump(includeRecords:=False))
        Call Console.WriteLine($"report: {report}")
        Call Console.WriteLine($"failures: {DebugAudit.FailureCount}")

        Return If(DebugAudit.FailureCount = 0, 0, 1)
    End Function
End Module
