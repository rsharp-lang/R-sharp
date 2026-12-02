Imports System.Diagnostics
Imports System.Text
Imports System.Threading
Imports Microsoft.VisualBasic.CommandLine.InteropService.Pipeline

Namespace Context.Cluster

    ''' <summary>
    ''' the abstract launcher of the ``Parallel::slave`` work process.
    ''' </summary>
    Public Interface ISlaveLauncher

        ''' <summary>
        ''' start the work process of the target compute node.
        ''' </summary>
        ''' <param name="spec">
        ''' the target compute node, ``nothing`` means the current local machine
        ''' </param>
        ''' <param name="cli">the commandline which is running on the target node</param>
        ''' <returns></returns>
        Function Start(spec As HostSpec, cli As String) As Process
    End Interface

    ''' <summary>
    ''' start the work process on the current local machine via the ``dotnet`` command.
    ''' </summary>
    Public Class LocalLauncher : Implements ISlaveLauncher

        Public Function Start(spec As HostSpec, cli As String) As Process Implements ISlaveLauncher.Start
            Dim psi As New ProcessStartInfo With {
                .FileName = "dotnet",
                .Arguments = cli,
                .UseShellExecute = True
            }

            Return Process.Start(psi)
        End Function

        Public Overrides Function ToString() As String
            Return "dotnet <local>"
        End Function
    End Class

    ''' <summary>
    ''' start the work process on a remote compute node via the ``ssh`` client.
    ''' 
    ''' this launcher is required by the distributed parallel computing of the 
    ''' snowFall package: the master node starts the ``Rscript --parallel 
    ''' --delegate &quot;Parallel::slave&quot;`` process on the remote node, and the
    ''' work process will connect back to the master node via the tcp socket.
    ''' </summary>
    Public Class SshLauncher : Implements ISlaveLauncher

        '' <summary>
        '' the private key file path which is used by the ssh client
        '' </summary>
        Public Property SshKey As String = Nothing
        ''' <summary>
        ''' print the detailed log message of the ssh client
        ''' </summary>
        Public Property Verbose As Boolean = False
        ''' <summary>
        ''' the tcp connect timeout of the ssh client, in seconds
        ''' </summary>
        Public Property ConnectTimeout As Integer = 15

        ReadOnly logBuffer As New StringBuilder
        ReadOnly logSync As New Object

        ''' <summary>
        ''' the standard output and the standard error log of the ssh client.
        ''' </summary>
        ''' <returns></returns>
        Public ReadOnly Property Log As String
            Get
                SyncLock logSync
                    Return logBuffer.ToString
                End SyncLock
            End Get
        End Property

        Public Function Start(spec As HostSpec, cli As String) As Process Implements ISlaveLauncher.Start
            If spec Is Nothing Then
                Return New LocalLauncher().Start(spec, cli)
            End If

            Dim psi As ProcessStartInfo = createProcessInfo(spec, cli, redirect:=True)
            Dim process As Process

            Try
                process = Process.Start(psi)
            Catch ex As Exception
                Throw New InvalidOperationException(
                    $"unable to start the ssh client for the compute node '{spec}': {ex.Message}. " &
                    "please check that the OpenSSH client is installed and the `ssh` command is available in the PATH.", ex)
            End Try

            If process Is Nothing Then
                Throw New InvalidOperationException($"unable to start the ssh client process for the compute node '{spec}'!")
            End If

            Call pump(process, spec)

            Return process
        End Function

        ''' <summary>
        ''' run a short command on the remote compute node and then wait for the exit.
        ''' </summary>
        ''' <param name="spec"></param>
        ''' <param name="command"></param>
        ''' <param name="exitCode"></param>
        ''' <param name="timeoutMs"></param>
        ''' <returns>the standard output of the remote command</returns>
        Public Function RunRemote(spec As HostSpec,
                                  command As String,
                                  ByRef exitCode As Integer,
                                  Optional timeoutMs As Integer = 30000) As String

            Dim psi As ProcessStartInfo = createProcessInfo(spec, command, redirect:=False)
            Dim process As Process

            Try
                process = Process.Start(psi)
            Catch ex As Exception
                Throw New InvalidOperationException(
                    $"unable to start the ssh client for the compute node '{spec}': {ex.Message}", ex)
            End Try

            If process Is Nothing Then
                Throw New InvalidOperationException($"unable to start the ssh client process for the compute node '{spec}'!")
            End If

            Dim stdout As String = process.StandardOutput.ReadToEnd()
            Dim stderr As String = process.StandardError.ReadToEnd()

            If Not process.WaitForExit(timeoutMs) Then
                Try
                    Call process.Kill(entireProcessTree:=True)
                Catch ex As Exception
                    ' ignores this error
                End Try

                Throw New TimeoutException($"the ssh probe of the compute node '{spec}' is timeout({timeoutMs}ms)! stderr: {stderr}")
            End If

            exitCode = process.ExitCode

            If Verbose AndAlso Not stderr.StringEmpty Then
                Call VBDebugger.EchoLine($"[ssh:{spec}] {stderr}")
            End If

            Return stdout
        End Function

        Private Function createProcessInfo(spec As HostSpec, command As String, redirect As Boolean) As ProcessStartInfo
            Dim psi As New ProcessStartInfo With {
                .FileName = "ssh",
                .Arguments = ClusterPreflight.BuildSshArguments(spec, command, SshKey, ConnectTimeout),
                .UseShellExecute = False,
                .CreateNoWindow = True,
                .RedirectStandardOutput = True,
                .RedirectStandardError = True
            }

            Return psi
        End Function

        Private Sub pump(process As Process, spec As HostSpec)
            Call New Thread(Sub() readStream(process.StandardOutput, spec)).Start()
            Call New Thread(Sub() readStream(process.StandardError, spec)).Start()
        End Sub

        Private Sub readStream(reader As IO.StreamReader, spec As HostSpec)
            Try
                Dim line As String = reader.ReadLine

                Do While line IsNot Nothing
                    SyncLock logSync
                        If logBuffer.Length < 8192 Then
                            Call logBuffer.AppendLine($"[{spec}] {line}")
                        End If
                    End SyncLock

                    If Verbose Then
                        Call VBDebugger.EchoLine($"[ssh:{spec}] {line}")
                    End If

                    line = reader.ReadLine
                Loop
            Catch ex As Exception
                ' the ssh client is exited
            End Try
        End Sub

        Public Overrides Function ToString() As String
            Return "ssh"
        End Function
    End Class
End Namespace
