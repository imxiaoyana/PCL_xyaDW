'本文件基于 PCL-Community/PCL-CE（Apache License 2.0）的 C# 代码转写为 VB.NET
'原作者：PCL Community 及其贡献者  https://github.com/PCL-Community/PCL-CE
'转写：xiaoyana
'上游代码部分依《PCL 分发有限许可》授权（见仓库根目录 PCL_GUIDE.md）。
Imports System.IO
Imports System.Windows.Media.Imaging

Public Class ServerCard

    Public Sub New()
        InitializeComponent()
    End Sub

#Region "数据"

    '服务器名称与地址
    Public ServerName As String = ""
    Public ServerIp As String = ""

    '更新显示内容（IconData 为 PNG 字节，可为 Nothing）
    Public Sub UpdateInfo(Name As String, Ip As String, IconData As Byte())
        ServerName = Name
        ServerIp = Ip
        LabName.Text = Name
        LabAddress.Text = Ip
        ToolTip = Name & vbCrLf & Ip
        If IconData IsNot Nothing AndAlso IconData.Length > 0 Then
            Try
                Dim Bmp As New BitmapImage
                Bmp.BeginInit()
                Bmp.CacheOption = BitmapCacheOption.OnLoad
                Bmp.StreamSource = New MemoryStream(IconData)
                Bmp.EndInit()
                Bmp.Freeze()
                ImgIcon.Source = Bmp
                ImgIcon.Visibility = Visibility.Visible
                LabNoIcon.Visibility = Visibility.Collapsed
            Catch ex As Exception
                Logger.Warn(ex, "加载服务器图标失败")
                ShowNoIcon()
            End Try
        Else
            ShowNoIcon()
        End If
    End Sub

    Private Sub ShowNoIcon()
        ImgIcon.Source = Nothing
        ImgIcon.Visibility = Visibility.Collapsed
        LabNoIcon.Visibility = Visibility.Visible
    End Sub

#End Region

#Region "删除"

    '请求删除该服务器（由页面处理确认与 NBT 修改）
    Public Event DeleteServer(sender As Object, e As EventArgs)

    Private Sub BtnDelete_Click(sender As Object, e As EventArgs) Handles BtnDelete.Click
        RaiseEvent DeleteServer(Me, New EventArgs)
    End Sub

#End Region

End Class
