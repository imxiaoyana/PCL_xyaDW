'本文件基于 PCL-Community/PCL-CE（Apache License 2.0）的 C# 代码转写为 VB.NET
'原作者：PCL Community 及其贡献者  https://github.com/PCL-Community/PCL-CE
'转写：xiaoyana
'上游代码部分依《PCL 分发有限许可》授权（见仓库根目录 PCL_GUIDE.md）。
Public Class PageInstanceScreenshot

#Region "加载"

    '每次重建列表时递增，用于在列表刷新后丢弃过期的后台解码结果
    Private ScanToken As Integer = 0

    ''' <summary>
    ''' 供外部刷新截图列表。
    ''' </summary>
    Public Sub Reload()
        If Not PanBack.IsLoaded Then Return
        ReloadList()
    End Sub

    '页面实例会被缓存复用，因此每次 Loaded 都重建列表
    Private Sub PageInstanceScreenshot_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        PanBack.ScrollToHome()
        ReloadList()
    End Sub

#End Region

#Region "截图文件夹"

    ''' <summary>
    ''' 获取当前版本的截图文件夹路径。
    ''' </summary>
    Private Function GetScreenshotFolder() As String
        Return PageInstanceLeft.Instance.PathIndie & "screenshots\"
    End Function

    '打开截图文件夹
    Private Sub BtnOpenFolder_Click(sender As Object, e As EventArgs) Handles BtnOpenFolder.Click
        Try
            Dim Folder As String = GetScreenshotFolder()
            DirectoryUtils.Create(Folder)
            OpenExplorer(Folder)
        Catch ex As Exception
            Logger.Error(ex, $"打开截图文件夹失败（{PageInstanceLeft.Instance.Name}）")
            Hint("打开截图文件夹失败，请查看日志！", HintType.Red)
        End Try
    End Sub

    '刷新
    Private Sub BtnRefresh_Click(sender As Object, e As EventArgs) Handles BtnRefresh.Click
        ReloadList()
    End Sub

#End Region

#Region "截图列表"

    ''' <summary>
    ''' 扫描截图文件夹并重建缩略图列表。
    ''' </summary>
    Private Sub ReloadList()
        ScanToken += 1
        Dim CurrentToken As Integer = ScanToken
        PanList.Children.Clear()
        TxtEmpty.Visibility = Visibility.Collapsed

        '扫描截图文件（仅顶层目录）
        Dim Folder As String = GetScreenshotFolder()
        Dim Files As New List(Of String)
        Try
            If DirectoryUtils.Exists(Folder) Then
                Files = Directory.EnumerateFiles(Folder).Where(Function(FilePath) IsScreenshotFile(FilePath)).ToList()
            End If
        Catch ex As Exception
            Logger.Error(ex, $"扫描截图文件夹失败（{Folder}）")
            Hint("扫描截图文件夹失败，请查看日志！", HintType.Red)
        End Try
        Files.Sort(Function(A As String, B As String) File.GetLastWriteTime(B).CompareTo(File.GetLastWriteTime(A))) '新的在前

        If Files.Count = 0 Then
            TxtEmpty.Visibility = Visibility.Visible
            Return
        End If

        For Each FilePath As String In Files
            PanList.Children.Add(BuildItem(FilePath, CurrentToken))
        Next
    End Sub

    Private Function IsScreenshotFile(FilePath As String) As Boolean
        Select Case Path.GetExtension(FilePath).ToLower()
            Case ".png", ".jpg", ".jpeg"
                Return True
            Case Else
                Return False
        End Select
    End Function

    ''' <summary>
    ''' 构建单张截图的缩略图项。
    ''' </summary>
    Private Function BuildItem(FilePath As String, Token As Integer) As Border

        '图片：点击使用系统看图器打开
        Dim Img As New Image With {.Stretch = Stretch.Uniform, .MaxHeight = 100, .Cursor = Cursors.Hand, .Margin = New Thickness(4), .ToolTip = FilePath}
        Dim CapturePath As String = FilePath
        Dim CurrentToken As Integer = Token
        Task.Run(Sub()
                     '后台解码，避免大量截图阻塞 UI；DecodePixelWidth 防止把原图整个读进内存
                     Dim Bmp As BitmapImage = Nothing
                     Try
                         If Not FileUtils.Exists(CapturePath) OrElse New FileInfo(CapturePath).Length = 0 Then Return '文件已消失或为空
                         Dim RawBmp As New BitmapImage()
                         RawBmp.BeginInit()
                         RawBmp.DecodePixelWidth = 320
                         RawBmp.CacheOption = BitmapCacheOption.OnLoad
                         RawBmp.UriSource = New Uri(CapturePath)
                         RawBmp.EndInit()
                         RawBmp.Freeze() '冻结后才能跨线程赋给 UI
                         Bmp = RawBmp
                     Catch ex As Exception
                         Logger.Error(ex, $"创建截图缩略图失败，图像可能已损坏：{CapturePath}")
                     End Try
                     If Bmp Is Nothing Then Return
                     RunInUi(Sub()
                                 If CurrentToken <> ScanToken Then Return '列表已刷新，丢弃过期结果
                                 Img.Source = Bmp
                             End Sub)
                 End Sub)
        AddHandler Img.MouseLeftButtonDown, Sub(sender As Object, e As MouseButtonEventArgs) OpenScreenshot(CapturePath)

        '文件名与大小、日期信息
        Dim TxtName As New TextBlock With {.Text = Path.GetFileNameWithoutExtension(FilePath), .FontSize = 12, .Margin = New Thickness(4, 0, 4, 1), .TextTrimming = TextTrimming.CharacterEllipsis, .TextAlignment = TextAlignment.Center}
        Dim TxtInfo As New TextBlock With {.Text = GetScreenshotInfo(FilePath), .FontSize = 11, .Foreground = Brushes.Gray, .Margin = New Thickness(4, 0, 4, 4), .TextTrimming = TextTrimming.CharacterEllipsis, .TextAlignment = TextAlignment.Center}

        '删除按钮
        Dim BtnDelete As New Button With {.Content = "删除", .FontSize = 11, .Padding = New Thickness(10, 1, 10, 2), .HorizontalAlignment = HorizontalAlignment.Center, .Margin = New Thickness(0, 0, 0, 8), .ToolTip = "删除该截图"}
        AddHandler BtnDelete.Click, Sub(sender As Object, e As RoutedEventArgs) DeleteScreenshot(CapturePath)

        '组装
        Dim PanItem As New StackPanel
        PanItem.Children.Add(Img)
        PanItem.Children.Add(TxtName)
        PanItem.Children.Add(TxtInfo)
        PanItem.Children.Add(BtnDelete)

        Return New Border With {.Width = 160, .CornerRadius = New CornerRadius(4), .Margin = New Thickness(5), .Background = Brushes.Transparent, .Child = PanItem}
    End Function

    ''' <summary>
    ''' 获取文件大小与日期的描述文本。
    ''' </summary>
    Private Function GetScreenshotInfo(FilePath As String) As String
        Try
            Dim Info As New FileInfo(FilePath)
            Dim SizeText As String = If(Info.Length < 1024 * 1024, (Info.Length / 1024).ToString("0.#") & " KB", (Info.Length / 1024 / 1024).ToString("0.##") & " MB")
            Return SizeText & " · " & Info.LastWriteTime.ToString("yyyy/MM/dd HH:mm")
        Catch ex As Exception
            Return ""
        End Try
    End Function

    '用系统默认看图器打开截图
    Private Sub OpenScreenshot(FilePath As String)
        Try
            If Not FileUtils.Exists(FilePath) Then
                Hint("该截图文件已被删除或移动！", HintType.Red)
                ReloadList()
                Return
            End If
            Process.Start(New ProcessStartInfo(FilePath) With {.UseShellExecute = True})
        Catch ex As Exception
            Logger.Error(ex, $"打开截图失败：{FilePath}")
            Hint("打开截图失败，请查看日志！", HintType.Red)
        End Try
    End Sub

    '删除截图（带确认弹窗）
    Private Sub DeleteScreenshot(FilePath As String)
        Dim FileName As String = Path.GetFileName(FilePath)
        If MyMsgBox($"确定要删除截图 {FileName} 吗？", "删除确认", "确定", "取消", IsWarn:=True) <> 1 Then Return
        Try
            FileUtils.Delete(FilePath)
            Hint("已删除截图 " & FileName & "！", HintType.Green)
        Catch ex As Exception
            Logger.Error(ex, $"删除截图失败：{FilePath}")
            Hint("删除截图失败，请查看日志！", HintType.Red)
        End Try
        ReloadList()
    End Sub

#End Region

End Class
