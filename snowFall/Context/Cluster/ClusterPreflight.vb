Imports System.Net
Imports System.Net.Sockets
Imports System.Runtime.CompilerServices
Imports System.Text
Imports Microsoft.VisualBasic.Net
Imports Microsoft.VisualBasic.Linq

Namespace Context.Cluster

    ''' <summary>
    ''' The helper module for the distributed parallel computing of the snowFall package.
    ''' 
    ''' this module builds the commandline of the remote ``Parallel::slave`` work process,
    ''' resolves the master node address which is visible by the work nodes, and provides
    ''' the preflight probes for the remote shared storage validation.
    ''' </summary>
    Public Module ClusterPreflight

        Const MISSING_RSCRIPT As String = "MISSING-RSCRIPT"

        ''' <summary>
        ''' quote a commandline argument for the POSIX shell.
        ''' </summary>
        ''' <param name="text"></param>
        ''' <returns></returns>
        Public Function Quote(text As String) As String
            If text Is Nothing Then
                Return "''"
            ElseIf text.Length = 0 Then
                Return "''"
            End If

            If text.IndexOfAny({" "c, ControlChars.Tab, "'"c, """"c, "$"c, "`"c, "\"c, "&"c, ";"c, "("c, ")"c, "|"c, "*"c, "?"c, "<"c, ">"c, "#"c, "~"c, "["c, "]"c}) >= 0 Then
                Return "'" & text.Replace("'", "'\''") & "'"
            Else
                Return text
            End If
        End Function

        ''' <summary>
        ''' build the arguments string of the ssh client.
        ''' </summary>
        ''' <param name="spec">the target compute node</param>
        ''' <param name="remoteCommand">the commandline which is running on the remote node</param>
        ''' <param name="sshKey">an optional private key file path</param>
        ''' <param name="connectTimeout">the tcp connect timeout in seconds</param>
        ''' <returns></returns>
        Public Function BuildSshArguments(spec As HostSpec,
                                          remoteCommand As String,
                                          Optional sshKey As String = Nothing,
                                          Optional connectTimeout As Integer = 15) As String

            Dim cli As New StringBuilder("-o BatchMode=yes -o StrictHostKeyChecking=no")

            If connectTimeout > 0 Then
                Call cli.Append($" -o ConnectTimeout={connectTimeout}")
            End If

            If Not sshKey.StringEmpty Then
                Call cli.Append($" -i {Quote(sshKey)}")
            End If

            If spec.port > 0 AndAlso spec.port <> 22 Then
                Call cli.Append($" -p {spec.port}")
            End If

            Call cli.Append($" {spec.RemoteTarget} ")
            Call cli.Append(Quote(remoteCommand))

            Return cli.ToString()
        End Function

        ''' <summary>
        ''' Get the address of the master node which is visible by the work nodes.
        ''' 
        ''' the ``LANTools.GetIPAddress`` api may returns a ipv6 address on some machine,
        ''' but the bootstrap socket and the master rpc socket are binding on the ipv4 
        ''' any address, so that a ipv6 address will cause the work node cannot connect
        ''' to the master node. this function prefers the ipv4 address.
        ''' </summary>
        ''' <param name="master_host">the user specified master node address</param>
        ''' <returns></returns>
        Public Function GetMasterHost(Optional master_host As String = Nothing) As String
            If Not master_host.StringEmpty Then
                Return master_host
            End If

            Try
                Dim entry As IPHostEntry = Dns.GetHostEntry(Dns.GetHostName())
                Dim ipv4 As IPAddress = entry.AddressList _
                    .Where(Function(a) a.AddressFamily = AddressFamily.InterNetwork) _
                    .Where(Function(a) Not IPAddress.IsLoopback(a)) _
                    .FirstOrDefault

                If Not ipv4 Is Nothing Then
                    Return ipv4.ToString
                End If
            Catch ex As Exception
                ' ignores this error and try the next fallback
            End Try

            Try
                Dim fallback As IPAddress = LANTools.GetIPAddress()

                If Not fallback Is Nothing AndAlso fallback.AddressFamily = AddressFamily.InterNetwork Then
                    Return fallback.ToString
                End If
            Catch ex As Exception
                ' ignores this error and use the loopback address
            End Try

            Return "127.0.0.1"
        End Function

        ''' <summary>
        ''' build the commandline of the remote ``Parallel::slave`` work process.
        ''' </summary>
        ''' <param name="rscript">
        ''' the path of the ``Rscript.dll`` or the ``Rscript`` executable file on the remote node
        ''' </param>
        ''' <param name="masterPort">the bootstrap tcp port of the master node</param>
        ''' <param name="masterHost">the address of the master node which is visible by the remote node</param>
        ''' <param name="taskName">the optional task label</param>
        ''' <param name="setDllDirectory">the application home directory on the remote node</param>
        ''' <param name="redirect_stdout">the optional log file path on the remote node</param>
        ''' <returns></returns>
        Public Function BuildRemoteCli(rscript As String,
                                       masterPort As Integer,
                                       masterHost As String,
                                       Optional taskName As String = Nothing,
                                       Optional setDllDirectory As String = Nothing,
                                       Optional redirect_stdout As String = Nothing) As String

            Dim cli As New StringBuilder("dotnet ")

            Call cli.Append(Quote(rscript))
            Call cli.Append($" --parallel --master {masterPort}")
            Call cli.Append($" --host {Quote(masterHost)}")
            Call cli.Append($" --delegate {Quote("Parallel::slave")}")

            If Not taskName.StringEmpty Then
                Call cli.Append($" --task {Quote(taskName)}")
            End If

            If Not redirect_stdout.StringEmpty Then
                Call cli.Append($" --redirect_stdout {Quote(redirect_stdout)}")
            End If

            If Not setDllDirectory.StringEmpty Then
                Call cli.Append($" --SetDllDirectory {Quote(setDllDirectory)}")
            End If

            Call cli.Append(" /@set internal_pipeline=TRUE")

            Return cli.ToString()
        End Function

        ''' <summary>
        ''' collect the local file paths which is references from the loop symbol values.
        ''' 
        ''' these paths should be visible on the remote compute node via the shared
        ''' storage (example as the nfs), because the task expression is running on the
        ''' remote node and it will read the file from the local file system of the node.
        ''' </summary>
        ''' <param name="seqSet"></param>
        ''' <returns></returns>
        Public Function CollectLocalPaths(seqSet As Dictionary(Of String, Array)) As String()
            Dim paths As New List(Of String)

            If seqSet.IsNullOrEmpty Then
                Return paths.ToArray
            End If

            For Each [set] As Array In seqSet.Values
                If [set] Is Nothing Then
                    Continue For
                End If

                For Each item As Object In [set]
                    If Not TypeOf item Is String Then
                        Continue For
                    End If

                    Dim path As String = DirectCast(item, String)

                    If path.StringEmpty OrElse Not path.FileExists Then
                        Continue For
                    End If

                    If Not paths.Any(Function(p) String.Equals(p, path, StringComparison.Ordinal)) Then
                        Call paths.Add(path)
                    End If
                Next
            Next

            Return paths.ToArray
        End Function

        ''' <summary>
        ''' probe the remote compute node: the R# runtime and the shared input files
        ''' must be visible on the remote node.
        ''' </summary>
        ''' <param name="launcher"></param>
        ''' <param name="spec"></param>
        ''' <param name="rscript"></param>
        ''' <param name="paths"></param>
        ''' <returns>
        ''' returns the list of the missing items, a empty collection means the 
        ''' probe is passed.
        ''' </returns>
        Public Function Probe(launcher As SshLauncher,
                              spec As HostSpec,
                              rscript As String,
                              paths As String()) As String()

            Dim script As New StringBuilder()
            Dim missing As New List(Of String)

            Call script.Append($"test -f {Quote(rscript)} || echo '{MISSING_RSCRIPT}'")

            For Each path As String In If(paths, New String() {})
                Call script.Append($"; test -e {Quote(path)} || echo 'MISSING:{path.Replace("'", "")}'")
            Next

            Dim exitCode As Integer = 0
            Dim stdout As String = launcher.RunRemote(spec, script.ToString(), exitCode)

            For Each line As String In If(stdout, "").LineTokens
                Dim text As String = Strings.Trim(line)

                If text = MISSING_RSCRIPT Then
                    Call missing.Add($"missing remote R# runtime: {rscript}")
                ElseIf text.StartsWith("MISSING:") Then
                    Call missing.Add($"missing shared path: {text.Substring("MISSING:".Length)}")
                End If
            Next

            Return missing.ToArray
        End Function

        ''' <summary>
        ''' validate the worker specification and the shared storage before start the tasks.
        ''' </summary>
        ''' <param name="workers"></param>
        ''' <param name="launcher"></param>
        ''' <param name="rscript"></param>
        ''' <param name="paths"></param>
        ''' <param name="verbose"></param>
        Public Sub Validate(workers As HostSpec(),
                            launcher As SshLauncher,
                            rscript As String,
                            paths As String(),
                            Optional verbose As Boolean = False)

            If workers.IsNullOrEmpty Then
                Return
            End If

            If rscript.StringEmpty Then
                Throw New ArgumentException("the remote R# runtime file path(`rscript`) is required for the distributed parallel!")
            End If

            Dim anyRemote As Boolean = workers.Any(Function(w) Not w.IsLocal)

            If Not anyRemote Then
                Return
            End If

            Dim errors As New List(Of String)

            For Each spec As HostSpec In workers
                If spec.IsLocal Then
                    Continue For
                End If

                If verbose Then
                    Call VBDebugger.EchoLine($"[preflight] probing compute node: {spec}")
                End If

                Dim missing As String() = Probe(launcher, spec, rscript, paths)

                For Each item As String In missing
                    Call errors.Add($"[{spec}] {item}")
                Next
            Next

            If errors.Count > 0 Then
                Dim message As New StringBuilder()

                Call message.AppendLine("the distributed parallel preflight check is failed:")
                Call message.AppendLine("  the remote compute node requires the same version of the R# runtime,")
                Call message.AppendLine("  and all of the input files should be visible on every node via the shared storage(example as nfs).")
                Call message.AppendLine()

                For Each item As String In errors
                    Call message.AppendLine($"  - {item}")
                Next

                Throw New InvalidOperationException(message.ToString())
            End If
        End Sub
    End Module
End Namespace
