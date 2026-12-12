Imports System.IO
Imports System.IO.Compression
Imports System.Text

''' <summary>
''' PCL_xyaDW 更新检查：从 Gitee / GitHub 的 Releases 获取最新版本，自动下载并安装更新。
''' </summary>
Public Module ModUpdate

#Region "仓库信息"

    Public Const RepoIssuesGitHub As String = "https://github.com/imxiaoyana/PCL_xyaDW/issues"
    Public Const RepoIssuesGitee As String = "https://gitee.com/imxiaoyana/PCL_xyaDW/issues"
    Public Const RepoReleaseGitHub As String = "https://github.com/imxiaoyana/PCL_xyaDW/releases/latest"

#End Region

#Region "版本比较"

    ''' <summary>
    ''' 将版本号字符串（如 v0.5.0、v0.5.0-beta.5）解析为整数数组和预发布序号。
    ''' 正式版的预发布序号为 9999，beta.N 为 N，其他后缀视为 0。
    ''' </summary>
    Private Sub ParseVersion(Ver As String, ByRef Parts As Integer(), ByRef BetaNum As Integer)
        Dim Suffix As String = ""
        Ver = Ver.TrimStart("v"c, "V"c).Trim
        If Ver.Contains("-") Then
            Dim Segments = Ver.Split({"-"c}, 2)
            Ver = Segments(0)
            If Segments.Length > 1 Then Suffix = Segments(1)
        End If
        Dim PartsList As New List(Of Integer)
        For Each Part In Ver.Split("."c)
            Dim Digits = New String(Part.TakeWhile(Function(c) Char.IsDigit(c)).ToArray())
            Dim Num As Integer = 0
            If Digits <> "" AndAlso Integer.TryParse(Digits, Num) Then PartsList.Add(Num)
        Next
        Parts = PartsList.ToArray()
        BetaNum = 9999
        If Suffix.StartsWithF("beta.") Then
            Dim Digits = New String(Suffix.Substring(5).TakeWhile(Function(c) Char.IsDigit(c)).ToArray())
            Dim Num As Integer = 0
            If Digits <> "" AndAlso Integer.TryParse(Digits, Num) Then BetaNum = Num
        ElseIf Suffix <> "" Then
            BetaNum = 0
        End If
    End Sub

    ''' <summary>
    ''' 比较两个已解析的版本号：1=A 更新，-1=B 更新，0=相同。
    ''' </summary>
    Private Function CompareVersion(PartsA As Integer(), BetaA As Integer, PartsB As Integer(), BetaB As Integer) As Integer
        For i = 0 To Math.Max(PartsA.Length, PartsB.Length) - 1
            Dim A = If(i < PartsA.Length, PartsA(i), 0), B = If(i < PartsB.Length, PartsB(i), 0)
            If A > B Then Return 1
            If A < B Then Return -1
        Next
        If BetaA > BetaB Then Return 1
        If BetaA < BetaB Then Return -1
        Return 0
    End Function

    ''' <summary>
    ''' 判断 NewVer 是否比 OldVer 更新（含 beta 序号比较，如 v0.5.0-beta.6 &gt; v0.5.0-beta.5 &gt; v0.5.0-beta.4）。
    ''' </summary>
    Private Function IsVersionNewer(NewVer As String, OldVer As String) As Boolean
        Try
            Dim N(), O() As Integer
            Dim NB, OB As Integer
            ParseVersion(NewVer, N, NB)
            ParseVersion(OldVer, O, OB)
            Return CompareVersion(N, NB, O, OB) > 0
        Catch ex As Exception
            Logger.Warn(ex, $"版本号解析失败：{NewVer} / {OldVer}")
            Return False
        End Try
    End Function

#End Region

#Region "检查更新"

    ''' <summary>
    ''' 根据「更新源」与「更新范围」设置获取最新 Release 信息。
    ''' 更新源：0=优先 GitHub，1=优先 Gitee，2=仅在 GitHub 缓慢时使用 Gitee。
    ''' 更新范围：0=仅正式版（过滤预发布），1=所有版本（含测试版）。
    ''' 若没有符合范围的 Release，返回 Nothing。
    ''' </summary>
    Private Function UpdateGetLatest() As JObject
        Const GithubUrl As String = "https://api.github.com/repos/imxiaoyana/PCL_xyaDW/releases?per_page=20"
        Const GiteeUrl As String = "https://gitee.com/api/v5/repos/imxiaoyana/PCL_xyaDW/releases"
        Dim Mode As Integer = Settings.Get(Of Integer)("SystemUpdateSource")
        Dim Channel As Integer = Settings.Get(Of Integer)("SystemUpdateChannel")
        Dim Result As String
        Select Case Mode
            Case 0 '优先 GitHub
                Result = NetRequestByClientRetry(GithubUrl, BackupUrl:=GiteeUrl, RequireJson:=True)
            Case 1 '优先 Gitee
                Result = NetRequestByClientRetry(GiteeUrl, BackupUrl:=GithubUrl, RequireJson:=True)
            Case Else '仅在 GitHub 缓慢时使用 Gitee
                Try
                    Result = NetRequestByClient(GithubUrl, Timeout:=8000, RequireJson:=True)
                Catch ex As Exception
                    Logger.Info("GitHub 更新源响应缓慢或失败，自动改用 Gitee")
                    Result = NetRequestByClientRetry(GiteeUrl, RequireJson:=True)
                End Try
        End Select
        Dim Releases As JArray = JArray.Parse(Result)
        Dim Best As JObject = Nothing
        Dim BestParts As Integer() = {}
        Dim BestBeta As Integer = -1
        For Each Release In Releases
            Try
                If Release("draft") IsNot Nothing AndAlso Release("draft").ToObject(Of Boolean)() Then Continue For '跳过草稿
                Dim Tag As String = Release("tag_name").ToString()
                '「仅正式版」：过滤预发布版本（依 prerelease 标记或 tag 中的 beta 后缀）
                If Channel = 0 Then
                    Dim IsPrerelease As Boolean = False
                    If Release("prerelease") IsNot Nothing Then IsPrerelease = Release("prerelease").ToObject(Of Boolean)()
                    If IsPrerelease OrElse Tag.Contains("-beta") Then Continue For
                End If
                Dim Parts As Integer(), BetaNum As Integer
                ParseVersion(Tag, Parts, BetaNum)
                If Best Is Nothing OrElse CompareVersion(Parts, BetaNum, BestParts, BestBeta) > 0 Then
                    Best = Release
                    BestParts = Parts
                    BestBeta = BetaNum
                End If
            Catch ex As Exception
                Logger.Warn(ex, "解析单个 Release 失败，已跳过")
            End Try
        Next
        Return Best
    End Function

    ''' <summary>
    ''' 从 Release 信息中寻找更新包（PCL_xyaDW*.zip）的下载地址，并派生另一源的地址以实现双源切换。
    ''' </summary>
    Private Function UpdateGetAssetUrls(Release As JObject) As List(Of String)
        If Release Is Nothing OrElse Release("assets") Is Nothing Then Return Nothing
        Dim Url As String = Nothing, AssetName As String = Nothing
        For Each Asset In Release("assets")
            Dim Name As String = Asset("name").ToString()
            If Name.StartsWithF("PCL_xyaDW") AndAlso Name.EndsWithF(".zip") Then
                Url = Asset("browser_download_url").ToString()
                AssetName = Name
                Exit For
            End If
        Next
        If Url Is Nothing Then Return Nothing
        Dim Urls As New List(Of String) From {Url}
        Try
            Dim Tag As String = Release("tag_name").ToString()
            If Url.Contains("github.com") Then
                Urls.Add($"https://gitee.com/imxiaoyana/PCL_xyaDW/releases/download/{Tag}/{AssetName}")
            ElseIf Url.Contains("gitee.com") Then
                Urls.Add($"https://github.com/imxiaoyana/PCL_xyaDW/releases/download/{Tag}/{AssetName}")
            End If
        Catch ex As Exception
            Logger.Warn(ex, "派生备用下载地址失败，仅使用单一下载源")
        End Try
        Return Urls
    End Function

    ''' <summary>
    ''' 检查更新（「关于」页按钮与启动时自动检查共用）。若有新版本，按设置自动下载并询问安装。
    ''' </summary>
    ''' <param name="IsAutoCheck">是否为启动时自动检查：会遵循设置页「启动器更新」选项的开关与模式。</param>
    Friend Sub UpdateCheckByButton(Optional IsAutoCheck As Boolean = False)
        RunInNewThread(
        Sub()
            Try
                '自动检查时遵循「启动器更新」设置
                Dim UpdateMode As Integer = Settings.Get(Of Integer)("SystemSystemUpdate")
                If IsAutoCheck AndAlso UpdateMode = 3 Then Return '关闭更新提示：不自动检查
                '自动检查全程静默：仅发现新版本时才提示
                If Not IsAutoCheck Then Hint("正在检查更新……")
                Dim Release = UpdateGetLatest()
                If Release Is Nothing Then '没有符合更新范围的 Release
                    If Not IsAutoCheck Then Hint($"当前已是最新版本（v{VersionBaseName}）")
                    Return
                End If
                Dim Tag As String = Release("tag_name").ToString()
                If Not IsVersionNewer(Tag, VersionBaseName) Then
                    If Not IsAutoCheck Then Hint($"当前已是最新版本（v{VersionBaseName}）")
                    Return
                End If
                Dim AssetUrls = UpdateGetAssetUrls(Release)
                If AssetUrls Is Nothing Then
                    If IsAutoCheck Then
                        Logger.Info($"发现新版本 {Tag}，但 Release 中未找到更新包")
                    Else
                        Hint($"发现新版本 {Tag}，但未找到更新包，请前往发布页手动下载", HintType.Red)
                        OpenWebsite(RepoReleaseGitHub)
                    End If
                    Return
                End If
                '自动检查且为「显示提示」模式时，先弹窗询问
                If IsAutoCheck AndAlso UpdateMode >= 1 Then
                    Dim AskResult As Integer = MyMsgBox(
                        $"发现新版本：{Tag}（当前版本：v{VersionBaseName}）" & vbCrLf & vbCrLf &
                        "是否自动下载并安装更新？",
                        "发现更新", "立即下载", "打开发布页", "取消")
                    If AskResult = 1 Then
                        UpdateDownloadAndInstall(AssetUrls)
                    ElseIf AskResult = 2 Then
                        OpenWebsite(RepoReleaseGitHub)
                    End If
                    Return
                End If
                '手动检查或「自动下载」模式：直接下载
                Hint($"发现新版本 {Tag}，正在自动下载……")
                UpdateDownloadAndInstall(AssetUrls)
            Catch ex As Exception
                Logger.Warn(ex, "检查更新失败")
                If Not IsAutoCheck Then Hint("检查更新失败，请检查网络连接", HintType.Red)
            End Try
        End Sub, "UpdateCheck", ThreadPriority.BelowNormal)
    End Sub

    ''' <summary>
    ''' 同步检查当前是否为最新版本：0=已是最新，1=有新版本，2=检查失败。
    ''' </summary>
    Friend Function UpdateCheckIsNewest() As Integer
        Try
            Dim Release = UpdateGetLatest()
            If Release Is Nothing Then Return 0 '没有符合范围的 Release，视为已是最新
            If IsVersionNewer(Release("tag_name").ToString(), VersionBaseName) Then Return 1
            Return 0
        Catch ex As Exception
            Logger.Warn(ex, "检查更新失败")
            Return 2
        End Try
    End Function

    ''' <summary>
    ''' 自动下载最新更新包并询问安装（供反馈前检查等场景调用）。
    ''' </summary>
    Friend Sub UpdateDownloadLatest()
        RunInNewThread(
        Sub()
            Try
                Hint("正在下载更新……")
                Dim Release = UpdateGetLatest()
                Dim AssetUrls = UpdateGetAssetUrls(Release)
                If AssetUrls Is Nothing Then
                    Hint("未找到更新包，请前往发布页手动下载", HintType.Red)
                    OpenWebsite(RepoReleaseGitHub)
                    Return
                End If
                UpdateDownloadAndInstall(AssetUrls)
            Catch ex As Exception
                Logger.Warn(ex, "下载更新失败")
                Hint("下载更新失败，请检查网络连接", HintType.Red)
            End Try
        End Sub, "UpdateDownload", ThreadPriority.BelowNormal)
    End Sub

#End Region

#Region "下载与安装"

    ''' <summary>
    ''' 下载更新包并解压，随后询问是否立即安装重启。
    ''' </summary>
    Private Sub UpdateDownloadAndInstall(AssetUrls As List(Of String))
        Dim ZipPath As String = PathTemp & "PCL_xyaDW-Update.zip"
        Dim NewExePath As String = PathTemp & "PCL_xyaDW-Update.exe"
        NetDownloadByLoader(AssetUrls, ZipPath)
        If Not File.Exists(ZipPath) OrElse New FileInfo(ZipPath).Length < 1024 * 1024 Then
            Throw New Exception("下载的更新包异常，请前往发布页手动下载")
        End If
        '解压更新包中的 exe
        Using Fs As New FileStream(ZipPath, FileMode.Open)
            Using Archive As New ZipArchive(Fs)
                Dim Entry = Archive.Entries.FirstOrDefault(Function(e) e.Name.EndsWithF(".exe"))
                If Entry Is Nothing Then Throw New Exception("更新包中未找到主程序文件")
                Using EntryStream = Entry.Open()
                    Using Target As New FileStream(NewExePath, FileMode.Create)
                        EntryStream.CopyTo(Target)
                    End Using
                End Using
            End Using
        End Using
        Hint("更新下载完成")
        Dim Result As Integer = MyMsgBox(
            $"新版本已下载完成（{New FileInfo(NewExePath).Length / 1024 / 1024:F1} MB）。" & vbCrLf &
            "是否立即安装并重启启动器？",
            "更新安装", "立即安装", "稍后再说")
        If Result <> 1 Then
            Hint("更新包已保存，可随时在「关于与鸣谢 → 检查更新」中安装")
            Return
        End If
        UpdateInstall(NewExePath, ZipPath)
    End Sub

    ''' <summary>
    ''' 通过脚本等待当前进程退出，替换主程序并重启。
    ''' </summary>
    Private Sub UpdateInstall(NewExePath As String, ZipPath As String)
        Dim BatPath As String = PathTemp & "PCL_xyaDW-Update.bat"
        Dim Pid As Integer = Process.GetCurrentProcess().Id
        Dim BatContent As String =
            "@echo off" & vbCrLf &
            ":wait" & vbCrLf &
            $"tasklist /FI ""PID eq {Pid}"" | find ""{Pid}"" >nul" & vbCrLf &
            "if not errorlevel 1 (" & vbCrLf &
            "  timeout /t 1 /nobreak >nul" & vbCrLf &
            "  goto wait" & vbCrLf &
            ")" & vbCrLf &
            $"copy /y ""{NewExePath}"" ""{PathExe}"" >nul" & vbCrLf &
            $"start """" ""{PathExe}""" & vbCrLf &
            $"del /q ""{NewExePath}""" & vbCrLf &
            $"del /q ""{ZipPath}""" & vbCrLf &
            "del /q ""%~f0"""
        '以系统默认编码（GBK）写入，避免中文路径乱码
        File.WriteAllText(BatPath, BatContent, Encoding.GetEncoding(936))
        Process.Start(New ProcessStartInfo("cmd.exe", "/c """ & BatPath & """") With {.CreateNoWindow = True, .UseShellExecute = False})
        RunInUi(Sub() FrmMain.EndProgram(False))
    End Sub

#End Region

End Module
