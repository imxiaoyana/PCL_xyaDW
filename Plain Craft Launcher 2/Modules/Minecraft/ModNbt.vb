Imports System.IO
Imports System.IO.Compression
Imports System.Text

''' <summary>
''' 极简 NBT 实现，仅用于解析 level.dat / servers.dat 等标准文件结构。
''' </summary>
Public Enum NbtTagType
    TagEnd = 0
    TagByte = 1
    TagShort = 2
    TagInt = 3
    TagLong = 4
    TagFloat = 5
    TagDouble = 6
    TagByteArray = 7
    TagString = 8
    TagList = 9
    TagCompound = 10
    TagIntArray = 11
    TagLongArray = 12
End Enum

''' <summary>
''' NBT 标签节点。
''' 基本类型的 Value 为对应 CLR 类型；ByteArray/IntArray/LongArray 为对应数组；
''' List 的 Value 为 List(Of NbtTag)；Compound 的 Value 为 Dictionary(Of String, NbtTag)。
''' </summary>
Public Class NbtTag
    Public Type As NbtTagType
    Public Name As String = ""
    Public Value As Object

    Public Sub New(Type As NbtTagType)
        Me.Type = Type
        Select Case Type
            Case NbtTagType.TagCompound : Value = New Dictionary(Of String, NbtTag)
            Case NbtTagType.TagList : Value = New List(Of NbtTag)
        End Select
    End Sub
    Public Sub New(Type As NbtTagType, Value As Object)
        Me.Type = Type
        Me.Value = Value
    End Sub

    ''' <summary>
    ''' 从 Compound 中取子项，不存在则返回 Nothing。
    ''' </summary>
    Public Function [Get](Key As String) As NbtTag
        If Type <> NbtTagType.TagCompound Then Return Nothing
        Dim Dict = CType(Value, Dictionary(Of String, NbtTag))
        Dim Result As NbtTag = Nothing
        If Dict.TryGetValue(Key, Result) Then Return Result
        Return Nothing
    End Function
End Class

Public Module ModNbt

#Region "解析"

    ''' <summary>
    ''' 读取并解析 NBT 文件，自动识别 gzip 压缩（level.dat 为 gzip，servers.dat 为明文）。
    ''' </summary>
    Public Function NbtParseFile(Path As String) As NbtTag
        Dim Raw = File.ReadAllBytes(Path)
        Dim Data = Raw
        If Raw.Length > 2 AndAlso Raw(0) = &H1F AndAlso Raw(1) = &H8B Then
            Using Ms As New MemoryStream(Raw), Gz As New GZipStream(Ms, CompressionMode.Decompress), Out As New MemoryStream
                Gz.CopyTo(Out)
                Data = Out.ToArray()
            End Using
        End If
        Return NbtParseBytes(Data)
    End Function

    Public Function NbtParseBytes(Data As Byte()) As NbtTag
        Dim Reader As New NbtBinReader(Data)
        Dim FirstType = Reader.ReadByte()
        If FirstType <> NbtTagType.TagCompound Then Throw New InvalidDataException("NBT 根节点不是 Compound（类型 " & FirstType & "）")
        Dim Root As New NbtTag(NbtTagType.TagCompound) With {.Name = Reader.ReadString()}
        NbtReadCompoundBody(Root, Reader)
        Return Root
    End Function

    Private Sub NbtReadCompoundBody(Target As NbtTag, Reader As NbtBinReader)
        Dim Dict = CType(Target.Value, Dictionary(Of String, NbtTag))
        Do While True
            Dim ChildType = Reader.ReadByte()
            If ChildType = NbtTagType.TagEnd Then Exit Do
            Dim ChildName = Reader.ReadString()
            Dim Child As New NbtTag(CType(ChildType, NbtTagType)) With {.Name = ChildName}
            NbtReadTagBody(Child, Reader)
            Dict(ChildName) = Child
        Loop
    End Sub

    Private Sub NbtReadTagBody(Tag As NbtTag, Reader As NbtBinReader)
        Select Case Tag.Type
            Case NbtTagType.TagByte : Tag.Value = Reader.ReadByte()
            Case NbtTagType.TagShort : Tag.Value = Reader.ReadInt16()
            Case NbtTagType.TagInt : Tag.Value = Reader.ReadInt32()
            Case NbtTagType.TagLong : Tag.Value = Reader.ReadInt64()
            Case NbtTagType.TagFloat : Tag.Value = Reader.ReadFloat()
            Case NbtTagType.TagDouble : Tag.Value = Reader.ReadDouble()
            Case NbtTagType.TagByteArray : Tag.Value = Reader.ReadBytes(Reader.ReadInt32())
            Case NbtTagType.TagString : Tag.Value = Reader.ReadString()
            Case NbtTagType.TagList
                Dim List As New List(Of NbtTag)
                Dim ElemType = Reader.ReadByte()
                Dim Count = Reader.ReadInt32()
                For i = 1 To Count
                    Dim Child As New NbtTag(CType(ElemType, NbtTagType))
                    NbtReadTagBody(Child, Reader)
                    List.Add(Child)
                Next
                Tag.Value = List
            Case NbtTagType.TagCompound : NbtReadCompoundBody(Tag, Reader)
            Case NbtTagType.TagIntArray
                Dim Count = Reader.ReadInt32()
                Dim Arr(Count - 1) As Integer
                For i = 0 To Count - 1 : Arr(i) = Reader.ReadInt32() : Next
                Tag.Value = Arr
            Case NbtTagType.TagLongArray
                Dim Count = Reader.ReadInt32()
                Dim Arr(Count - 1) As Long
                For i = 0 To Count - 1 : Arr(i) = Reader.ReadInt64() : Next
                Tag.Value = Arr
            Case Else
                Throw New InvalidDataException("未知的 NBT 标签类型：" & Tag.Type)
        End Select
    End Sub

    Private Class NbtBinReader
        Private ReadOnly Data As Byte()
        Private Pos As Integer = 0
        Public Sub New(Data As Byte())
            Me.Data = Data
        End Sub
        Private Function Need(Count As Integer) As Integer
            If Pos + Count > Data.Length Then Throw New InvalidDataException("NBT 数据不完整")
            Dim Old = Pos
            Pos += Count
            Return Old
        End Function
        Public Function ReadByte() As Byte
            Return Data(Need(1))
        End Function
        Public Function ReadInt16() As Short
            Dim i = Need(2)
            '注意：VB 中 Byte << n 的结果仍是 Byte（高位截断），必须先转 Integer；
            '且不能直接 UShort→Short 转换（默认溢出检查会对 >32767 的合法无符号值抛异常），需手动符号扩展
            Dim v As Integer = (CInt(Data(i)) << 8) Or CInt(Data(i + 1))
            If v >= &H8000 Then v -= &H10000
            Return CShort(v)
        End Function
        Public Function ReadInt32() As Integer
            Dim i = Need(4)
            Return (CInt(Data(i)) << 24) Or (CInt(Data(i + 1)) << 16) Or (CInt(Data(i + 2)) << 8) Or CInt(Data(i + 3))
        End Function
        Public Function ReadInt64() As Long
            Dim High As Long = ReadInt32() And &HFFFFFFFFL
            Dim Low As Long = ReadInt32() And &HFFFFFFFFL
            Return (High << 32) Or Low
        End Function
        Public Function ReadFloat() As Single
            Dim b = BitConverter.GetBytes(ReadInt32())
            Return BitConverter.ToSingle(b, 0)
        End Function
        Public Function ReadDouble() As Double
            Dim b = BitConverter.GetBytes(ReadInt64())
            Return BitConverter.ToDouble(b, 0)
        End Function
        Public Function ReadBytes(Count As Integer) As Byte()
            Dim i = Need(Count)
            Dim Result(Count - 1) As Byte
            Array.Copy(Data, i, Result, 0, Count)
            Return Result
        End Function
        Public Function ReadString() As String
            Dim Len = ReadInt16() And &HFFFF
            Dim i = Need(Len)
            Return Encoding.UTF8.GetString(Data, i, Len)
        End Function
    End Class

#End Region

#Region "写入"

    ''' <summary>
    ''' 将 NBT 树写回文件（不压缩，servers.dat 使用此格式）。
    ''' </summary>
    Public Sub NbtWriteFile(Path As String, Root As NbtTag)
        If Root.Type <> NbtTagType.TagCompound Then Throw New InvalidDataException("NBT 根节点必须是 Compound")
        Dim Writer As New NbtBinWriter
        Writer.WriteByte(NbtTagType.TagCompound)
        Writer.WriteString(Root.Name)
        NbtWriteCompoundBody(Root, Writer)
        File.WriteAllBytes(Path, Writer.ToArray())
    End Sub

    Private Sub NbtWriteCompoundBody(Tag As NbtTag, Writer As NbtBinWriter)
        For Each Child In CType(Tag.Value, Dictionary(Of String, NbtTag)).Values
            Writer.WriteByte(Child.Type)
            Writer.WriteString(Child.Name)
            NbtWriteTagBody(Child, Writer)
        Next
        Writer.WriteByte(NbtTagType.TagEnd)
    End Sub

    Private Sub NbtWriteTagBody(Tag As NbtTag, Writer As NbtBinWriter)
        Select Case Tag.Type
            Case NbtTagType.TagByte : Writer.WriteByte(CByte(Tag.Value))
            Case NbtTagType.TagShort : Writer.WriteInt16(CShort(Tag.Value))
            Case NbtTagType.TagInt : Writer.WriteInt32(CInt(Tag.Value))
            Case NbtTagType.TagLong : Writer.WriteInt64(CLng(Tag.Value))
            Case NbtTagType.TagFloat : Writer.WriteInt32(BitConverter.ToInt32(BitConverter.GetBytes(CSng(Tag.Value)), 0))
            Case NbtTagType.TagDouble : Writer.WriteInt64(BitConverter.DoubleToInt64Bits(CDbl(Tag.Value)))
            Case NbtTagType.TagByteArray
                Dim Arr = CType(Tag.Value, Byte())
                Writer.WriteInt32(Arr.Length)
                Writer.WriteBytes(Arr)
            Case NbtTagType.TagString : Writer.WriteString(CStr(Tag.Value))
            Case NbtTagType.TagList
                Dim List = CType(Tag.Value, List(Of NbtTag))
                Dim ElemType As NbtTagType = If(List.Count > 0, List(0).Type, NbtTagType.TagEnd)
                Writer.WriteByte(ElemType)
                Writer.WriteInt32(List.Count)
                For Each Child In List : NbtWriteTagBody(Child, Writer) : Next
            Case NbtTagType.TagCompound : NbtWriteCompoundBody(Tag, Writer)
            Case NbtTagType.TagIntArray
                Dim Arr = CType(Tag.Value, Integer())
                Writer.WriteInt32(Arr.Length)
                For Each v In Arr : Writer.WriteInt32(v) : Next
            Case NbtTagType.TagLongArray
                Dim Arr = CType(Tag.Value, Long())
                Writer.WriteInt32(Arr.Length)
                For Each v In Arr : Writer.WriteInt64(v) : Next
            Case Else
                Throw New InvalidDataException("未知的 NBT 标签类型：" & Tag.Type)
        End Select
    End Sub

    Private Class NbtBinWriter
        Private ReadOnly Out As New List(Of Byte)
        Public Sub WriteByte(v As Byte)
            Out.Add(v)
        End Sub
        Public Sub WriteBytes(v As Byte())
            Out.AddRange(v)
        End Sub
        Public Sub WriteInt16(v As Short)
            Dim b = BitConverter.GetBytes(v)
            Out.Add(b(1)) : Out.Add(b(0))
        End Sub
        Public Sub WriteInt32(v As Integer)
            Dim b = BitConverter.GetBytes(v)
            Out.Add(b(3)) : Out.Add(b(2)) : Out.Add(b(1)) : Out.Add(b(0))
        End Sub
        Public Sub WriteInt64(v As Long)
            Dim b = BitConverter.GetBytes(v)
            For i = 7 To 0 Step -1 : Out.Add(b(i)) : Next
        End Sub
        Public Sub WriteString(s As String)
            Dim b = Encoding.UTF8.GetBytes(s)
            If b.Length > &HFFFF Then Throw New InvalidDataException("NBT 字符串过长")
            'CUShort 避免 >32767 时 CShort 溢出
            Dim LenBytes = BitConverter.GetBytes(CUShort(b.Length))
            Out.Add(LenBytes(1)) : Out.Add(LenBytes(0))
            WriteBytes(b)
        End Sub
        Public Function ToArray() As Byte()
            Return Out.ToArray()
        End Function
    End Class

#End Region

End Module
