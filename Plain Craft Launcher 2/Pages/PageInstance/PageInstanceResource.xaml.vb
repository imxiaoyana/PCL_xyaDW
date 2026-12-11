'本文件基于 PCL-Community/PCL-CE（Apache License 2.0）的 C# 代码转写为 VB.NET
'原作者：PCL Community 及其贡献者  https://github.com/PCL-Community/PCL-CE
'转写：xiaoyana
'上游代码部分依《PCL 分发有限许可》授权（见仓库根目录 PCL_GUIDE.md）。
'实例页面的本地资源管理页（资源包 / 光影包 / 投影原理图三合一）。
'仅提供本地文件的列表、打开与删除功能，不包含在线下载相关内容。

Public Class PageInstanceResource

#Region "初始化"

    '页面模式：0=资源包，1=光影包，2=投影原理图
    Private ReadOnly PageMode As Integer

    Public Sub New(Mode As Integer)
        PageMode = Mode
        InitializeComponent()
    End Sub

    ''' <summary>
    ''' 供外部刷新列表。
    ''' </summary>
    Public Sub Reload()
        If Not IsLoaded Then Return
        CardManage.Title = GetTitle()
        UpdateModHint()
        RefreshList()
    End Sub

    '页面实例可能被缓存复用，因此每次 Loaded 都重新设置标题并重建列表
    Private Sub PageInstanceResource_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        CardManage.Title = GetTitle()
        UpdateModHint()
        RefreshList()
    End Sub

    '打开文件夹
    Private Sub BtnOpenFolder_Click() Handles BtnOpenFolder.Click
        Try
            Dim Folder As String = GetTargetFolder()
            DirectoryUtils.Create(Folder)
            OpenExplorer(Folder)
        Catch ex As Exception
            Logger.Error(ex, "打开 " & GetTitle() & " 文件夹失败")
        End Try
    End Sub

    '刷新
    Private Sub BtnRefresh_Click() Handles BtnRefresh.Click
        RefreshList()
    End Sub

#End Region

#Region "Mod 缺失提示"

    ''' <summary>
    ''' 检测当前实例是否安装了投影 Mod（Litematica）。
    ''' </summary>
    Private Function IsLitematicaInstalled() As Boolean
        Try
            Dim ModsFolder As String = PageInstanceLeft.Instance.PathIndie & "mods\"
            If Not Directory.Exists(ModsFolder) Then Return False
            For Each F As String In Directory.GetFiles(ModsFolder, "*.jar")
                If Path.GetFileName(F).ToLower.Contains("litematica") Then Return True
            Next
            Return False
        Catch ex As Exception
            Logger.Error(ex, "检测投影 Mod 安装状态失败")
            Return True '检测失败时不打扰用户
        End Try
    End Function

    ''' <summary>
    ''' 更新 Mod 缺失提示卡片的可见性（仅投影原理图模式）。
    ''' </summary>
    Private Sub UpdateModHint()
        If CardModHint Is Nothing Then Return
        CardModHint.Visibility = If(PageMode = 2 AndAlso Not IsLitematicaInstalled(), Visibility.Visible, Visibility.Collapsed)
    End Sub

    '跳转到 Mod 下载的投影（Litematica）详情页，并自动匹配当前实例的游戏版本与加载器
    Private Sub BtnInstallMod_Click(sender As Object, e As EventArgs) Handles BtnInstallMod.Click
        Hint("正在获取投影 Mod 信息……")
        RunInNewThread(Sub()
            Try
                Dim Project As ResourceProject = ResourceProject.FromProjectId("litematica", ResourcePlatforms.Modrinth)
                Dim TargetVersion As String = ""
                Dim TargetLoader As ModLoaders = ModLoaders.None
                Dim CurrentInstance = PageInstanceLeft.Instance
                If CurrentInstance?.Version IsNot Nothing Then
                    TargetVersion = CurrentInstance.Version.VanillaName
                    TargetLoader = CurrentInstance.Version.ModLoaders
                End If
                RunInUi(Sub()
                            FrmMain.PageChange(New FormMain.PageStackData With {.Page = FormMain.PageType.ResourceDetail,
                                               .Additional = {Project, New List(Of String), TargetVersion, TargetLoader, ResourceTypes.Mod}})
                        End Sub)
            Catch ex As Exception
                Logger.Error(ex, "获取投影 Mod 信息失败")
                RunInUi(Sub() Hint("获取投影 Mod 信息失败，请检查网络后重试。", HintType.Red))
            End Try
        End Sub, "LitematicaJump")
    End Sub

#End Region

#Region "模式差异"

    ''' <summary>根据模式获取页面标题。</summary>
    Private Function GetTitle() As String
        Select Case PageMode
            Case 1
                Return "光影包管理"
            Case 2
                Return "投影原理图管理"
            Case Else
                Return "资源包管理"
        End Select
    End Function

    ''' <summary>根据模式获取目标文件夹（以 \ 结尾）。</summary>
    Private Function GetTargetFolder() As String
        Select Case PageMode
            Case 1
                Return PageInstanceLeft.Instance.PathIndie & "shaderpacks\"
            Case 2
                Return PageInstanceLeft.Instance.PathIndie & "schematics\"
            Case Else
                Return PageInstanceLeft.Instance.PathIndie & "resourcepacks\"
        End Select
    End Function

    ''' <summary>根据模式获取可接受的文件扩展名（小写，含点）。</summary>
    Private Function GetExtensions() As String()
        Select Case PageMode
            Case 2
                Return {".litematic", ".schem", ".schematic"}
            Case Else
                Return {".zip"}
        End Select
    End Function

#End Region

#Region "列表"

    ''' <summary>
    ''' 刷新列表：列出目标文件夹下的文件与子文件夹。
    ''' </summary>
    Private Sub RefreshList()
        Try
            If PanList Is Nothing Then Return
            '清理现有列表
            PanList.Children.Clear()
            Dim TargetFolder As String = GetTargetFolder()
            Dim Extensions As String() = GetExtensions()
            '收集符合条件的条目
            Dim FolderList As New List(Of String)
            Dim FileList As New List(Of String)
            Try
                For Each FolderPath In DirectoryUtils.EnumerateDirectories(TargetFolder)
                    FolderList.Add(FolderPath)
                Next
            Catch ex As Exception
                Logger.Error(ex, "扫描文件夹失败：" & TargetFolder)
            End Try
            Try
                For Each FilePath In DirectoryUtils.EnumerateFiles(TargetFolder)
                    If Extensions.Contains(Path.GetExtension(FilePath).ToLower) Then FileList.Add(FilePath)
                Next
            Catch ex As Exception
                Logger.Error(ex, "扫描文件失败：" & TargetFolder)
            End Try
            '按名称排序，文件夹置顶
            FolderList.Sort(StringComparer.OrdinalIgnoreCase)
            FileList.Sort(StringComparer.OrdinalIgnoreCase)
            '建立 UI，单项失败不影响其余
            AniControlEnabled += 1
            Try
                For Each FolderPath In FolderList
                    Try
                        AddListItem(FolderPath, True)
                    Catch ex As Exception
                        Logger.Error(ex, "创建文件夹列表项失败：" & FolderPath)
                    End Try
                Next
                For Each FilePath In FileList
                    Try
                        AddListItem(FilePath, False)
                    Catch ex As Exception
                        Logger.Error(ex, "创建文件列表项失败：" & FilePath)
                    End Try
                Next
            Finally
                AniControlEnabled -= 1
            End Try
            '空列表提示
            LabEmpty.Visibility = If(FolderList.Any() OrElse FileList.Any(), Visibility.Collapsed, Visibility.Visible)
        Catch ex As Exception
            Logger.Error(ex, "刷新 " & GetTitle() & " 列表失败")
            Hint("刷新列表失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

    ''' <summary>
    ''' 为指定路径创建一个列表项。
    ''' </summary>
    Private Sub AddListItem(EntryPath As String, IsFolder As Boolean)
        '读取修改时间与大小信息
        Dim InfoString As String
        If IsFolder Then
            InfoString = New DirectoryInfo(EntryPath).LastWriteTime.ToString("yyyy/MM/dd HH:mm") & " ｜ 文件夹"
        Else
            InfoString = New FileInfo(EntryPath).LastWriteTime.ToString("yyyy/MM/dd HH:mm") & " ｜ " & FileSizeString(New FileInfo(EntryPath).Length)
        End If
        Dim NewItem As New MyListItem With {
            .SnapsToDevicePixels = True, .Type = MyListItem.CheckType.Clickable,
            .Title = Path.GetFileName(EntryPath),
            .Info = InfoString, .Tag = EntryPath}
        '图标按钮：打开所在文件夹
        Dim BtnOpen As New MyIconButton With {.LogoScale = 1.05, .Logo = Logo.IconButtonOpen, .Tag = NewItem}
        BtnOpen.ToolTip = "打开所在文件夹"
        AddHandler BtnOpen.Click, AddressOf Open_Click
        '图标按钮：删除
        Dim BtnDelete As New MyIconButton With {.LogoScale = 1, .Logo = Logo.IconButtonDelete, .Tag = NewItem}
        BtnDelete.ToolTip = "删除"
        AddHandler BtnDelete.Click, AddressOf Delete_Click
        NewItem.Buttons = {BtnOpen, BtnDelete}
        '单击项目本体：打开所在文件夹
        AddHandler NewItem.Click, AddressOf Item_Click
        PanList.Children.Add(NewItem)
    End Sub

    '打开所在文件夹（在资源管理器中选中该条目）
    Private Sub Open_Click(sender As MyIconButton, e As EventArgs)
        Try
            OpenExplorer(CType(sender.Tag, MyListItem).Tag.ToString)
        Catch ex As Exception
            Logger.Error(ex, "打开资源文件位置失败")
        End Try
    End Sub

    '单击项目本体：打开所在文件夹
    Private Sub Item_Click(sender As MyListItem, e As MouseButtonEventArgs)
        Try
            OpenExplorer(sender.Tag.ToString)
        Catch ex As Exception
            Logger.Error(ex, "打开资源文件位置失败")
        End Try
    End Sub

    '删除
    Private Sub Delete_Click(sender As MyIconButton, e As EventArgs)
        DeleteEntry(CType(sender.Tag, MyListItem))
    End Sub

    ''' <summary>
    ''' 删除单个条目，需先经确认。
    ''' </summary>
    Private Sub DeleteEntry(Item As MyListItem)
        Try
            Dim EntryPath As String = Item.Tag.ToString
            Dim EntryName As String = Item.Title
            '确认弹窗
            If MyMsgBox("你确定要删除 " & EntryName & " 吗？" & vbCrLf & "该文件将被移入回收站。", "删除确认", "确定", "取消", IsWarn:=True) <> 1 Then Return
            '执行删除（先尝试移入回收站，失败则回退为永久删除）
            If DirectoryUtils.Exists(EntryPath) Then
                DirectoryUtils.Delete(EntryPath, True)
            Else
                FileUtils.Delete(EntryPath, True)
            End If
            Hint("已删除 " & EntryName, HintType.Green)
            '刷新列表
            RefreshList()
        Catch ex As Exception
            Logger.Error(ex, "删除资源文件失败：" & Item.Title)
            Hint("删除失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

#End Region

#Region "工具"

    ''' <summary>
    ''' 将文件大小（字节）格式化为可读文本。
    ''' </summary>
    Private Shared Function FileSizeString(Bytes As Long) As String
        Const KB As Long = 1024
        Const MB As Long = KB * 1024
        Const GB As Long = MB * 1024
        If Bytes >= GB Then
            Return (Bytes / GB).ToString("0.0") & " GB"
        ElseIf Bytes >= MB Then
            Return (Bytes / MB).ToString("0.0") & " MB"
        ElseIf Bytes >= KB Then
            Return (Bytes / KB).ToString("0.0") & " KB"
        Else
            Return Bytes & " B"
        End If
    End Function

#End Region

End Class
