Public Class PageSetupDownload


    Private Sub PageSetupDownload_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded

        '重复加载部分
        PanBack.ScrollToHome()

        '非重复加载部分
        Static IsLoaded As Boolean = False
        If IsLoaded Then Return
        IsLoaded = True

        AniControlEnabled += 1
        CoreSourceComboRebuild()
        Reload()
        SliderLoad()
        AniControlEnabled -= 1

    End Sub
    Public Sub Reload()
        SettingService.RefreshSettings(Me)
    End Sub
    Public Sub Reset()
        Try
            SettingService.ResetSettings(Me)
            Logger.Info("已初始化下载页设置")
            Hint("已初始化下载页设置！", HintType.Green, False)
        Catch ex As Exception
            Logger.Error(ex, "初始化下载页设置失败", LogBehavior.Alert)
        End Try
        Reload()
    End Sub

    '滑动条
    Private Sub SliderLoad()
        SliderDownloadThread.GetHintText = Function(v) v + 1
        SliderDownloadSpeed.GetHintText =
        Function(v)
            Select Case v
                Case Is <= 14
                    Return (v + 1) * 0.1 & " M/s"
                Case Is <= 31
                    Return (v - 11) * 0.5 & " M/s"
                Case Is <= 41
                    Return (v - 21) & " M/s"
                Case Else
                    Return "无限制"
            End Select
        End Function
    End Sub
    Private Sub SliderDownloadThread_PreviewChange(sender As Object, e As RouteEventArgs) Handles SliderDownloadThread.PreviewChange
        If SliderDownloadThread.Value < 100 Then Return
        If Not Settings.Get(Of Boolean)("HintDownloadThread") Then
            Settings.Set("HintDownloadThread", True)
            MyMsgBox("如果设置过多的下载线程，可能会导致下载时出现非常严重的卡顿。" & vbCrLf &
                     "一般设置 64 线程即可满足大多数下载需求，除非你知道你在干什么，否则不建议设置更多的线程数！", "警告", "我知道了", IsWarn:=True)
        End If
    End Sub

    '游戏本体下载源
    ''' <summary>
    ''' 根据已保存的自定义源列表，重建“下载源”下拉框中的自定义项。
    ''' </summary>
    Private Sub CoreSourceComboRebuild()
        '移除旧的自定义项（保留第一个“未配置”占位项）
        For i = ComboCoreSource.Items.Count - 1 To 1 Step -1
            ComboCoreSource.Items.RemoveAt(i)
        Next
        Dim Sources = DlCoreCustomSources()
        For i = 0 To Sources.Count - 1
            Dim Item As New MyComboBoxItem With {.Content = Sources(i).Name, .ToolTip = Sources(i).Url}
            SettingService.SetValue(Item, (100 + i).ToString())
            ComboCoreSource.Items.Add(Item)
        Next
    End Sub

    ''' <summary>
    ''' 获取当前选中的自定义源索引；未选中自定义源时返回 -1。
    ''' </summary>
    Private Function CoreSourceSelectedIndex() As Integer
        If ComboCoreSource.SelectedItem Is Nothing Then Return -1
        Dim Value = Val(If(SettingService.GetValue(ComboCoreSource.SelectedItem), -1))
        If Value >= 100 Then Return Value - 100
        Return -1
    End Function

    ''' <summary>
    ''' 校验输入框中的源链接，合法时返回链接，否则提示并返回 Nothing。
    ''' </summary>
    Private Function CoreSourceUrlCheck() As String
        Dim Url As String = TextCoreCustom.Text.Trim
        If Url = "" Then
            Hint("请先填入源链接！", HintType.Red)
            Return Nothing
        End If
        If Url.Contains("|") Then
            Hint("源链接中不能包含「|」符号！", HintType.Red)
            Return Nothing
        End If
        Return Url
    End Function

    ''' <summary>
    ''' 选中指定设置值的下拉框项（会自动保存设置，并把自定义源的链接填入输入框）。
    ''' </summary>
    Private Sub CoreSourceSelectItem(TargetValue As Integer)
        Dim TargetItem = ComboCoreSource.Items.OfType(Of DependencyObject)().FirstOrDefault(Function(i) Val(If(SettingService.GetValue(i), -1)) = TargetValue)
        If TargetItem IsNot Nothing Then ComboCoreSource.SelectedItem = TargetItem
    End Sub

    ''' <summary>
    ''' 保存输入框中的链接为一个新的自定义源。
    ''' </summary>
    Private Sub BtnCoreSave_Click(sender As Object, e As EventArgs) Handles BtnCoreSave.Click
        Dim Url = CoreSourceUrlCheck()
        If Url Is Nothing Then Return
        Dim Sources = DlCoreCustomSources()
        Dim NewName = $"自定义源{Sources.Count + 1}"
        Sources.Add(New DlCoreSourceEntry With {.Name = NewName, .Url = Url})
        Settings.Set("ToolCoreCustomList", DlCoreCustomListSave(Sources))
        AniControlEnabled += 1
        CoreSourceComboRebuild()
        AniControlEnabled -= 1
        CoreSourceSelectItem(100 + Sources.Count - 1)
        Hint($"已保存 {NewName}，并切换为当前游戏本体下载源！", HintType.Green, False)
    End Sub

    ''' <summary>
    ''' 将输入框中的链接更新到当前选中的自定义源。
    ''' </summary>
    Private Sub BtnCoreUpdate_Click(sender As Object, e As EventArgs) Handles BtnCoreUpdate.Click
        Dim Url = CoreSourceUrlCheck()
        If Url Is Nothing Then Return
        Dim Index = CoreSourceSelectedIndex()
        Dim Sources = DlCoreCustomSources()
        If Index < 0 OrElse Index >= Sources.Count Then
            Hint("请先在下载源下拉框中选中要更新的自定义源！", HintType.Red)
            Return
        End If
        Sources(Index).Url = Url
        Settings.Set("ToolCoreCustomList", DlCoreCustomListSave(Sources))
        AniControlEnabled += 1
        CoreSourceComboRebuild()
        AniControlEnabled -= 1
        CoreSourceSelectItem(100 + Index)
        Hint($"已更新 {Sources(Index).Name} 的源链接！", HintType.Green, False)
    End Sub

    ''' <summary>
    ''' 删除当前选中的自定义源。
    ''' </summary>
    Private Sub BtnCoreDelete_Click(sender As Object, e As EventArgs) Handles BtnCoreDelete.Click
        Dim Index = CoreSourceSelectedIndex()
        Dim Sources = DlCoreCustomSources()
        If Index < 0 OrElse Index >= Sources.Count Then
            Hint("请先在下载源下拉框中选中要删除的自定义源！", HintType.Red)
            Return
        End If
        If MyMsgBox($"是否要删除 {Sources(Index).Name}？该操作不可撤销。", "删除确认", "删除", "取消", IsWarn:=True) = 2 Then Return
        Dim DeletedName = Sources(Index).Name
        Sources.RemoveAt(Index)
        Settings.Set("ToolCoreCustomList", DlCoreCustomListSave(Sources))
        AniControlEnabled += 1
        CoreSourceComboRebuild()
        AniControlEnabled -= 1
        '选中剩余的第一个自定义源，或回到“未配置”
        If Sources.Any() Then
            CoreSourceSelectItem(100)
        Else
            CoreSourceSelectItem(-1)
        End If
        Hint($"已删除 {DeletedName}！", HintType.Green, False)
    End Sub

    ''' <summary>
    ''' 选中自定义源时，将其链接填入输入框以便查看或修改。
    ''' </summary>
    Private Sub ComboCoreSource_SelectionChanged(sender As Object, e As SelectionChangedEventArgs) Handles ComboCoreSource.SelectionChanged
        If AniControlEnabled <> 0 Then Return
        If ComboCoreSource.SelectedItem Is Nothing Then Return
        Dim Value = Val(If(SettingService.GetValue(ComboCoreSource.SelectedItem), -1))
        If Value >= 100 Then
            Dim Index = Value - 100
            Dim Sources = DlCoreCustomSources()
            If Index >= 0 AndAlso Index < Sources.Count Then TextCoreCustom.Text = Sources(Index).Url
        End If
    End Sub

End Class
