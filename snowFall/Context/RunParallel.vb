#Region "Microsoft.VisualBasic::d2e99bf76733ce4da8e1ee173ba857d6, snowFall\Context\RunParallel.vb"

    ' Author:
    ' 
    '       asuka (amethyst.asuka@gcmodeller.org)
    '       xie (genetics@smrucc.org)
    '       xieguigang (xie.guigang@live.com)
    ' 
    ' Copyright (c) 2018 GPL3 Licensed
    ' 
    ' 
    ' GNU GENERAL PUBLIC LICENSE (GPL3)
    ' 
    ' 
    ' This program is free software: you can redistribute it and/or modify
    ' it under the terms of the GNU General Public License as published by
    ' the Free Software Foundation, either version 3 of the License, or
    ' (at your option) any later version.
    ' 
    ' This program is distributed in the hope that it will be useful,
    ' but WITHOUT ANY WARRANTY; without even the implied warranty of
    ' MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    ' GNU General Public License for more details.
    ' 
    ' You should have received a copy of the GNU General Public License
    ' along with this program. If not, see <http://www.gnu.org/licenses/>.



    ' /********************************************************************************/

    ' Summaries:


    ' Code Statistics:

    '   Total Lines: 354
    '    Code Lines: 270 (76.27%)
    ' Comment Lines: 37 (10.45%)
    '    - Xml Docs: 83.78%
    ' 
    '   Blank Lines: 47 (13.28%)
    '     File Size: 13.86 KB


    ' Class RunSequential
    ' 
    '     Properties: taskExpr
    ' 
    '     Constructor: (+1 Overloads) Sub New
    '     Function: Initialize, taskFactory
    ' 
    ' Class RunParallel
    ' 
    '     Properties: [error], debug, debugPort, master, seqSet
    '                 size, slaveDebug, task, taskNames, worker
    ' 
    '     Constructor: (+2 Overloads) Sub New
    ' 
    '     Function: getSymbol, Initialize, readSymbolSet, setTaskNames, taskFactory
    ' 
    '     Sub: getResult
    ' 
    ' /********************************************************************************/

#End Region

Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Threading
Imports Microsoft.VisualBasic.ApplicationServices
Imports Microsoft.VisualBasic.CommandLine.InteropService.Pipeline
Imports Microsoft.VisualBasic.ComponentModel.Collection
Imports Microsoft.VisualBasic.ComponentModel.DataSourceModel
Imports Microsoft.VisualBasic.Emit.Delegates
Imports Microsoft.VisualBasic.Language
Imports Microsoft.VisualBasic.Language.[Default]
Imports Microsoft.VisualBasic.Linq
Imports snowFall.Context.Cluster
Imports SMRUCC.Rsharp.Development.CodeAnalysis
Imports SMRUCC.Rsharp.Development.Package.File
Imports SMRUCC.Rsharp.Interpreter.ExecuteEngine
Imports SMRUCC.Rsharp.Runtime
Imports SMRUCC.Rsharp.Runtime.Components
Imports SMRUCC.Rsharp.Runtime.Internal.Object
Imports SMRUCC.Rsharp.Runtime.Vectorization
Imports snowFall.Context.RPC
Imports R = snowFall.CLI.Rscript
Imports RInternal = SMRUCC.Rsharp.Runtime.Internal

Public Class RunSequential : Inherits RunParallel

    Public Property taskExpr As Expression

    Private Sub New(clone As RunParallel)
        Call MyBase.New(clone)
    End Sub

    Public Overrides Function taskFactory(index As Integer, t0 As Date) As Object
        Throw New NotImplementedException
    End Function

    Public Overloads Shared Function Initialize(task As Expression,
                                                argv As list,
                                                debug As Boolean,
                                                verbose As Boolean,
                                                compress As Boolean,
                                                env As Environment) As RunParallel

        Dim base = RunParallel.Initialize(task, argv, debug, verbose, compress, env)

        Return New RunSequential(base) With {
            .taskExpr = task
        }
    End Function
End Class

''' <summary>
''' context_analysis -> symbols -> serialization -> parallel_slave
''' </summary>
Public Class RunParallel

    Public Property [error] As Message
    Public Property master As MasterContext
    Public Property seqSet As Dictionary(Of String, Array)
    Public Property taskNames As String()
    Public Property size As Integer
    Public ReadOnly Property worker As R
    ''' <summary>
    ''' the task expression serialization bytes result
    ''' </summary>
    ''' <returns></returns>
    Public Property task As Byte()
    ''' <summary>
    ''' set port number for slave node bootstrap socket
    ''' </summary>
    ''' <returns></returns>
    Public Property debugPort As Integer = -1
    Public Property debug As Boolean = False
    Public Property slaveDebug As Boolean = False

    ''' <summary>
    ''' the remote compute nodes of the distributed parallel computing.
    ''' 
    ''' a empty collection means all of the work process is running on the 
    ''' current local machine.
    ''' </summary>
    ''' <returns></returns>
    Public Property workers As HostSpec() = Nothing
    ''' <summary>
    ''' the address of the master node which is visible by the work nodes
    ''' </summary>
    ''' <returns></returns>
    Public Property masterHost As String = Nothing
    ''' <summary>
    ''' the private key file path of the ssh client
    ''' </summary>
    ''' <returns></returns>
    Public Property sshKey As String = Nothing
    ''' <summary>
    ''' the path of the ``Rscript.dll`` file on the remote compute node
    ''' </summary>
    ''' <returns></returns>
    Public Property remoteRscript As String = Nothing
    ''' <summary>
    ''' the application home directory of the R# runtime on the remote compute node
    ''' </summary>
    ''' <returns></returns>
    Public Property remoteLibPath As String = Nothing
    ''' <summary>
    ''' only print the generated commandline of the work process, and do not start it
    ''' </summary>
    ''' <returns></returns>
    Public Property dryRun As Boolean = False
    ''' <summary>
    ''' the timeout value in milliseconds for waiting the work process connect to
    ''' the bootstrap socket
    ''' </summary>
    ''' <returns></returns>
    Public Property startupTimeoutMs As Integer = 120000
    ''' <summary>
    ''' the launcher of the remote work process
    ''' </summary>
    ''' <returns></returns>
    Public Property launcher As ISlaveLauncher = Nothing

    Protected Sub New(clone As RunParallel)
        Me.error = clone.error
        Me.master = clone.master
        Me.seqSet = clone.seqSet
        Me.taskNames = clone.taskNames
        Me.size = clone.size
        Me.worker = clone.worker
        Me.task = clone.task
        Me.debugPort = clone.debugPort
        Me.debug = clone.debug
        Me.slaveDebug = clone.slaveDebug
        Me.workers = clone.workers
        Me.masterHost = clone.masterHost
        Me.sshKey = clone.sshKey
        Me.remoteRscript = clone.remoteRscript
        Me.remoteLibPath = clone.remoteLibPath
        Me.dryRun = clone.dryRun
        Me.startupTimeoutMs = clone.startupTimeoutMs
        Me.launcher = clone.launcher
    End Sub

    Protected Sub New()
        worker = R.FromEnvironment(App.HOME)

#If NETCOREAPP Then
        worker.SetDotNetCoreDll()
        worker.dotnetcoreApp = True
#End If
    End Sub

    Public Function getSymbol(symbol As GetSymbol) As (hit As Boolean, val As Object)
        If Not seqSet.ContainsKey(symbol.name) Then
            Return Nothing
        Else
            Return (True, seqSet(symbol.name)(symbol.uuid))
        End If
    End Function

    ''' <summary>
    ''' run task on the remote slave node from this function
    ''' </summary>
    ''' <param name="index">
    ''' A zero-based task index
    ''' </param>
    ''' <returns></returns>
    Public Overridable Function taskFactory(index As Integer, t0 As Date) As Object
        Dim result As Object = Nothing
        Dim bootstrap As BootstrapSocket = Nothing
        Dim println = master.env.WriteLineHandler
        ' 轮询分配任务到各个计算节点
        Dim spec As HostSpec = Nothing

        If Not workers.IsNullOrEmpty Then
            spec = workers(index Mod workers.Length)
        End If

        If dryRun Then
            ' 只打印将会被执行的命令行，不真正启动工作进程
            Dim port As Integer = 10000 + index
            Dim taskName As String = If(taskNames.IsNullOrEmpty, "", taskNames(index))
            Dim cli As String

            If spec Is Nothing OrElse spec.IsLocal Then
                cli = worker.GetparallelModeCommandLine(
                    master:=port,
                    host:=masterHost,
                    [delegate]:="Parallel::slave",
                    task:=taskName
                )
            Else
                cli = ClusterPreflight.BuildRemoteCli(
                    rscript:=remoteRscript,
                    masterPort:=port,
                    masterHost:=masterHost,
                    taskName:=taskName,
                    setDllDirectory:=remoteLibPath
                )
            End If

            Call println($"[dry-run] node#{index} -> {If(spec Is Nothing, "localhost", spec.ToString)}")

            If spec Is Nothing OrElse spec.IsLocal Then
                Call println($"         [local] dotnet {cli}")
            Else
                Call println($"         [ssh] {spec.RemoteTarget} {cli}")
            End If

            Return cli
        End If

        Do While True
            bootstrap = New BootstrapSocket(
                uuid:=index,
                master:=master.port,
                closure:=Me.task,
                debugPort:=debugPort,
                debug:=debug,
                slave_debug:=slaveDebug
            ) With {
                .compression = master.compress
            }

            Call Thread.Sleep(500)
            Call master.Register(index, slave:=bootstrap)

            ' 20221024 try to handling of the socket binding error
            ' System.Net.Sockets.SocketException (98): Address already in use
            If Not bootstrap.NotAvaiable Then
                Exit Do
            Else
                bootstrap.Dispose()
            End If
        Loop

        Static AppHome As [Default](Of String) = App.HOME.AsDefault

        Dim tempfile As String = If(debug,
            TempFileSystem.GetAppSysTempFile(".log", $"{App.PID}.{bootstrap.GetHashCode}.{index}", $"task_{index}___-"),
            Nothing
        )
        Dim SetDllDirectory As String = master.env.globalEnvironment.options.getOption("SetDllDirectory") Or
            If(remoteLibPath.StringEmpty, AppHome, remoteLibPath)
        Dim taskNameArg As String = If(taskNames.IsNullOrEmpty, "", taskNames(index))

        If spec Is Nothing OrElse spec.IsLocal Then
            ' 本地多进程模式：通过 dotnet 命令启动新的 R# 进程
            Dim task As String = worker.GetparallelModeCommandLine(
                master:=bootstrap.port,
                host:=masterHost,
                [delegate]:="Parallel::slave",
                redirect_stdout:=tempfile
            )
            Dim SetTaskName As String = If(taskNameArg.StringEmpty, "", $"--task ""{taskNameArg}""")
            Dim process As RunSlavePipeline = worker.CreateSlave($"{task} {SetTaskName} --SetDllDirectory {SetDllDirectory.CLIPath}")

            If debug Then
                Call println(process.ToString)
            End If

            Call bootstrap.Run(process)
        Else
            ' 分布式模式：通过 ssh 在远端物理机上启动工作进程
            Dim cli As String = ClusterPreflight.BuildRemoteCli(
                rscript:=remoteRscript,
                masterPort:=bootstrap.port,
                masterHost:=masterHost,
                taskName:=taskNameArg,
                setDllDirectory:=SetDllDirectory,
                redirect_stdout:=tempfile
            )

            If debug Then
                Call println($"[ssh] {spec.RemoteTarget} {cli}")
            End If

            Call bootstrap.Run(If(launcher, New SshLauncher With {.SshKey = sshKey}), spec, cli, startupTimeoutMs)
        End If

        Call getResult(uuid:=index, result)
        Call println($"get parallel result from node_#{index}! (cost {StringFormats.ReadableElapsedTime(Now - t0)})")

        Return result
    End Function

    Private Sub getResult(uuid As Integer, <Out> ByRef result As Object)
        result = master.pop(uuid)
    End Sub

    ''' <summary>
    ''' 
    ''' </summary>
    ''' <param name="task"></param>
    ''' <param name="argv">
    ''' there are some additional parameter in this object list that can be config:
    ''' 
    ''' 1. ``debug``: set true for open debug mode
    ''' 2. ``master``: set the tcp port of the master node
    ''' 3. ``bootstrap``: set the bootstrap tcp port of the slave node
    ''' 4. ``slaveDebug``: set this option to pause will make the master node pause when run a new salve node for run debug
    ''' </param>
    ''' <param name="debug"></param>
    ''' <param name="env"></param>
    ''' <returns></returns>
    Public Shared Function Initialize(task As Expression,
                                      argv As list,
                                      debug As Boolean,
                                      verbose As Boolean,
                                      compress As Boolean,
                                      env As Environment,
                                      Optional workers As HostSpec() = Nothing,
                                      Optional masterHost As String = Nothing,
                                      Optional sshKey As String = Nothing,
                                      Optional remoteRscript As String = Nothing,
                                      Optional remoteLibPath As String = Nothing,
                                      Optional dryRun As Boolean = False,
                                      Optional preflight As Boolean = True,
                                      Optional startupTimeoutMs As Integer = 120000) As RunParallel

        Dim parallelBase As New MasterContext(
            env:=env,
            verbose:=argv.getValue("debug", env, [default]:=False),
            port:=argv.getValue("master", env, -1)
        ) With {
            .compress = compress
        }
        Dim println = env.WriteLineHandler

        If verbose Then
            Call println("get parallel sequence symbol set.")
        End If

        Dim seqSet As NamedCollection(Of Object)() = readSymbolSet(task, parallelBase, argv, env).ToArray
        Dim checkSize As Integer()
        Dim taskNames As New Dictionary(Of String, String())

        ' 20221221 the size test method is different between
        ' single symbol or multiple symbol
        If seqSet.Length = 1 Then
            checkSize = {seqSet(0).Length}
        Else
            checkSize = seqSet _
                .Select(Function(seq) seq.Length) _
                .Where(Function(l) l <> 1) _
                .ToArray
        End If

        If verbose Then
            Call println($"get ${seqSet.Length} symbol set!")
        End If

        For Each var As NamedCollection(Of Object) In seqSet
            If var.name.StringEmpty AndAlso var.value.Length = 1 AndAlso TypeOf var(Scan0) Is Message Then
                Return DirectCast(var(Scan0), Message)
            ElseIf argv.hasName(var.name) Then
                Dim namelist As String() = Nothing

                If TypeOf argv(var.name) Is list Then
                    namelist = DirectCast(argv(var.name), list).getNames
                ElseIf argv(var.name).GetType.ImplementInterface(Of IDictionary) Then
                    namelist = (From key As Object
                                In DirectCast(argv(var.name), IDictionary).Keys
                                Let str As String = key.ToString
                                Select str).ToArray
                End If

                If (Not namelist.IsNullOrEmpty) AndAlso namelist.Length = checkSize(0) Then
                    Call taskNames.Add(var.name, namelist)
                End If
            End If
        Next

        If verbose Then
            Call println("create symbol list job done! start to serialize task expression to stream data!")
        End If

        Dim taskPayload As New MemoryStream

        Call New Writer(taskPayload).Write(task)
        Call taskPayload.Flush()
        Call taskPayload.Seek(Scan0, SeekOrigin.Begin)

        If verbose Then
            Call println("parallel host object is generated!")
        End If

        If checkSize.Distinct.Count <> 1 Then
            Return RInternal.debug.stop("the sequence size should be equals to each other!", env)
        Else
            Dim seqDict As Dictionary(Of String, Array) = seqSet _
                .ToDictionary(Function(i) i.name,
                              Function(i)
                                  Return DirectCast(i.value, Array)
                              End Function)
            Dim localMaster As String = ClusterPreflight.GetMasterHost(masterHost)

            If Not workers.IsNullOrEmpty AndAlso Not dryRun Then
                If remoteRscript.StringEmpty Then
                    Return RInternal.debug.stop(
                        "the remote R# runtime file path(`rscript`) is required for the distributed parallel!", env)
                End If

                If preflight Then
                    Dim sshLauncher As New SshLauncher With {
                        .SshKey = sshKey,
                        .Verbose = verbose
                    }
                    Dim sharedPaths As String() = ClusterPreflight.CollectLocalPaths(seqDict)

                    If verbose Then
                        Call println($"preflight check for {workers.Length} compute node(s), {sharedPaths.Length} shared input path(s)...")
                    End If

                    Try
                        Call ClusterPreflight.Validate(workers, sshLauncher, remoteRscript, sharedPaths, verbose)
                    Catch ex As Exception
                        Return RInternal.debug.stop(ex, env)
                    End Try
                End If
            End If

            If verbose Then
                For Each node As HostSpec In If(workers, New HostSpec() {})
                    Call println($"compute node: {node}")
                Next

                Call println($"master node address: {localMaster}")
            End If

            Return New RunParallel With {
                .master = parallelBase,
                .seqSet = seqDict,
                .size = checkSize(Scan0),
                .task = taskPayload.ToArray,
                .debugPort = argv.getValue("bootstrap", env, -1),
                .debug = debug,
                .slaveDebug = argv.getValue("slaveDebug", env, False),
                .taskNames = setTaskNames(taskNames),
                .workers = workers,
                .masterHost = localMaster,
                .sshKey = sshKey,
                .remoteRscript = remoteRscript,
                .remoteLibPath = remoteLibPath,
                .dryRun = dryRun,
                .startupTimeoutMs = startupTimeoutMs
            }
        End If
    End Function

    Private Shared Function setTaskNames(namelist As Dictionary(Of String, String())) As String()
        If namelist.IsNullOrEmpty Then
            Return Nothing
        Else
            Dim taskNames As String() = New String(namelist.First.Value.Length - 1) {}
            Dim nameSet = namelist.ToArray

            For i As Integer = 0 To taskNames.Length - 1
#Disable Warning
                taskNames(i) = nameSet _
                    .Select(Function(idx) idx.Value(i)) _
                    .JoinBy("+")
#Enable Warning
                If taskNames(i).StringEmpty Then
                    taskNames(i) = $"task_{i}"
                ElseIf taskNames(i).Length > 32 Then
                    taskNames(i) = Microsoft.VisualBasic.Strings.Mid(taskNames(i), 1, 32) & "..."
                End If

                taskNames(i) = taskNames(i).TrimNewLine("~")
            Next

            Return taskNames
        End If
    End Function

    Private Shared Iterator Function readSymbolSet(task As Expression,
                                                   parallelBase As MasterContext,
                                                   argv As list,
                                                   env As Environment) As IEnumerable(Of NamedCollection(Of Object))

        Dim allSymbols = SymbolAnalysis.GetSymbolReferenceList(task).ToArray
        Dim value As Object
        Dim locals As Index(Of String) = allSymbols _
            .Where(Function(x) x.Description <> "global") _
            .Select(Function(x) x.Name) _
            .Distinct _
            .Indexing
        Dim required = allSymbols _
            .Where(Function(v) v.Description = "global") _
            .Where(Function(v)
                       Return v.Value = PropertyAccess.Readable OrElse v.Value = PropertyAccess.ReadWrite
                   End Function) _
            .GroupBy(Function(v) v.Name) _
            .Select(Function(v) v.First) _
            .ToArray
        Dim seq As IEnumerable(Of Object)

        For Each symbol As NamedValue(Of PropertyAccess) In required
            If Not argv.hasName(symbol.Name) Then
                If Not env.FindFunction(symbol.Name) Is Nothing Then
                    parallelBase.push(symbol.Name, env.FindFunction(symbol.Name).value)
                    Continue For
                ElseIf Not env.FindSymbol(symbol.Name) Is Nothing Then
                    parallelBase.push(symbol.Name, env.FindSymbol(symbol.Name).value)
                    Continue For
                ElseIf RInternal.invoke.getFunction(symbol.Name) IsNot Nothing Then
                    Continue For
                ElseIf symbol.Name Like locals Then
                    Continue For
                End If

                Yield New NamedCollection(Of Object)(Nothing, {Message.SymbolNotFound(env, symbol.Name, TypeCodes.generic)})
            Else
                value = argv.getByName(symbol.Name)
                seq = ObjectSet.GetObjectSet(value, env)

                Yield New NamedCollection(Of Object)(symbol.Name, seq)
            End If
        Next
    End Function

    Public Shared Widening Operator CType(err As Message) As RunParallel
        Return New RunParallel With {.[error] = err}
    End Operator
End Class
