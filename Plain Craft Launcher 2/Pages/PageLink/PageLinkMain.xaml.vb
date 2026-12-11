Imports System.Collections.ObjectModel
Imports System.Globalization
Imports System.IO
Imports System.Reflection
Imports PCL

''' <summary>
''' 联机页面，后端为 Terracotta | 陶瓦联机（基于 EasyTier）。
''' 通过陶瓦的 HTTP API（进程间通信）控制创建/加入房间，陶瓦以未经修改的独立程序运行。
''' </summary>
Public Class PageLinkMain

    '===============================
    '  状态机与前端页面
    '===============================

#Region "状态管理"

    Public Enum LinkStates
        Waiting
        Loading
        Failed
        Finished
    End Enum
    Public Shared LinkState As LinkStates = LinkStates.Waiting

    ''' <summary>
    ''' 切换到指定的状态。
    ''' </summary>
    Private Sub ChangeState(NewState As LinkStates)
        If LinkState = NewState Then Return
        Dim OldState = LinkState
        LinkState = NewState
        Logger.Info($"主状态由 {OldState} 变更为 {NewState}")
        '触发状态切换
        RunInUi(
        Sub()
            Select Case NewState
                Case LinkStates.Waiting
                    SwitchToWaiting(OldState)
                Case LinkStates.Loading
                    SwitchToLoading(OldState)
                Case LinkStates.Failed
                    SwitchToFailed(OldState)
                Case LinkStates.Finished
                    SwitchToFinished(OldState)
            End Select
        End Sub)
    End Sub

    '让加载器的 成功/失败 事件触发状态切换
    Private Sub LoaderInit() Handles Me.Initialized
        PageLoaderInit(Load, PanLoad, PanContent, PanAlways, LinkLoader, AutoRun:=False)
        AddHandler LinkLoader.OnStateChangedUi,
        Sub(Loader As LoaderBase, NewState As LoadState, OldState As LoadState)
            Select Case NewState
                Case LoadState.Finished
                    ChangeState(LinkStates.Finished)
                Case LoadState.Failed
                    ChangeState(LinkStates.Failed)
            End Select
        End Sub
    End Sub

    '页面动画兼容
    Private Sub UpdatePanelVisibility() Handles Me.PageEnter
        FrmLinkMain.PanSelect.Visibility = If(LinkState = LinkStates.Waiting, Visibility.Visible, Visibility.Collapsed)
        FrmLinkMain.PanFinish.Visibility = If(LinkState = LinkStates.Finished, Visibility.Visible, Visibility.Collapsed)
    End Sub

#End Region

#Region "初始页面 (Waiting)"

    '由任意状态切换到 Waiting
    Private Sub SwitchToWaiting(OldState As LinkStates)
        '加载器与进程状态
        LinkLoader.Cancel()
        SyncLock LinkLoader.LockState
            LinkLoader.State = LoadState.Waiting
        End SyncLock
        ProcessStop()
        '页面切换
        If OldState <> LinkStates.Finished Then
            '从完成页面退出时，PageOnContentExit 结束会触发 PageEnter 事件，这会调用 UpdatePanelVisibility
            '如果在现在提前调用了，会丢失完成页面的退出动画
            UpdatePanelVisibility()
        End If
        PageOnContentExit()
    End Sub

    '===============================
    '  页面 UI
    '===============================

    '创建
    Private Sub Create_MouseLeftButtonUp() Handles PanSelectCreate.MouseLeftButtonUp
        '操作指引
        MyMsgBox(
            $"创建房间后，请按以下步骤操作：{vbCrLf}{vbCrLf}1. 打开 Minecraft 并进入单人游戏存档{vbCrLf}2. 按 Esc，选择 {vbLQ}对局域网开放{vbRQ} 并确认{vbCrLf}3. 启动器会自动生成房间码并复制，把房间码发给朋友即可加入{vbCrLf}{vbCrLf}注意：朋友需要使用支持陶瓦联机的启动器（如 HMCL、PCL 社区版等），并且游戏对局域网开放时防火墙弹窗请选择允许。",
            "创建房间")
        IsServerSide = True
        RoomCode = Nothing
        GuestUrl = Nothing
        Logger.Info($"尝试创建陶瓦联机房间")
        ChangeState(LinkStates.Loading)
    End Sub

    '加入
    Private Shared LastCode As String = Nothing
    ''' <summary>
    ''' 校验邀请码格式。陶瓦联机的房间码由服务端校验，此处仅判断是否为空。
    ''' </summary>
    Public Shared Function ValidateCodeFormat(Code As String) As String
        If String.IsNullOrWhiteSpace(Code) Then Return "房间码为空！"
        Return Nothing
    End Function
    ''' <summary>
    ''' 输入房间码，切换到联机页并立即加入房间。
    ''' </summary>
    Public Shared Sub Join() Handles PanSelectJoin.MouseLeftButtonUp
        Dim Code As String = MyMsgBoxInput("输入房间码", "输入房主发给你的房间码。",
            HintText:=If(String.IsNullOrEmpty(LastCode), "", "使用上一次的房间码"))
        If Not String.IsNullOrEmpty(LastCode) AndAlso Code IsNot Nothing AndAlso Code = "" Then Code = LastCode
        If Code Is Nothing Then Return
        Join(Code)
    End Sub
    Public Sub JoinInternal(Code As String)
        If String.IsNullOrWhiteSpace(Code) Then
            Hint("房间码不能为空！", HintType.Red)
            Return
        End If
        Code = Code.Trim
        Logger.Info($"实际使用的房间码：{Code}")
        '基础信息
        IsServerSide = False
        JoinRequestCode = Code
        RoomCode = Nothing
        GuestUrl = Nothing
        '启动
        LastCode = Code
        ChangeState(LinkStates.Loading)
    End Sub

    ''' <summary>
    ''' 切换到联机页并立即加入指定房间。
    ''' </summary>
    Public Shared Sub Join(Code As String)
        If LinkState <> LinkStates.Waiting Then
            Hint("你已经在联机房间中了！", HintType.Red)
        ElseIf FrmMain.PageCurrent = FormMain.PageType.Link Then
            FrmLinkMain.JoinInternal(Code)
        Else
            AutoJoinCode = Code
            FrmMain.PageChange(FormMain.PageType.Link, FormMain.PageSubType.LinkMain)
        End If
    End Sub
    '在进入页面时自动尝试加入房间
    Private Shared AutoJoinCode As String = Nothing
    Private Sub PanSelectJoin_Loaded() Handles PanSelectJoin.Loaded
        If AutoJoinCode Is Nothing Then Return
        If LinkState = LinkStates.Waiting Then JoinInternal(AutoJoinCode)
        AutoJoinCode = Nothing
    End Sub

#End Region

#Region "加载页面 (Loading | Failed)"

    '由 Waiting 或 Failed 状态切换到 Loading
    Private Sub SwitchToLoading(OldState As LinkStates)
        '加载器与进程状态
        LinkLoader.Start(IsForceRestart:=True)
        'UI 更新
        UpdateProgressBar(0)
        LabLoadTitle.Text = If(IsServerSide, "创建房间中", "加入房间中")
        UpdateLoadingPage("正在准备陶瓦联机模块……")
    End Sub

    '由 Loading 状态切换到 Failed
    Private Sub SwitchToFailed(OldState As LinkStates)
        '加载器与进程状态
        LinkLoader.Cancel()
        ProcessStop()
        'UI 更新
        UpdateProgressBar(1)
        '显示错误信息
        Dim Ex = LinkLoader.Error
        If Ex IsNot Nothing Then
            LabLoadTitle.Text = "联机失败"
            LabLoadDesc.Text = Ex.Message.TrimStart("$")
            Logger.Warn(Ex, "联机失败")
        End If
    End Sub

    '===============================
    '  页面 UI
    '===============================

    Private Sub UpdateLoadingPage(Title As String)
        RunInUiWait(
        Sub()
            If FrmLinkMain Is Nothing OrElse Not FrmLinkMain.LabLoadDesc.IsLoaded Then Return
            FrmLinkMain.LabLoadDesc.Text = Title
        End Sub)
    End Sub

    '取消加载
    Private Sub BtnLoadCancel_Click() Handles BtnLoadCancel.Click
        ChangeState(LinkStates.Waiting)
    End Sub

    '点击重试
    Private Sub CardLoad_MouseLeftButtonUp() Handles CardLoad.MouseLeftButtonUp
        ChangeState(LinkStates.Loading)
    End Sub

    '进度条
    Private Sub UpdateProgressBar(Optional Value As Double = -1)
        If Value = -1 Then Value = LinkLoader.Progress
        Dim DisplayingProgress As Double = ColumnProgressA.Width.Value
        If Math.Round(Value - DisplayingProgress, 3) = 0 Then Return
        If DisplayingProgress <= Value Then
            Dim NewProgress As Double = If(Value = 1, 1, DisplayingProgress +
                (Value - DisplayingProgress) ^ 2 * 0.5)
            AniStart({
                AaGridLengthWidth(ColumnProgressA, NewProgress - ColumnProgressA.Width.Value, 200),
                AaGridLengthWidth(ColumnProgressB, (1 - NewProgress) - ColumnProgressB.Width.Value, 200)
            }, "Link Progress")
        Else
            ColumnProgressA.Width = New GridLength(Value, GridUnitType.Star)
            ColumnProgressB.Width = New GridLength(1 - Value, GridUnitType.Star)
            AniStop("Link Progress")
        End If
    End Sub
    Private Sub CardLoad_SizeChanged() Handles CardLoad.SizeChanged
        RectProgressClip.Rect = New Rect(0, 0, CardLoad.ActualWidth, 12)
    End Sub

#End Region

#Region "完成页面 (Finished)"

    '由 Loading 状态切换到 Finished
    Private Sub SwitchToFinished(OldState As LinkStates)
        '由于只可能从加载器的完成事件触发，不需要管加载器
        UpdatePanelVisibility() '页面的实际切换会由 Loader 调用 MyPageRight 来触发

        '陶瓦 API 不提供延迟与人数信息，隐藏相关显示
        HintFinish.Visibility = Visibility.Collapsed
        BtnFinishPing.Visibility = Visibility.Collapsed
        LabFinishPing.Visibility = Visibility.Collapsed
        BtnFinishPlayer.Visibility = Visibility.Collapsed
        LabFinishPlayer.Visibility = Visibility.Collapsed
        BtnFinishPort.Visibility = Visibility.Collapsed
        LabFinishPort.Visibility = Visibility.Collapsed
        LineFinishPort.Visibility = Visibility.Collapsed

        'UI 更新
        If IsServerSide Then
            LabFinishTitle.Text = "已创建房间"
            LabFinishDesc.Text = $"房间码：{RoomCode}{vbCrLf}在 Minecraft 单人游戏中「对局域网开放」后，朋友在「加入房间」中输入房间码即可加入！"
            BtnFinishExit.Text = "关闭"
            BtnFinishCopy.Visibility = Visibility.Visible
            Copy() '立即复制房间码
            '下边栏
            BtnFinishIp.Visibility = Visibility.Collapsed
            LabFinishIp.Visibility = Visibility.Collapsed
        Else
            LabFinishTitle.Text = "已加入房间"
            LabFinishDesc.Text = $"在 Minecraft 多人游戏中连接：{GuestUrl}{vbCrLf}陶瓦也会自动在多人游戏列表中广播房间。"
            BtnFinishExit.Text = "离开"
            BtnFinishCopy.Visibility = Visibility.Collapsed
            '下边栏
            LabFinishIp.Text = GuestUrl
            BtnFinishIp.Visibility = Visibility.Visible
            LabFinishIp.Visibility = Visibility.Visible
        End If
    End Sub

    '===============================
    '  页面 UI
    '===============================

    '退出
    Private Sub BtnFinishExit_Click() Handles BtnFinishExit.Click
        TryExit(False, False)
    End Sub
    ''' <summary>
    ''' 退出联机。
    ''' 返回是否弹出了警告窗口并且玩家选择了取消。
    ''' </summary>
    Public Function TryExit(Silent As Boolean, Closing As Boolean) As Boolean
        If LinkState = LinkStates.Waiting OrElse LinkState = LinkStates.Failed Then Return False
        If Not Silent AndAlso Closing Then
            If MyMsgBox(If(IsServerSide, "你确定要关闭联机房间吗？", "你确定要离开联机房间吗？"), "退出联机", "确定", "取消") = 2 Then Return True
        End If
        ChangeState(LinkStates.Waiting)
        Return False
    End Function

    '复制房间码
    Private Sub Copy() Handles BtnFinishCopy.Click
        ClipboardSet($"在陶瓦联机中输入房间码【{RoomCode}】，即可加入联机房间！", False)
        Hint("已复制房间码！", HintType.Green)
    End Sub

    '复制 IP
    Private Sub BtnFinishIp_MouseLeftButtonUp(sender As Object, e As MouseButtonEventArgs) Handles BtnFinishIp.MouseLeftButtonUp
        ClipboardSet(GuestUrl, False)
        Hint("已复制服务器地址！", HintType.Green)
    End Sub

#End Region

    '===============================
    '  后端
    '===============================

    ''' <summary>
    ''' 陶瓦联机所在的文件夹路径，以 \ 结尾。
    ''' </summary>
    Private Shared ReadOnly PathTerracotta As String = Paths.AppDataThenName & "Terracotta\"
    ''' <summary>
    ''' 陶瓦联机版本。
    ''' </summary>
    Private Const TerracottaVersion As String = "0.4.2"

    ''' <summary>
    ''' 当前是房主还是加入者。
    ''' </summary>
    Private IsServerSide As Boolean
    ''' <summary>
    ''' 加入房间时使用的房间码。
    ''' </summary>
    Private JoinRequestCode As String
    ''' <summary>
    ''' 已创建房间的房间码。
    ''' </summary>
    Private RoomCode As String
    ''' <summary>
    ''' 加入者用于连接的本地地址（如 127.0.0.1:12345）。
    ''' </summary>
    Private GuestUrl As String

#Region "加载"

    Private WithEvents LinkLoader As New LoaderCombo(Of Integer)("联机", {
        New LoaderTask(Of Integer, List(Of NetFile))("准备陶瓦联机模块", AddressOf InitPrepareDownload) With {.ProgressWeight = 5},
        New LoaderDownload("下载陶瓦联机模块", New List(Of NetFile)) With {.ProgressWeight = 50},
        New LoaderTask(Of Integer, Integer)("解压陶瓦联机模块", AddressOf InitExtract) With {.ProgressWeight = 10},
        New LoaderTask(Of Integer, Integer)("启动陶瓦联机模块", AddressOf InitLaunch) With {.ProgressWeight = 35}
    })

    '1. 检查本地文件与版本，确定是否需要下载
    Private Sub InitPrepareDownload(Task As LoaderTask(Of Integer, List(Of NetFile)))
        UpdateLoadingPage("正在检查陶瓦联机模块……")
        '检查本地版本
        Dim LocalVersion As String = ""
        If FileUtils.Exists(PathTerracotta & "version.txt") Then
            LocalVersion = File.ReadAllText(PathTerracotta & "version.txt").Trim
        End If
        If LocalVersion = TerracottaVersion AndAlso
           FileUtils.Exists(PathTerracotta & "terracotta.exe") AndAlso
           FileUtils.Exists(PathTerracotta & "VCRUNTIME140.DLL") Then
            Logger.Info($"陶瓦联机本地版本：{LocalVersion}，无需更新")
            Task.Output = New List(Of NetFile)
            Task.Progress = 1
            Return
        End If        '确定 CPU 架构
        Dim Architecture As String = GetType(String).Assembly.GetName().ProcessorArchitecture
        Select Case Architecture
            Case ProcessorArchitecture.X86, ProcessorArchitecture.Amd64
                Architecture = "x86_64"
            Case Else
                Logger.Warn($"CPU 是不支持的 {Architecture} 架构，这可能会导致联机模块无法启动！")
                Architecture = "x86_64"
        End Select
        Logger.Info($"CPU 架构：{Architecture}，需要下载陶瓦联机 v{TerracottaVersion}")
        '确定是否需要下载（已有压缩包则直接复用）
        If FileUtils.Exists(PathTerracotta & "Terracotta.tar.gz") Then
            Logger.Info("陶瓦联机压缩包已存在，跳过下载")
            Task.Output = New List(Of NetFile)
            Task.Progress = 1
            Return
        End If
        '构造下载列表（GitHub 直连 + 镜像）
        Dim Urls As New List(Of String) From {
            $"https://github.com/burningtnt/Terracotta/releases/download/v{TerracottaVersion}/terracotta-{TerracottaVersion}-windows-{Architecture}-pkg.tar.gz",
            $"https://ghproxy.net/https://github.com/burningtnt/Terracotta/releases/download/v{TerracottaVersion}/terracotta-{TerracottaVersion}-windows-{Architecture}-pkg.tar.gz",
            $"https://gh-proxy.com/https://github.com/burningtnt/Terracotta/releases/download/v{TerracottaVersion}/terracotta-{TerracottaVersion}-windows-{Architecture}-pkg.tar.gz"
        }
        Task.Output = New List(Of NetFile) From {New NetFile(Urls, PathTerracotta & "Terracotta.tar.gz",
            New FileChecker With {.MinSize = 1024 * 1024})}
    End Sub

    '2. 解压并重命名
    Private Sub InitExtract(Task As LoaderTask(Of Integer, Integer))
        If Not FileUtils.Exists(PathTerracotta & "Terracotta.tar.gz") Then Return
        UpdateLoadingPage("正在解压陶瓦联机模块……")
        FileUtils.Delete(PathTerracotta & "terracotta.exe")
        '使用系统自带的 tar.exe 解压 tar.gz 包（以压缩包所在目录为工作目录，避免路径结尾反斜杠转义引号的问题）
        Dim TarInfo As New ProcessStartInfo With {
            .FileName = "tar.exe",
            .Arguments = "-xzf Terracotta.tar.gz",
            .WorkingDirectory = PathTerracotta,
            .CreateNoWindow = True,
            .UseShellExecute = False
        }
        Logger.Info($"解压陶瓦联机模块：tar -xzf Terracotta.tar.gz")
        Using TarProcess = Process.Start(TarInfo)
            If TarProcess Is Nothing Then Throw New Exception("无法启动系统解压程序（tar.exe）")
            If Not TarProcess.WaitForExit(120000) Then
                TarProcess.Kill()
                Throw New Exception("解压陶瓦联机模块超时")
            End If
            If TarProcess.ExitCode <> 0 Then Throw New Exception($"解压陶瓦联机模块失败（退出码 {TarProcess.ExitCode}）")
        End Using
        '重命名主程序，便于后续版本统一调用
        Dim ExeFile = Directory.GetFiles(PathTerracotta, "terracotta-*.exe").FirstOrDefault
        If ExeFile Is Nothing Then Throw New Exception("解压后的陶瓦联机模块不完整，缺少主程序")
        FileUtils.Move(ExeFile, PathTerracotta & "terracotta.exe")
        If Not FileUtils.Exists(PathTerracotta & "VCRUNTIME140.DLL") Then
            Throw New Exception("解压后的陶瓦联机模块不完整，缺少运行库")
        End If
        '记录版本
        File.WriteAllText(PathTerracotta & "version.txt", TerracottaVersion)
        '清理压缩包
        FileUtils.Delete(PathTerracotta & "Terracotta.tar.gz")
        Task.Progress = 1
    End Sub

    ''' <summary>
    ''' 陶瓦联机模块的防火墙规则名称。
    ''' </summary>
    Private Const FirewallRuleName As String = "Terracotta TaoWa Link"

    ''' <summary>
    ''' 检查并注册陶瓦联机模块的防火墙放行规则。
    ''' 规则不存在时会请求管理员权限（UAC 弹窗）添加入站与出站规则；用户拒绝 UAC 时不阻塞联机。
    ''' </summary>
    Private Sub RegisterFirewallRule()
        Try
            '检查规则是否已存在
            Dim CheckInfo As New ProcessStartInfo With {
                .FileName = "netsh",
                .Arguments = $"advfirewall firewall show rule name=""{FirewallRuleName}""",
                .CreateNoWindow = True,
                .UseShellExecute = False,
                .RedirectStandardOutput = True
            }
            Using CheckProcess = Process.Start(CheckInfo)
                If CheckProcess IsNot Nothing AndAlso CheckProcess.WaitForExit(5000) Then
                    Dim Output = CheckProcess.StandardOutput.ReadToEnd()
                    If Output.Contains(FirewallRuleName) Then Return '规则已存在
                End If
            End Using
            '请求管理员权限添加规则
            Logger.Info("正在注册陶瓦联机的防火墙规则（需要管理员权限）")
            For Each Direction As String In {"in", "out"}
                Dim AddInfo As New ProcessStartInfo With {
                    .FileName = "netsh",
                    .Arguments = $"advfirewall firewall add rule name=""{FirewallRuleName}"" dir={Direction} action=allow program=""{PathTerracotta}terracotta.exe"" enable=yes",
                    .Verb = "runas",
                    .CreateNoWindow = True,
                    .UseShellExecute = True
                }
                Try
                    Process.Start(AddInfo)?.WaitForExit(30000)
                Catch ex As Exception
                    Logger.Warn(ex, $"添加防火墙规则失败（{Direction}），联机可能受影响")
                    Return '用户拒绝 UAC 或失败，不阻塞联机
                End Try
            Next
        Catch ex As Exception
            Logger.Warn(ex, "检查防火墙规则失败，联机可能受影响")
        End Try
    End Sub

    '3. 启动陶瓦联机模块并注册房间
    Private Sub InitLaunch(Task As LoaderTask(Of Integer, Integer))
        UpdateLoadingPage("正在启动陶瓦联机模块……")
        Task.Progress = 0.05
        '启动陶瓦联机模块：--hmcl2 为 Windows 内部参数（--hmcl 会委托子进程后立即退出，导致误判崩溃），
        '直接使用 --hmcl2 让本进程持有真正的陶瓦服务进程，陶瓦会把 HTTP API 端口写入指定文件
        Dim PortFile As String = RequestTaskTempFolder() & "tcport.json"
        If FileUtils.Exists(PortFile) Then FileUtils.Delete(PortFile)
        Dim Info As New ProcessStartInfo With {
            .FileName = PathTerracotta & "terracotta.exe",
            .Arguments = "--hmcl2 """ & PortFile & """",
            .UseShellExecute = False,
            .CreateNoWindow = True,
            .WorkingDirectory = PathTerracotta
        }
        Logger.Info($"正在启动陶瓦联机模块：terracotta.exe --hmcl2")
        ProcessCore = New Process With {.StartInfo = Info}
        ProcessCore.Start()
        '等待端口文件生成（陶瓦最多 8 秒）
        Dim TimeoutCounter As Integer = 0
        Do While Not FileUtils.Exists(PortFile)
            If ProcessCore.HasExited Then Panic("陶瓦联机模块启动失败", "陶瓦联机模块在启动后意外退出，请重启启动器后重试。")
            Thread.Sleep(200)
            TimeoutCounter += 200
            If TimeoutCounter > 15000 Then Throw New Exception("陶瓦联机模块启动超时，请重启启动器后重试。")
        Loop
        Try
            Dim PortJson = File.ReadAllText(PortFile).DeserializeJson()
            TerracottaPort = PortJson("port").ToObject(Of Integer)
        Catch ex As Exception
            Throw New Exception("无法读取陶瓦联机模块的通信端口：" & vbCrLf & ex.Message)
        End Try
        If TerracottaPort = 0 Then Throw New Exception("陶瓦联机模块的通信端口无效")
        Logger.Info($"陶瓦联机 HTTP API 端口：{TerracottaPort}")
        '注册防火墙规则（首次使用时）：P2P 联机需要入站连接，Windows 防火墙默认拦截会导致一直无法加入房间
        RegisterFirewallRule()
        Task.Progress = 0.1
        '确认 API 可用
        UpdateLoadingPage("正在连接陶瓦联机模块……")
        Try
            Dim Meta = NetRequestByClient($"http://127.0.0.1:{TerracottaPort}/meta", Timeout:=5000).DeserializeJson()
            Logger.Info($"陶瓦联机模块：v{Meta("version")}，EasyTier v{Meta("easytier_version")}")
        Catch ex As Exception
            Throw New Exception("无法连接陶瓦联机模块的通信接口：" & vbCrLf & ex.Message)
        End Try
        Task.Progress = 0.15
        '注册房间：房主进入扫描状态，加入者请求加入指定房间
        UpdateLoadingPage(If(IsServerSide, "正在初始化房间……", "正在加入房间……"))
        Dim GuestConnectHintShown As Boolean = False
        If IsServerSide Then
            NetRequestByClient($"http://127.0.0.1:{TerracottaPort}/state/scanning", Timeout:=5000)
        Else
            Dim Result = NetRequestByClient($"http://127.0.0.1:{TerracottaPort}/state/guesting?room=" & Uri.EscapeDataString(JoinRequestCode), Timeout:=5000)
            '400：房间码格式错误
            If Result.Contains("Bad Request") Then Throw New Exception("$房间码格式错误，请检查后重新输入！")
        End If
        '轮询等待联机就绪
        Dim PollState As String = Nothing
        Dim LastProgress = 0.15
        Dim StateJson As Newtonsoft.Json.Linq.JObject = Nothing
        Do
            Thread.Sleep(500)
            '进程退出检查
            If ProcessCore.HasExited Then Panic("陶瓦联机模块已退出", "陶瓦联机模块意外退出，请重试。")
            '获取当前状态
            Try
                StateJson = NetRequestByClient($"http://127.0.0.1:{TerracottaPort}/state", Timeout:=3000).DeserializeJson()
                PollState = StateJson("state").ToString
            Catch ex As Exception
                Continue Do '暂时性失败，忽略
            End Try
            Select Case PollState
                Case "waiting"
                    Throw New Exception("联机请求已被重置，请重试。")
                Case "host-scanning"
                    If IsServerSide Then UpdateLoadingPage("请在 Minecraft 单人游戏中选择「对局域网开放」……")
                    Task.Progress = (Task.Progress + 0.005).Clamp(0.15, 0.35)
                Case "host-starting"
                    If IsServerSide Then UpdateLoadingPage("正在创建房间……")
                    Task.Progress = (Task.Progress + 0.01).Clamp(0.35, 0.85)
                Case "host-ok"
                    If IsServerSide Then
                        RoomCode = StateJson("room").ToString
                        Logger.Info($"房间已创建，房间码：{RoomCode}")
                        Task.Progress = 1
                        Return
                    End If
                Case "guest-connecting", "guest-starting"
                    If Not IsServerSide Then
                        '陶瓦的连接难度：UNKNOWN=尚未探测到房主；EASIEST/SIMPLE=可 P2P 直连；MEDIUM/TOUGH=NAT 限制大，需经中继服务器转发
                        'guest-connecting 阶段陶瓦在请求 EasyTier 公共节点服务器，若服务异常会长时间停留在此
                        If PollState = "guest-starting" AndAlso StateJson.ContainsKey("difficulty") Then
                            Dim Difficulty = StateJson("difficulty").ToString
                            Select Case Difficulty
                                Case "MEDIUM", "TOUGH"
                                    UpdateLoadingPage("双方网络环境受限（NAT 类型严格），联机数据将经中继服务器转发，连接可能较慢……")
                                Case "EASIEST", "SIMPLE"
                                    UpdateLoadingPage("正在建立 P2P 直连……")
                                Case Else
                                    If GuestConnectHintShown Then
                                        UpdateLoadingPage("仍在连接中（通常已走中继服务器）……" & vbCrLf & "若长时间仍未加入，多为网络限制所致，请检查双方网络后重试")
                                    Else
                                        UpdateLoadingPage("正在连接到房间……")
                                    End If
                            End Select
                        Else
                            'guest-connecting：陶瓦正在请求公共节点服务器
                            UpdateLoadingPage("正在连接到房间……" & vbCrLf & "若长时间停留在此，可能是联机公共服务器繁忙，请稍后重试")
                        End If
                    End If
                    Task.Progress = (Task.Progress + 0.01).Clamp(0.15, 0.85)
                Case "guest-ok"
                    If Not IsServerSide Then
                        GuestUrl = StateJson("url").ToString
                        If GuestUrl = "127.0.0.1" Then GuestUrl = "127.0.0.1:25565"
                        Logger.Info($"已加入房间，连接地址：{GuestUrl}")
                        Task.Progress = 1
                        Return
                    End If
                Case "exception"
                    Dim ExceptionType = StateJson("type").ToObject(Of Integer)
                    Dim Msg As String
                    Select Case ExceptionType
                        '类型定义来自陶瓦源码 ExceptionType：0=PingHostFail 1=PingHostRst 2=GuestEasytierCrash 3=HostEasytierCrash 4=PingServerRst 5=ScaffoldingInvalidResponse
                        Case 0 : Msg = "加入房间失败：找不到房主或网络不稳定。" & vbCrLf & "若双方均使用严格 NAT 网络，联机公共服务器繁忙时可能无法建立连接，请稍后重试或更换网络环境。"
                        Case 1 : Msg = "房间连接断开：房主已关闭房间或网络不稳定。"
                        Case 2 : Msg = "加入房间失败：陶瓦联机模块内部错误（EasyTier 已崩溃），请重试或向开发者反馈该问题。"
                        Case 3 : Msg = "创建房间失败：陶瓦联机模块内部错误（EasyTier 已崩溃），请重试或向开发者反馈该问题。"
                        Case 4 : Msg = "加入房间失败：与房主的连接已中断，请让房主检查游戏是否仍在对局域网开放。"
                        Case 5 : Msg = "协议错误：房主发送了错误的响应数据。"
                        Case Else : Msg = $"联机出现异常（错误代码 {ExceptionType}）。"
                    End Select
                    Throw New Exception(Msg)
            End Select
            '进度停滞超时保护（房主长时间未对局域网开放不在此列，host-scanning 的进度会持续推进）
            If Task.IsCanceled Then Throw New OperationCanceledException
        Loop
    End Sub

#End Region

#Region "进程与 API"

    ''' <summary>
    ''' 陶瓦联机模块进程。
    ''' </summary>
    Private Shared ProcessCore As Process
    ''' <summary>
    ''' 陶瓦联机 HTTP API 端口。
    ''' </summary>
    Private Shared TerracottaPort As Integer = 0

    ''' <summary>
    ''' 若程序正在运行，则结束程序进程。
    ''' 即使失败也不会抛出异常。
    ''' </summary>
    Public Shared Sub ProcessStop()
        Try
            '礼貌退出：请求陶瓦自行关闭
            If ProcessCore IsNot Nothing AndAlso Not ProcessCore.HasExited AndAlso TerracottaPort > 0 Then
                Try
                    NetRequestByClient($"http://127.0.0.1:{TerracottaPort}/panic?peaceful=true", Timeout:=1500)
                Catch ex As Exception
                    Logger.Warn(ex, "请求陶瓦联机模块退出失败，将直接结束进程")
                End Try
            End If
            '关闭由自身启动的进程
            If ProcessCore IsNot Nothing AndAlso Not ProcessCore.HasExited Then
                Logger.Info($"停止陶瓦联机模块，PID：{ProcessCore.Id}")
                ProcessCore.Kill()
            End If
            ProcessCore?.Close()
            ProcessCore = Nothing
            TerracottaPort = 0
            '关闭残留进程
            For Each ProcessObject In Process.GetProcessesByName("terracotta")
                Try
                    Logger.Info($"停止残留的陶瓦联机模块，PID：{ProcessObject.Id}")
                    ProcessObject.Kill()
                    ProcessObject.Close()
                Catch exx As Exception
                    Logger.Warn(exx, $"结束进程失败（PID {ProcessObject.Id}）")
                End Try
            Next
        Catch ex As Exception
            Logger.Warn(ex, "停止陶瓦联机模块失败")
        End Try
    End Sub

    ''' <summary>
    ''' 出现意外错误，给出错误信息并结束联机。
    ''' </summary>
    Private Sub Panic(Brief As String, Detail As String)
        If LinkState = LinkStates.Loading Then
            LinkLoader.Failed(New Exception(Brief & vbCrLf & Detail))
        Else
            MyMsgBox(Detail, "联机出错：" & Brief, IsWarn:=True)
            ChangeState(LinkStates.Waiting)
        End If
    End Sub

#End Region

#Region "定时任务"

    '启动
    Private Sub StartTimerThread() Handles Me.Loaded
        Static IsTimerStarted As Boolean = False
        If IsTimerStarted Then Return
        IsTimerStarted = True
        RunInNewThread(
        Sub()
            Do While True
                Try
                    Thread.Sleep(1000)
                    If LinkState = LinkStates.Loading Then RunInUi(AddressOf UpdateProgressBar)
                    If LinkState = LinkStates.Finished Then MonitorFinished()
                Catch ex As Exception
                    Logger.Error(ex, "联机模块主时钟出错")
                    Thread.Sleep(10000)
                End Try
            Loop
        End Sub, "Link Timer")
    End Sub

    ''' <summary>
    ''' 联机就绪后的持续监控：检测陶瓦状态变化与异常退出。
    ''' </summary>
    Private Sub MonitorFinished()
        '进程退出检查（含陶瓦闲置十分钟的自动退出）
        If ProcessCore Is Nothing OrElse ProcessCore.HasExited Then
            RunInUi(
            Sub()
                If LinkState <> LinkStates.Finished Then Return
                MyMsgBox("陶瓦联机模块已退出（闲置十分钟后会自动退出）。" & vbCrLf & "如需继续联机，请重新创建或加入房间。", "联机结束")
                ChangeState(LinkStates.Waiting)
            End Sub)
            Return
        End If
        '获取状态
        Dim StateJson As JObject = Nothing
        Try
            StateJson = NetRequestByClient($"http://127.0.0.1:{TerracottaPort}/state", Timeout:=3000).DeserializeJson()
        Catch ex As Exception
            Return '暂时性失败，忽略
        End Try
        Select Case StateJson("state").ToString
            Case "exception"
                Dim ExceptionType = StateJson("type").ToObject(Of Integer)
                Dim Title As String, Msg As String
                Select Case ExceptionType
                    Case 0 : Title = "加入房间失败" : Msg = "房间已关闭或网络不稳定。"
                    Case 1 : Title = "房间连接断开" : Msg = "房间已关闭或网络不稳定。"
                    Case 2 : Title = "加入房间失败" : Msg = "陶瓦联机模块内部错误（EasyTier 已崩溃），请重试或向开发者反馈该问题。"
                    Case 3 : Title = "创建房间失败" : Msg = "陶瓦联机模块内部错误（EasyTier 已崩溃），请重试或向开发者反馈该问题。"
                    Case 4 : Title = "房间已关闭" : Msg = "您已退出游戏存档，房间已自动关闭。"
                    Case 5 : Title = "协议错误" : Msg = "房主发送了错误的响应数据，请向开发者反馈该问题。"
                    Case Else : Title = "联机异常" : Msg = $"联机出现异常（错误代码 {ExceptionType}）。"
                End Select
                RunInUi(
                Sub()
                    If LinkState <> LinkStates.Finished Then Return
                    MyMsgBox(Msg, Title, IsWarn:=True)
                    ChangeState(LinkStates.Waiting)
                End Sub)
            Case "waiting"
                '房间被重置（如陶瓦内部状态清理）
                RunInUi(
                Sub()
                    If LinkState <> LinkStates.Finished Then Return
                    MyMsgBox("联机房间已关闭。", "联机结束")
                    ChangeState(LinkStates.Waiting)
                End Sub)
        End Select
    End Sub

#End Region

End Class
