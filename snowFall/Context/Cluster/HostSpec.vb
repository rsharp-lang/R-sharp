Imports System.Diagnostics
Imports Microsoft.VisualBasic.Linq

Namespace Context.Cluster

    ''' <summary>
    ''' The descriptor of a remote compute node of the snowFall cluster.
    ''' 
    ''' the host specification string is formatted as:
    ''' 
    ''' ```text
    ''' [user@]host[:port]
    ''' ```
    ''' 
    ''' examples:
    ''' 
    ''' + ``192.168.1.10``
    ''' + ``build@192.168.1.10:22``
    ''' + ``[::1]:2222``
    ''' </summary>
    Public Class HostSpec

        ''' <summary>
        ''' the host name or the ip address of the compute node
        ''' </summary>
        ''' <returns></returns>
        Public Property host As String
        ''' <summary>
        ''' the ssh login user name, default is the current login user
        ''' </summary>
        ''' <returns></returns>
        Public Property user As String
        ''' <summary>
        ''' the ssh service port, default is ``22``
        ''' </summary>
        ''' <returns></returns>
        Public Property port As Integer = 22
        ''' <summary>
        ''' an optional display label of this node
        ''' </summary>
        ''' <returns></returns>
        Public Property label As String

        ''' <summary>
        ''' the ssh target string: ``user@host``
        ''' </summary>
        ''' <returns></returns>
        Public ReadOnly Property RemoteTarget As String
            Get
                If user.StringEmpty Then
                    Return host
                Else
                    Return $"{user}@{host}"
                End If
            End Get
        End Property

        ''' <summary>
        ''' the display name of this compute node
        ''' </summary>
        ''' <returns></returns>
        Public ReadOnly Property Name As String
            Get
                If label.StringEmpty Then
                    Return host
                Else
                    Return label
                End If
            End Get
        End Property

        ''' <summary>
        ''' is this compute node is the current local machine?
        ''' </summary>
        ''' <returns></returns>
        Public ReadOnly Property IsLocal As Boolean
            Get
                Select Case LCase(If(host, ""))
                    Case "", "localhost", "127.0.0.1", "::1", "[::1]", "0.0.0.0"
                        Return True
                    Case Else
                        Return False
                End Select
            End Get
        End Property

        Public Overrides Function ToString() As String
            If port = 22 Then
                Return RemoteTarget
            Else
                Return $"{RemoteTarget}:{port}"
            End If
        End Function

        ''' <summary>
        ''' parse the host specification string.
        ''' </summary>
        ''' <param name="spec">``[user@]host[:port]``</param>
        ''' <param name="defaultPort">the default ssh port when the port part is missing</param>
        ''' <param name="defaultUser">the default ssh user when the user part is missing</param>
        ''' <returns></returns>
        Public Shared Function Parse(spec As String,
                                     Optional defaultPort As Integer = 22,
                                     Optional defaultUser As String = Nothing) As HostSpec

            Dim text As String = Strings.Trim(If(spec, ""))
            Dim user As String = defaultUser
            Dim port As Integer = defaultPort

            If text.StringEmpty Then
                Return New HostSpec With {
                    .host = "localhost",
                    .user = If(user.StringEmpty, Environment.UserName, user),
                    .port = port
                }
            End If

            Dim at As Integer = text.LastIndexOf("@"c)

            If at > 0 Then
                user = text.Substring(0, at).Trim
                text = text.Substring(at + 1).Trim
            End If

            If text.StartsWith("[") Then
                ' 形如 [::1]:2222 的 ipv6 地址
                Dim close As Integer = text.IndexOf("]"c)

                If close > 0 Then
                    Dim rest As String = text.Substring(close + 1)

                    If rest.StartsWith(":") Then
                        Call Integer.TryParse(rest.Substring(1), port)
                    End If

                    text = text.Substring(0, close + 1)
                End If
            Else
                Dim colon As Integer = text.LastIndexOf(":"c)

                If colon > 0 Then
                    Dim portText As String = text.Substring(colon + 1).Trim
                    Dim value As Integer = 0

                    If Integer.TryParse(portText, value) AndAlso value > 0 Then
                        port = value
                        text = text.Substring(0, colon).Trim
                    End If
                End If
            End If

            If port <= 0 Then
                port = 22
            End If

            Return New HostSpec With {
                .host = text,
                .user = If(user.StringEmpty, Environment.UserName, user),
                .port = port
            }
        End Function

        ''' <summary>
        ''' parse a collection of the host specification strings.
        ''' </summary>
        ''' <param name="specs"></param>
        ''' <param name="defaultPort"></param>
        ''' <param name="defaultUser"></param>
        ''' <returns></returns>
        Public Shared Function ParseAll(specs As IEnumerable(Of String),
                                        Optional defaultPort As Integer = 22,
                                        Optional defaultUser As String = Nothing) As HostSpec()

            If specs Is Nothing OrElse Not specs.Any() Then
                Return New HostSpec() {}
            End If

            Return specs _
                .Where(Function(s) Not Strings.Trim(If(s, "")).StringEmpty) _
                .Select(Function(s) Parse(s, defaultPort, defaultUser)) _
                .ToArray
        End Function
    End Class
End Namespace
