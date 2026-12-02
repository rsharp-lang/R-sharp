#Region "Microsoft.VisualBasic::b522a0de8887b822959ac2d759212659, snowFall\Context\RPC\BootstrapSocket.vb"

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

    '   Total Lines: 271
    '    Code Lines: 159 (58.67%)
    ' Comment Lines: 68 (25.09%)
    '    - Xml Docs: 54.41%
    ' 
    '   Blank Lines: 44 (16.24%)
    '     File Size: 9.65 KB


    '     Class BootstrapSocket
    ' 
    '         Properties: compression, NotAvaiable, port
    ' 
    '         Constructor: (+1 Overloads) Sub New
    ' 
    '         Function: folk, NodeSetup, Run, stopSocket, ToString
    ' 
    '         Sub: (+2 Overloads) Dispose, Kill, setStatus, startAsync
    ' 
    ' 
    ' /********************************************************************************/

#End Region

Imports System.Runtime.CompilerServices
Imports System.Threading
Imports Darwinism.HPC.Parallel
Imports Darwinism.IPC.Networking.Protocols.Reflection
Imports Darwinism.IPC.Networking.Tcp
Imports Microsoft.VisualBasic.CommandLine.InteropService.Pipeline
Imports Microsoft.VisualBasic.Parallel
Imports snowFall.Context.Cluster

Namespace Context.RPC

    <Protocol(GetType(Protocols))>
    Public Class BootstrapSocket : Implements IDisposable

        Public ReadOnly Property port As Integer
            <MethodImpl(MethodImplOptions.AggressiveInlining)>
            Get
                Return socket.LocalPort
            End Get
        End Property

        ReadOnly socket As TcpServicesSocket
        ReadOnly closure As Byte()
        ReadOnly uuid As Integer
        ReadOnly masterPort As Integer
        ReadOnly is_debug As Boolean = False
        ReadOnly slave_debug As Boolean = False

        Dim [stop] As Boolean = False
        Dim status2 As String
        ''' <summary>
        ''' is the work process is connected to this bootstrap socket and the run
        ''' environment is initialized successfully?
        ''' </summary>
        Dim _initialized As Boolean = False

        Private disposedValue As Boolean

        ''' <summary>
        ''' error during start the socket, most error:
        ''' 
        ''' ```
        ''' System.Net.Sockets.SocketException (98): Address already in use
        ''' ```
        ''' </summary>
        ''' <returns></returns>
        Public ReadOnly Property NotAvaiable As Boolean = False

        Public Property compression As Boolean = True

        ''' <summary>
        ''' is the work process is connected to this bootstrap socket and the run
        ''' environment is initialized successfully?
        ''' </summary>
        ''' <returns></returns>
        Public ReadOnly Property Initialized As Boolean
            Get
                Return _initialized
            End Get
        End Property

        ''' <summary>
        ''' Create a new socket and start the tcp socket services
        ''' </summary>
        ''' <param name="uuid"></param>
        ''' <param name="master"></param>
        ''' <param name="closure"></param>
        ''' <param name="debugPort">
        ''' [debug_only] the tcp port of this services socket.
        ''' </param>
        ''' <param name="debug"></param>
        ''' <remarks>
        ''' test is error or not on socket start via the property <see cref="NotAvaiable"/>.
        ''' </remarks>
        Sub New(uuid As Integer, master As Integer, closure As Byte(),
                Optional debugPort As Integer = -1,
                Optional debug As Boolean = False,
                Optional slave_debug As Boolean = False)

            Dim protocol As DataRequestHandler = AddressOf New ProtocolHandler(Me).HandleRequest
            Dim tcpPort As Integer

            Me.masterPort = master
            Me.uuid = uuid
            Me.closure = closure
            Me.slave_debug = slave_debug

            is_debug = debugPort > 0 OrElse debug

            ' loop until the socket run success?
            tcpPort = If(debugPort > 0, debugPort, IPCSocket.GetFirstAvailablePort)
            socket = New TcpServicesSocket(tcpPort) With {.KeepsAlive = False}
            socket.ResponseHandler = protocol

            Call New Thread(AddressOf startAsync).Start()
            Call Thread.Sleep(300)
            Call setStatus("initialized")
        End Sub

        Private Sub startAsync()
            Try
                socket.Run()
                _NotAvaiable = False
            Catch ex As Exception
                _NotAvaiable = True
            End Try
        End Sub

        Public Overrides Function ToString() As String
            Return $"[{uuid}] [{status2}] {socket}"
        End Function

        Private Sub setStatus(text As String)
            status2 = text

            If is_debug Then
                Call VBDebugger.EchoLine(ToString)
            End If
        End Sub

        ''' <summary>
        ''' run the work process on the current local machine.
        ''' 
        ''' this is the legacy api which is used by the local machine parallel computing.
        ''' </summary>
        ''' <param name="process"></param>
        ''' <returns></returns>
        Public Function Run(process As RunSlavePipeline) As RunSlavePipeline
            Call Run(New LocalLauncher(), Nothing, process.Arguments, 120000)
            Return process
        End Function

        ''' <summary>
        ''' run the work process of the target compute node, and then wait for the job done.
        ''' </summary>
        ''' <param name="launcher">the process launcher, ``nothing`` means the local machine</param>
        ''' <param name="spec">the target compute node, ``nothing`` means the local machine</param>
        ''' <param name="cli">the commandline which is running on the target node</param>
        ''' <param name="startupTimeoutMs">
        ''' the timeout value in milliseconds for waiting the work process connect to this
        ''' bootstrap socket. this timeout is only applied to the startup handshake, and it
        ''' will be disabled after the run environment is initialized, so that the long time
        ''' computation task will not be killed by this timeout.
        ''' </param>
        ''' <returns></returns>
        Public Function Run(launcher As ISlaveLauncher,
                            spec As HostSpec,
                            cli As String,
                            Optional startupTimeoutMs As Integer = 120000) As Process

            Dim task As Process = folk(launcher, spec, cli)
            Dim deadline As Date = Now.AddMilliseconds(If(startupTimeoutMs <= 0, 120000, startupTimeoutMs))

            ' wait at this loop for wait slave node
            ' initialize execute context environment
            ' job done
            Do While Not [stop]
                Call Thread.Sleep(100)

                Try
                    ' 20221024
                    ' System.InvalidOperationException: No process is associated with this object.
                    If task.HasExited Then
                        Exit Do
                    ElseIf _initialized Then
                        ' the work process is connected and the task is running now:
                        ' the startup timeout should not be applied to the task running
                        deadline = DateTime.MaxValue
                    End If
                Catch ex As Exception
                    ' the task is already been exited
                    ' break the loop directly when this
                    ' error occurs
                    Exit Do
                End Try

                If Not _initialized AndAlso Now > deadline Then
                    Call Kill()

                    Throw New TimeoutException(
                        $"the work process on '{If(spec Is Nothing, "localhost", spec.ToString)}' is not connected to the bootstrap socket " &
                        $"in {startupTimeoutMs}ms! please check the ssh connection, the firewall rule and the master node address.")
                End If
            Loop

            If slave_debug Then
                Call App.Pause()
            End If

            If Not _initialized Then
                Call Console.Error.WriteLine(
                    $"[snowFall] the work process on '{If(spec Is Nothing, "localhost", spec.ToString)}' is exited before the run " &
                    $"environment is initialized! bootstrap_port={port}")
            End If

            Try
                Call socket.Dispose()
            Catch ex As Exception
            Finally
                Call Thread.Sleep(200)
            End Try

            ' wait job done of running slave task
            Call waitExit(task)
            Call setStatus("job done!")

            Return task
        End Function

        Private Function folk(launcher As ISlaveLauncher, spec As HostSpec, cli As String) As Process
            If launcher Is Nothing Then
                launcher = New LocalLauncher()
            End If

            Call setStatus("folk and wait slave node initializing")

            If is_debug Then
                Call VBDebugger.EchoLine($" -> [{launcher}] {If(spec Is Nothing, "localhost", spec.ToString)} {cli}")
            End If

            Dim process As Process = launcher.Start(spec, cli)

            If process Is Nothing Then
                Throw New InvalidOperationException(
                    $"unable to start the work process on '{If(spec Is Nothing, "localhost", spec.ToString)}'!")
            End If

            Return process
        End Function

        Private Sub waitExit(task As Process)
            Call setStatus("wait task running")

            Try
                Do While Not task.HasExited
                    Call Thread.Sleep(100)
                Loop
            Catch ex As Exception
                ' 20221024
                ' the process object is closed
                ' so may throw exception
                ' exit from here directly!
            End Try
        End Sub

        Public Sub Kill()
            ' Call App.Pause()

            Me.stop = True

            Try
                Me.socket.Dispose()
            Catch ex As Exception

            End Try
        End Sub

        ''' <summary>
        ''' 2. and then send signal to notify this socket that 
        ''' slave node has been initialized, and then shutdown
        ''' this socket
        ''' 
        ''' 3. the slave node run task and request data from
        ''' the remote environment
        ''' </summary>
        ''' <param name="request"></param>
        ''' <param name="remoteAddress"></param>
        ''' <returns></returns>
        <Protocol(Protocols.Stop)>
        Public Function stopSocket(request As RequestStream, remoteAddress As System.Net.IPEndPoint) As BufferPipe
            Call Me.Kill()
            Return New DataPipe("OK")
        End Function

        ''' <summary>
        ''' 1. the node run environment setup and initialization 
        ''' at first via request this method
        ''' </summary>
        ''' <param name="request"></param>
        ''' <param name="remoteAddress"></param>
        ''' <returns></returns>
        <Protocol(Protocols.Initialize)>
        Public Function NodeSetup(request As RequestStream, remoteAddress As System.Net.IPEndPoint) As BufferPipe
            _initialized = True

            Call setStatus("work process connected")

            Dim payload As New List(Of Byte)

            Call payload.AddRange(BitConverter.GetBytes(uuid))
            Call payload.AddRange(BitConverter.GetBytes(masterPort))
            Call payload.Add(CByte(If(compression, 1, 0)))
            Call payload.AddRange(BitConverter.GetBytes(closure.Length))
            Call payload.AddRange(closure)

            Return New DataPipe(payload)
        End Function

        Protected Overridable Sub Dispose(disposing As Boolean)
            If Not disposedValue Then
                If disposing Then
                    ' TODO: dispose managed state (managed objects)
                    Call Me.Kill()
                End If

                ' TODO: free unmanaged resources (unmanaged objects) and override finalizer
                ' TODO: set large fields to null
                disposedValue = True
            End If
        End Sub

        ' ' TODO: override finalizer only if 'Dispose(disposing As Boolean)' has code to free unmanaged resources
        ' Protected Overrides Sub Finalize()
        '     ' Do not change this code. Put cleanup code in 'Dispose(disposing As Boolean)' method
        '     Dispose(disposing:=False)
        '     MyBase.Finalize()
        ' End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            ' Do not change this code. Put cleanup code in 'Dispose(disposing As Boolean)' method
            Dispose(disposing:=True)
            GC.SuppressFinalize(Me)
        End Sub
    End Class
End Namespace
