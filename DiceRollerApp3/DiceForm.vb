Option Strict On
Option Explicit On

Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Windows.Forms

''' <summary>
''' App quay 3 xuc xac cung luc, tach ra tu game Co Ca Ngua Online (CaNguaOnline).
''' Giu nguyen logic RollDice() va animation "lan xuc xac" (tumble) cua ban goc,
''' nhan ban thanh mang 3 phan tu de quay doc lap tung con nhung hien thi cung luc.
''' </summary>
Public Class DiceForm
    Inherits Form

    Private Const DICE_COUNT As Integer = 3

    ' ===== Du lieu / logic xuc xac (tach tu CaNguaGame.vb, nhan ban x3) =====
    Private rng As New Random()
    Private DiceValue(DICE_COUNT - 1) As Integer
    Private DiceRolled As Boolean = False

    ''' <summary>Quay ca 3 xuc xac, moi con ngau nhien tu 1 den 6 (giong CaNguaGame.RollDice()).</summary>
    Private Function RollDice() As Integer()
        For i As Integer = 0 To DICE_COUNT - 1
            DiceValue(i) = rng.Next(1, 7)
        Next i
        DiceRolled = True
        Return DiceValue
    End Function

    ' ===== Sprite xuc xac (tach tu Form1.vb, dung chung cho ca 3 con) =====
    Private diceSprite(6) As Image             ' anh mat xuc xac 1..6 (index 0 khong dung)
    Private diceTumbleSprite(4) As Image        ' anh xuc xac dang lan giua khong trung (dung khi dang quay)
    Private spritesLoaded As Boolean = False

    ' ===== Animation quay xuc xac (tach tu Form1.vb, nhan ban x3 + lech nhip nhe) =====
    Private picDice(DICE_COUNT - 1) As Panel
    Private diceAnimTimer As Timer
    Private diceAnimStep As Integer = 0
    Private diceAnimTargetValue(DICE_COUNT - 1) As Integer
    Private diceTumbleIndex(DICE_COUNT - 1) As Integer
    Private diceFaceShown(DICE_COUNT - 1) As Integer   ' 0 = chua do (trang thai cho)
    Private diceAnimRng As New Random()
    Private diceStopStep(DICE_COUNT - 1) As Integer    ' moi con dung lai o 1 buoc hoi khac nhau cho tu nhien
    Private Const DICE_ANIM_STEPS As Integer = 9        ' so buoc toi thieu, con cuoi se dung o day
    Private Const DICE_ANIM_INTERVAL_MS As Integer = 70

    ' ===== UI phu =====
    Private btnRoll As Button
    Private lblResult As Label
    Private lblHistory As Label
    Private rollHistory As New List(Of String)

    Public Sub New()
        LoadSprites()
        InitUI()
    End Sub

    ' ============================================================
    '  LOAD SPRITE (co fallback ve hinh khoi neu thieu file)
    ' ============================================================
    Private Sub LoadSprites()
        Try
            Dim dir As String = Path.Combine(Application.StartupPath, "Assets")
            Dim v As Integer
            For v = 1 To 6
                diceSprite(v) = LoadImg(dir, "dice_" & v.ToString() & ".png")
            Next v
            Dim t As Integer
            For t = 1 To 4
                diceTumbleSprite(t) = LoadImg(dir, "dice_roll_" & t.ToString() & ".png")
            Next t
            spritesLoaded = True
        Catch
            spritesLoaded = False
        End Try
    End Sub

    Private Function LoadImg(dir As String, name As String) As Image
        Dim p As String = Path.Combine(dir, name)
        If File.Exists(p) Then Return Image.FromFile(p)
        Return Nothing
    End Function

    ' ============================================================
    '  GIAO DIEN
    ' ============================================================
    Private Sub InitUI()
        Me.Text = "Quay 3 Xuc Xac"
        Me.ClientSize = New Size(360, 340)
        Me.FormBorderStyle = FormBorderStyle.FixedSingle
        Me.MaximizeBox = False
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.BackColor = Color.White

        ' 3 o xuc xac dat canh nhau, cach deu
        Dim diceSize As Integer = 80
        Dim gap As Integer = 20
        Dim totalWidth As Integer = diceSize * DICE_COUNT + gap * (DICE_COUNT - 1)
        Dim startX As Integer = (Me.ClientSize.Width - totalWidth) \ 2

        For i As Integer = 0 To DICE_COUNT - 1
            Dim p As New Panel()
            p.Location = New Point(startX + i * (diceSize + gap), 30)
            p.Size = New Size(diceSize, diceSize)
            Dim idx As Integer = i ' capture cho closure
            AddHandler p.Paint, Sub(sender As Object, e As PaintEventArgs) PaintOneDice(e.Graphics, p, idx)
            Me.Controls.Add(p)
            picDice(i) = p
        Next i

        btnRoll = New Button()
        btnRoll.Text = "Do xuc xac"
        btnRoll.Location = New Point(110, 130)
        btnRoll.Size = New Size(140, 36)
        AddHandler btnRoll.Click, AddressOf BtnRoll_Click
        Me.Controls.Add(btnRoll)

        lblResult = New Label()
        lblResult.Text = "Ket qua: -"
        lblResult.Font = New Font("Segoe UI", 11.0!, FontStyle.Bold)
        lblResult.TextAlign = ContentAlignment.MiddleCenter
        lblResult.Location = New Point(10, 176)
        lblResult.Size = New Size(340, 28)
        Me.Controls.Add(lblResult)

        lblHistory = New Label()
        lblHistory.Text = "Lich su: (chua co)"
        lblHistory.Font = New Font("Segoe UI", 9.0!)
        lblHistory.ForeColor = Color.DimGray
        lblHistory.Location = New Point(10, 210)
        lblHistory.Size = New Size(340, 110)
        Me.Controls.Add(lblHistory)
    End Sub

    ' ============================================================
    '  SU KIEN BAM NUT
    ' ============================================================
    Private Sub BtnRoll_Click(sender As Object, e As EventArgs)
        If diceAnimTimer IsNot Nothing AndAlso diceAnimTimer.Enabled Then Return ' dang quay, khong cho bam lien

        Dim values As Integer() = RollDice()
        Dim sum As Integer = 0
        For i As Integer = 0 To DICE_COUNT - 1
            sum += values(i)
        Next i
        rollHistory.Add(String.Join("-", values) & " (tong " & sum.ToString() & ")")
        If rollHistory.Count > 8 Then rollHistory.RemoveAt(0)

        StartDiceAnim(values)
    End Sub

    ' ============================================================
    '  ANIMATION QUAY XUC XAC (mo rong tu Form1.vb cho ca 3 con)
    ' ============================================================
    Private Sub StartDiceAnim(targetValues As Integer())
        For i As Integer = 0 To DICE_COUNT - 1
            diceAnimTargetValue(i) = targetValues(i)
            diceTumbleIndex(i) = 1
            diceFaceShown(i) = diceAnimRng.Next(1, 7)
            ' moi con dung lai lech nhau 1-2 buoc de trong tu nhien hon, thay vi dung dong loat
            diceStopStep(i) = DICE_ANIM_STEPS + i * 2
        Next i
        diceAnimStep = 0

        If diceAnimTimer Is Nothing Then
            diceAnimTimer = New Timer()
            diceAnimTimer.Interval = DICE_ANIM_INTERVAL_MS
            AddHandler diceAnimTimer.Tick, AddressOf DiceAnimTimer_Tick
        End If
        btnRoll.Enabled = False
        For i As Integer = 0 To DICE_COUNT - 1
            picDice(i).Invalidate()
        Next i
        diceAnimTimer.Start()
    End Sub

    Private Sub DiceAnimTimer_Tick(sender As Object, e As EventArgs)
        diceAnimStep += 1
        Dim allStopped As Boolean = True

        For i As Integer = 0 To DICE_COUNT - 1
            If diceAnimStep >= diceStopStep(i) Then
                diceFaceShown(i) = diceAnimTargetValue(i)
            Else
                diceFaceShown(i) = diceAnimRng.Next(1, 7)
                diceTumbleIndex(i) = ((diceAnimStep - 1) Mod 4) + 1
                allStopped = False
            End If
            picDice(i).Invalidate()
        Next i

        If allStopped Then
            diceAnimTimer.Stop()
            btnRoll.Enabled = True
            lblResult.Text = "Ket qua: " & String.Join(" - ", DiceValue)
            lblHistory.Text = "Lich su: " & String.Join(" | ", rollHistory)
        End If
    End Sub

    ' ============================================================
    '  VE 1 XUC XAC (mo rong tu Form1.vb, PicDice_Paint, dung cho tung con theo index)
    ' ============================================================
    Private Sub PaintOneDice(g As Graphics, panel As Panel, idx As Integer)
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim rect As New Rectangle(0, 0, panel.Width, panel.Height)
        Dim accent As Color = Color.SteelBlue

        Dim isAnimating As Boolean = (diceAnimTimer IsNot Nothing AndAlso diceAnimTimer.Enabled AndAlso diceAnimStep < diceStopStep(idx))

        If isAnimating AndAlso spritesLoaded AndAlso diceTumbleSprite(diceTumbleIndex(idx)) IsNot Nothing Then
            ' Dang quay: ve frame "dang lan" (thay goc canh), kem nghieng nhe de tang cam giac xoay 3D that
            Dim oldTransform As Matrix = g.Transform
            Dim angle As Single = CSng(((diceAnimStep * 53 + idx * 17) Mod 40) - 20) ' dao qua lai -20..+20 do, lech theo idx
            Dim cx As Single = rect.Width / 2.0F
            Dim cy As Single = rect.Height / 2.0F
            g.TranslateTransform(cx, cy)
            g.RotateTransform(angle)
            g.TranslateTransform(-cx, -cy)
            g.DrawImage(diceTumbleSprite(diceTumbleIndex(idx)), rect)
            g.Transform = oldTransform
        ElseIf diceFaceShown(idx) >= 1 AndAlso diceFaceShown(idx) <= 6 AndAlso spritesLoaded AndAlso diceSprite(diceFaceShown(idx)) IsNot Nothing Then
            g.DrawImage(diceSprite(diceFaceShown(idx)), rect)
        ElseIf diceFaceShown(idx) >= 1 AndAlso diceFaceShown(idx) <= 6 Then
            ' Fallback: khong co sprite, ve khoi trang + so
            Using b As New SolidBrush(Color.White)
                g.FillRectangle(b, rect)
            End Using
            Using pen As New Pen(accent, 3)
                g.DrawRectangle(pen, 1, 1, rect.Width - 2, rect.Height - 2)
            End Using
            Using sf As New StringFormat()
                sf.Alignment = StringAlignment.Center
                sf.LineAlignment = StringAlignment.Center
                Using fnt As New Font("Segoe UI", 26.0!, FontStyle.Bold)
                    Using textBrush As New SolidBrush(accent)
                        g.DrawString(diceFaceShown(idx).ToString(), fnt, textBrush, New RectangleF(rect.X, rect.Y, rect.Width, rect.Height), sf)
                    End Using
                End Using
            End Using
        Else
            ' Chua do: khung cho voi dau "-"
            Using pen As New Pen(Color.LightGray, 2)
                g.DrawRectangle(pen, 1, 1, rect.Width - 2, rect.Height - 2)
            End Using
            Using sf As New StringFormat()
                sf.Alignment = StringAlignment.Center
                sf.LineAlignment = StringAlignment.Center
                Using fnt As New Font("Segoe UI", 26.0!, FontStyle.Bold)
                    Using textBrush As New SolidBrush(Color.LightGray)
                        g.DrawString("-", fnt, textBrush, New RectangleF(rect.X, rect.Y, rect.Width, rect.Height), sf)
                    End Using
                End Using
            End Using
        End If
    End Sub

End Class
