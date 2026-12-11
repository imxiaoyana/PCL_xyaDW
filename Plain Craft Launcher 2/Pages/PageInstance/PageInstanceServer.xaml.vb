'本文件基于 PCL-Community/PCL-CE（Apache License 2.0）的 C# 代码转写为 VB.NET
'原作者：PCL Community 及其贡献者  https://github.com/PCL-Community/PCL-CE
'转写：xiaoyana
'上游代码部分依《PCL 分发有限许可》授权（见仓库根目录 PCL_GUIDE.md）。
Public Class PageInstanceServer

    Public Sub New()
        InitializeComponent()
    End Sub

    '每次显示页面时重新读取（实例可能被切换，servers.dat 也可能被游戏改动）
    Private Sub PageInstanceServer_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        RefreshServers(False)
    End Sub

#Region "按钮"

    '打开 servers.dat 所在文件夹
    Private Sub BtnOpenFolder_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnOpenFolder.Click
        Try
            Dim Folder As String = PageInstanceLeft.Instance.PathIndie
            DirectoryUtils.Create(Folder)
            OpenExplorer(Folder)
        Catch ex As Exception
            Logger.Error(ex, "打开服务器文件夹失败")
            Hint("打开服务器文件夹失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

    '添加服务器
    Private Sub BtnAddServer_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnAddServer.Click
        '两次输入：先名称后地址，任一取消则中止
        Dim NewName As String = MyMsgBoxInput("输入名称", "请输入要显示的服务器名称：")
        If NewName Is Nothing Then Return
        Dim NewIp As String = MyMsgBoxInput("输入服务器地址", "请输入服务器地址，例如 mc.example.com:25565：")
        If NewIp Is Nothing Then Return
        If NewName.Trim = "" OrElse NewIp.Trim = "" Then
            Hint("名称与地址不能为空！", HintType.Red)
            Return
        End If
        Try
            Dim DataPath As String = PageInstanceLeft.Instance.PathIndie & "servers.dat"
            Dim Root As NbtTag
            Dim ServerList As List(Of NbtTag)
            If FileUtils.Exists(DataPath) Then
                '已有 servers.dat：读取现有内容
                Root = NbtParseFile(DataPath)
                Dim ServersTag = Root.Get("servers")
                If ServersTag Is Nothing OrElse ServersTag.Type <> NbtTagType.TagList Then
                    '异常文件缺少 servers 列表，重新构造（不保留原有键值以外的数据改动）
                    ServersTag = New NbtTag(NbtTagType.TagList) With {.Name = "servers"}
                    CType(Root.Value, Dictionary(Of String, NbtTag))("servers") = ServersTag
                End If
                ServerList = CType(ServersTag.Value, List(Of NbtTag))
            Else
                '没有 servers.dat：手工构造根 Compound 与空的 servers List
                Root = New NbtTag(NbtTagType.TagCompound)
                Dim ServersTag As New NbtTag(NbtTagType.TagList) With {.Name = "servers"}
                CType(Root.Value, Dictionary(Of String, NbtTag))("servers") = ServersTag
                ServerList = CType(ServersTag.Value, List(Of NbtTag))
            End If
            '构造新的服务器 Compound
            Dim NewServer As New NbtTag(NbtTagType.TagCompound)
            CType(NewServer.Value, Dictionary(Of String, NbtTag))("name") = New NbtTag(NbtTagType.TagString, NewName) With {.Name = "name"}
            CType(NewServer.Value, Dictionary(Of String, NbtTag))("ip") = New NbtTag(NbtTagType.TagString, NewIp) With {.Name = "ip"}
            ServerList.Add(NewServer)
            '备份并写回
            SaveServersFile(DataPath, Root)
            Hint("已添加服务器 " & NewName & "！")
            RefreshServers(False)
        Catch ex As Exception
            Logger.Error(ex, "添加服务器失败")
            Hint("添加服务器失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

    '刷新服务器列表
    Private Sub BtnRefresh_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnRefresh.Click
        RefreshServers(True)
    End Sub

#End Region

#Region "读取与显示"

    ''' <summary>
    ''' 重新读取 servers.dat 并重建列表。文件不存在或解析失败时显示空状态。
    ''' </summary>
    Public Sub RefreshServers(Optional ShowHint As Boolean = False)
        If ShowHint Then Hint("正在刷新服务器列表…")
        PanServers.Children.Clear()
        LabEmpty.Visibility = Visibility.Visible
        Try
            Dim DataPath As String = PageInstanceLeft.Instance.PathIndie & "servers.dat"
            If Not FileUtils.Exists(DataPath) Then Return
            Dim Root = NbtParseFile(DataPath)
            Dim ServersTag = Root.Get("servers")
            If ServersTag Is Nothing OrElse ServersTag.Type <> NbtTagType.TagList Then Return
            Dim ServerList = CType(ServersTag.Value, List(Of NbtTag))
            Dim HasVisible As Boolean = False
            For Each ServerTag In ServerList
                If ServerTag Is Nothing OrElse ServerTag.Type <> NbtTagType.TagCompound Then Continue For
                '提取字段（icon 兼容两种格式：MC 1.21.9+ 为 base64 字符串，旧版为 PNG 字节数组）
                Dim Name As String = "未知服务器"
                Dim NameTag = ServerTag.Get("name")
                If NameTag IsNot Nothing AndAlso NameTag.Type = NbtTagType.TagString Then Name = CStr(NameTag.Value)
                Dim Ip As String = ""
                Dim IpTag = ServerTag.Get("ip")
                If IpTag IsNot Nothing AndAlso IpTag.Type = NbtTagType.TagString Then Ip = CStr(IpTag.Value)
                Dim IconData As Byte() = Nothing
                Dim IconTag = ServerTag.Get("icon")
                If IconTag IsNot Nothing Then
                    If IconTag.Type = NbtTagType.TagByteArray Then
                        IconData = CType(IconTag.Value, Byte())
                    ElseIf IconTag.Type = NbtTagType.TagString AndAlso Not String.IsNullOrEmpty(CStr(IconTag.Value)) Then
                        Try
                            IconData = Convert.FromBase64String(CStr(IconTag.Value))
                        Catch ex As Exception
                            Logger.Warn(ex, "服务器图标 base64 解码失败（" & Name & "）")
                        End Try
                    End If
                End If
                '创建卡片并记录对应的 NBT 节点，供删除时定位
                Dim Card As New ServerCard With {.Tag = ServerTag}
                Card.UpdateInfo(Name, Ip, IconData)
                AddHandler Card.DeleteServer, AddressOf RemoveServerEvent
                PanServers.Children.Add(Card)
                HasVisible = True
            Next
            If HasVisible Then LabEmpty.Visibility = Visibility.Collapsed
        Catch ex As Exception
            Logger.Error(ex, "读取服务器列表失败")
            Hint("读取服务器列表失败：" & ex.Message, HintType.Red)
            PanServers.Children.Clear()
            LabEmpty.Visibility = Visibility.Visible
        End Try
    End Sub

#End Region

#Region "删除"

    '删除单个服务器
    Private Sub RemoveServerEvent(sender As Object, e As EventArgs)
        Dim Card = TryCast(sender, ServerCard)
        If Card Is Nothing Then Return
        '确认弹窗
        If MyMsgBox($"确定要删除服务器「{Card.ServerName}」（{Card.ServerIp}）吗？" & vbCrLf &
                    "将修改版本文件夹中的 servers.dat，修改前会自动备份为 servers.dat.bak。",
                    "删除服务器", "删除", "取消", IsWarn:=True) <> 1 Then Return
        Try
            Dim DataPath As String = PageInstanceLeft.Instance.PathIndie & "servers.dat"
            If Not FileUtils.Exists(DataPath) Then
                Hint("未找到 servers.dat，无法删除。", HintType.Red)
                Return
            End If
            Dim Root = NbtParseFile(DataPath)
            Dim ServersTag = Root.Get("servers")
            If ServersTag Is Nothing OrElse ServersTag.Type <> NbtTagType.TagList Then
                Hint("servers.dat 中没有服务器列表，无法删除。", HintType.Red)
                Return
            End If
            Dim ServerList = CType(ServersTag.Value, List(Of NbtTag))
            '按卡片记录的 NBT 节点定位，避免 UI 与文件内容错位
            Dim Index As Integer = ServerList.IndexOf(CType(Card.Tag, NbtTag))
            If Index < 0 Then
                Hint("服务器在文件中的位置已变化，请刷新列表后重试。", HintType.Red)
                Return
            End If
            ServerList.RemoveAt(Index)
            '备份并写回
            SaveServersFile(DataPath, Root)
            Hint("已删除服务器 " & Card.ServerName & "！")
            RefreshServers(False)
        Catch ex As Exception
            Logger.Error(ex, "删除服务器失败")
            Hint("删除服务器失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

#End Region

    ''' <summary>
    ''' 写回 servers.dat（不压缩）。写回前先将原文件备份为 servers.dat.bak。
    ''' </summary>
    Private Sub SaveServersFile(DataPath As String, Root As NbtTag)
        If FileUtils.Exists(DataPath) Then
            FileUtils.Delete(DataPath & ".bak")
            FileUtils.Copy(DataPath, DataPath & ".bak")
        End If
        DirectoryUtils.Create(PageInstanceLeft.Instance.PathIndie)
        NbtWriteFile(DataPath, Root)
    End Sub

End Class
