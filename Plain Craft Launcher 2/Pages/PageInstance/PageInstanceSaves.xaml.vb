'本文件基于 PCL-Community/PCL-CE（Apache License 2.0）的 C# 代码转写为 VB.NET
'原作者：PCL Community 及其贡献者  https://github.com/PCL-Community/PCL-CE
'转写：xiaoyana
'上游代码部分依《PCL 分发有限许可》授权（见仓库根目录 PCL_GUIDE.md）。
Imports System.IO
Imports System.Windows.Media.Imaging

Public Class PageInstanceSaves

    Private IsLoad As Boolean = False

    Private Sub PageInstanceSaves_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded

        '重复加载部分（页面实例会被缓存复用，每次 Loaded 都重新扫描）
        PanBack.ScrollToHome()
        Reload()

        '非重复加载部分
        If IsLoad Then Return
        IsLoad = True

    End Sub

#Region "列表刷新"

    ''' <summary>
    ''' 确保当前页面上的信息已正确显示。
    ''' </summary>
    Public Sub Reload()
        AniControlEnabled += 1
        LoadWorldList()
        AniControlEnabled -= 1
    End Sub

    '扫描存档目录并重建列表
    Private Sub LoadWorldList()
        Try
            Logger.Info("[Saves] 刷新存档列表")
            Dim WorldPath As String = PageInstanceLeft.Instance.PathIndie & "saves\"
            PanList.Children.Clear()
            Dim Count As Integer = 0
            If Directory.Exists(WorldPath) Then
                For Each WorldDir As String In Directory.EnumerateDirectories(WorldPath).OrderBy(Function(s) s, StringComparer.OrdinalIgnoreCase)
                    Dim FolderPath As String = WorldDir
                    Try
                        '只收录包含 level.dat 的文件夹
                        If Not File.Exists(Path.Combine(FolderPath, "level.dat")) Then Continue For
                        Dim FolderName As String = New DirectoryInfo(FolderPath).Name
                        '解析 level.dat：单个世界解析失败不影响其他
                        Dim WorldName As String = FolderName
                        Dim LastPlayedText As String = "未知"
                        Dim GameTypeText As String = "未知"
                        Try
                            Dim DataTag As NbtTag = NbtParseFile(Path.Combine(FolderPath, "level.dat")).Get("Data")
                            If DataTag IsNot Nothing Then
                                Dim NameTag As NbtTag = DataTag.Get("LevelName")
                                If NameTag IsNot Nothing AndAlso NameTag.Type = NbtTagType.TagString AndAlso Not String.IsNullOrWhiteSpace(CStr(NameTag.Value)) Then
                                    WorldName = CStr(NameTag.Value)
                                End If
                                Dim PlayedTag As NbtTag = DataTag.Get("LastPlayed")
                                If PlayedTag IsNot Nothing AndAlso PlayedTag.Type = NbtTagType.TagLong Then
                                    LastPlayedText = New Date(1970, 1, 1).AddMilliseconds(CLng(PlayedTag.Value)).ToLocalTime().ToString("yyyy/MM/dd HH:mm")
                                End If
                                Dim TypeTag As NbtTag = DataTag.Get("GameType")
                                If TypeTag IsNot Nothing AndAlso TypeTag.Type = NbtTagType.TagInt Then
                                    Select Case CInt(TypeTag.Value)
                                        Case 0
                                            GameTypeText = "生存"
                                        Case 1
                                            GameTypeText = "创造"
                                        Case 2
                                            GameTypeText = "冒险"
                                        Case 3
                                            GameTypeText = "旁观"
                                    End Select
                                End If
                            End If
                        Catch ex As Exception
                            Logger.Error(ex, "解析存档 level.dat 失败（" & FolderName & "）")
                        End Try
                        '构造列表项（按钮常显的自定义行）
                        Dim CurrentName As String = WorldName
                        PanList.Children.Add(BuildWorldRow(FolderPath, CurrentName, "上次游玩：" & LastPlayedText & " ｜ 游戏模式：" & GameTypeText))
                        Count += 1
                    Catch ex As Exception
                        Logger.Error(ex, "加载存档失败（" & FolderPath & "）")
                    End Try
                Next
            End If
            '空列表提示与卡片标题
            If Count = 0 Then
                LabEmpty.Visibility = Visibility.Visible
                PanList.Visibility = Visibility.Collapsed
                PanListBack.Title = "世界列表"
            Else
                LabEmpty.Visibility = Visibility.Collapsed
                PanList.Visibility = Visibility.Visible
                PanListBack.Title = "世界列表（" & Count & " 个）"
            End If
        Catch ex As Exception
            Logger.Error(ex, "刷新存档列表失败")
            Hint("刷新存档列表失败，详情已在日志中记录。", HintType.Red)
        End Try
    End Sub

    ''' <summary>
    ''' 构建单个世界条目：图标 + 标题/信息 + 常显操作按钮（打开文件夹 / 备份 / 删除）。
    ''' </summary>
    Private Function BuildWorldRow(FolderPath As String, WorldName As String, InfoText As String) As FrameworkElement
        Dim Row As New Grid With {.Height = 44, .Margin = New Thickness(0, 0, 0, 4), .Background = Brushes.Transparent}
        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(34)})
        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(10)})
        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
        Row.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(1, GridUnitType.Star)})
        Row.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(1, GridUnitType.Star)})
        '悬停高亮
        AddHandler Row.MouseEnter, Sub(sender As Object, e As EventArgs)
                                        Row.SetResourceReference(Grid.BackgroundProperty, "ColorBrushSemiTransparent")
                                    End Sub
        AddHandler Row.MouseLeave, Sub(sender As Object, e As EventArgs)
                                        Row.Background = Brushes.Transparent
                                    End Sub
        '图标（world icon.png，失败则使用草方块图）
        Dim Img As New Image With {.Width = 34, .Height = 34, .VerticalAlignment = VerticalAlignment.Center}
        RenderOptions.SetBitmapScalingMode(Img, BitmapScalingMode.HighQuality)
        Try
            Dim Bmp As New BitmapImage
            Bmp.BeginInit()
            Bmp.CacheOption = BitmapCacheOption.OnLoad
            Bmp.UriSource = New Uri(Path.Combine(FolderPath, "icon.png"), UriKind.Absolute)
            Bmp.EndInit()
            Bmp.Freeze()
            Img.Source = Bmp
        Catch ex As Exception
            Img.Source = New BitmapImage(New Uri("pack://application:,,,/images/Blocks/Grass.png"))
        End Try
        Grid.SetColumn(Img, 0)
        Grid.SetRowSpan(Img, 2)
        Row.Children.Add(Img)
        '标题与信息
        Dim LabTitle As New TextBlock With {.Text = WorldName, .FontSize = 14, .TextTrimming = TextTrimming.CharacterEllipsis,
                                            .VerticalAlignment = VerticalAlignment.Bottom, .IsHitTestVisible = False}
        Grid.SetColumn(LabTitle, 2)
        Grid.SetRow(LabTitle, 0)
        Row.Children.Add(LabTitle)
        Dim LabInfo As New TextBlock With {.Text = InfoText, .FontSize = 12, .TextTrimming = TextTrimming.CharacterEllipsis,
                                           .VerticalAlignment = VerticalAlignment.Top, .IsHitTestVisible = False}
        LabInfo.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray4")
        Grid.SetColumn(LabInfo, 2)
        Grid.SetRow(LabInfo, 1)
        Row.Children.Add(LabInfo)
        '常显操作按钮
        Dim PanBtns As New StackPanel With {.Orientation = Orientation.Horizontal, .VerticalAlignment = VerticalAlignment.Center}
        Dim BtnOpen As New MyIconButton With {.Width = 28, .Height = 28, .Logo = Logo.IconButtonOpen, .LogoScale = 1.05, .ToolTip = "打开该世界的文件夹", .Margin = New Thickness(0, 0, 8, 0)}
        AddHandler BtnOpen.Click, Sub() OpenExplorer(FolderPath)
        Dim BtnBackup As New MyIconButton With {.Width = 28, .Height = 28, .Logo = Logo.IconButtonSave, .LogoScale = 1.05, .ToolTip = "备份该世界为 Zip 文件", .Margin = New Thickness(0, 0, 8, 0)}
        AddHandler BtnBackup.Click, Sub() BackupWorld(FolderPath, WorldName)
        Dim BtnDelete As New MyIconButton With {.Width = 28, .Height = 28, .Logo = Logo.IconButtonDelete, .LogoScale = 1.05, .ToolTip = "删除该世界"}
        AddHandler BtnDelete.Click, Sub() DeleteWorld(FolderPath, WorldName)
        PanBtns.Children.Add(BtnOpen)
        PanBtns.Children.Add(BtnBackup)
        PanBtns.Children.Add(BtnDelete)
        Grid.SetColumn(PanBtns, 3)
        Grid.SetRowSpan(PanBtns, 2)
        Row.Children.Add(PanBtns)
        Return Row
    End Function

#End Region

#Region "卡片：存档管理"

    '打开存档文件夹
    Private Sub BtnOpenFolder_Click(sender As Object, e As EventArgs) Handles BtnOpenFolder.Click
        Dim Folder As String = PageInstanceLeft.Instance.PathIndie & "saves\"
        DirectoryUtils.Create(Folder)
        OpenExplorer(Folder)
    End Sub

    '刷新
    Private Sub BtnRefresh_Click(sender As Object, e As EventArgs) Handles BtnRefresh.Click
        Reload()
    End Sub

#End Region

#Region "存档操作"

    '备份为 Zip
    Private Sub BackupWorld(WorldDir As String, WorldName As String)
        Try
            Dim BackupFolder As String = PageInstanceLeft.Instance.PathIndie & "saves\PCL备份\"
            Dim FolderName As String = New DirectoryInfo(WorldDir).Name '使用文件夹名命名，保证文件名合法
            Dim Target As String = BackupFolder & FolderName & "-" & Date.Now.ToString("yyyyMMdd-HHmmss") & ".zip"
            Hint("正在备份存档「" & WorldName & "」……")
            DirectoryUtils.Create(BackupFolder)
            If File.Exists(Target) Then FileUtils.Delete(Target)
            System.IO.Compression.ZipFile.CreateFromDirectory(WorldDir, Target)
            Hint("存档备份完成：" & Target, HintType.Green)
        Catch ex As Exception
            Logger.Error(ex, "备份存档失败（" & WorldName & "）")
            Hint("备份存档失败，详情已在日志中记录。", HintType.Red)
        End Try
    End Sub

    '删除
    Private Sub DeleteWorld(WorldDir As String, WorldName As String)
        Try
            If MyMsgBox("确定要删除存档「" & WorldName & "」吗？该操作不可恢复！", "删除确认", "确定", "取消", IsWarn:=True) <> 1 Then Return
            FileUtils.Delete(WorldDir)
            Hint("已删除存档「" & WorldName & "」！", HintType.Green)
        Catch ex As Exception
            Logger.Error(ex, "删除存档失败（" & WorldName & "）")
            Hint("删除存档失败，详情已在日志中记录。", HintType.Red)
        End Try
        Reload()
    End Sub

#End Region

End Class
