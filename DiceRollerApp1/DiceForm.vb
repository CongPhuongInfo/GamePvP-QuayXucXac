Option Strict On
Option Explicit On

Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Windows.Forms

''' <summary>
''' App quay xuc xac doc lap, tach ra tu game Co Ca Ngua Online (CaNguaOnline).
''' Giu nguyen logic RollDice() va animation "lan xuc xac" (tumble) cua ban goc.
''' </summary>
Public Class DiceForm
    Inherits Form

    ' ===== Du lieu / logic xuc xac (tach tu CaNguaGame.vb) =====
    Private rng As New Random()
    Private DiceValue As Integer = 0
    Private DiceRolled As Boolean = False

    ''' <summary>Quay xuc xac ngau nhien tu 1 den 6 (giong CaNguaGame.RollDice()).</summary>
    Private Function RollDice() As Integer
        DiceValue = rng.Next(1, 7)
        DiceRolled = True
        Return DiceValue
    End Function

    ' ===== Sprite xuc xac (tach tu Form1.vb) =====
    Private diceSprite(6) As Image            ' anh mat xuc xac 1..6 (index 0 khong dung)
    Private diceTumbleSprite(4) As Image       ' anh xuc xac dang lan giua khong trung (dung khi dang quay)
    Private spritesLoaded As Boolean = False

    ' ===== Animation quay xuc xac (tach tu Form1.vb) =====
    Private picDice As Panel
    Private diceAnimTimer As Timer
    Private diceAnimStep As Integer = 0
    Private diceAnimTargetValue As Integer = 1
    Private diceTumbleIndex As Integer = 1
    Private diceFaceShown As Integer = 0       ' 0 = chua do (trang thai cho)
    Private diceAnimRng As New Random()
    Private Const DICE_ANIM_STEPS As Integer = 9
    Private Const DICE_ANIM_INTERVAL_MS As Integer = 70

    ' ===== UI phu =====
    Private btnRoll As Button
    Private lblResult As Label
    Private lblHistory As Label
    Private rollHistory As New List(Of Integer)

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
        Me.Text = "Quay Xuc Xac"
        Me.ClientSize = New Size(260, 340)
        Me.FormBorderStyle = FormBorderStyle.FixedSingle
        Me.MaximizeBox = False
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.BackColor = Color.White

        picDice = New Panel()
        picDice.Location = New Point(98, 30)
        picDice.Size = New Size(64, 64)
        AddHandler picDice.Paint, AddressOf PicDice_Paint
        Me.Controls.Add(picDice)

        btnRoll = New Button()
        btnRoll.Text = "Do xuc xac"
        btnRoll.Location = New Point(60, 110)
        btnRoll.Size = New Size(140, 36)
        AddHandler btnRoll.Click, AddressOf BtnRoll_Click
        Me.Controls.Add(btnRoll)

        lblResult = New Label()
        lblResult.Text = "Ket qua: -"
        lblResult.Font = New Font("Segoe UI", 11.0!, FontStyle.Bold)
        lblResult.TextAlign = ContentAlignment.MiddleCenter
        lblResult.Location = New Point(10, 156)
        lblResult.Size = New Size(240, 28)
        Me.Controls.Add(lblResult)

        lblHistory = New Label()
        lblHistory.Text = "Lich su: (chua co)"
        lblHistory.Font = New Font("Segoe UI", 9.0!)
        lblHistory.ForeColor = Color.DimGray
        lblHistory.Location = New Point(10, 190)
        lblHistory.Size = New Size(240, 130)
        Me.Controls.Add(lblHistory)
    End Sub

    ' ============================================================
    '  SU KIEN BAM NUT
    ' ============================================================
    Private Sub BtnRoll_Click(sender As Object, e As EventArgs)
        If diceAnimTimer IsNot Nothing AndAlso diceAnimTimer.Enabled Then Return ' dang quay, khong cho bam lien

        Dim v As Integer = RollDice()
        rollHistory.Add(v)
        If rollHistory.Count > 12 Then rollHistory.RemoveAt(0)

        StartDiceAnim(v)
    End Sub

    ' ============================================================
    '  ANIMATION QUAY XUC XAC (tach nguyen ban tu Form1.vb)
    ' ============================================================
    Private Sub StartDiceAnim(targetValue As Integer)
        diceAnimTargetValue = targetValue
        diceAnimStep = 0
        diceTumbleIndex = 1
        If diceAnimTimer Is Nothing Then
            diceAnimTimer = New Timer()
            diceAnimTimer.Interval = DICE_ANIM_INTERVAL_MS
            AddHandler diceAnimTimer.Tick, AddressOf DiceAnimTimer_Tick
        End If
        btnRoll.Enabled = False
        diceFaceShown = diceAnimRng.Next(1, 7)
        picDice.Invalidate()
        diceAnimTimer.Start()
    End Sub

    Private Sub DiceAnimTimer_Tick(sender As Object, e As EventArgs)
        diceAnimStep += 1
        If diceAnimStep >= DICE_ANIM_STEPS Then
            diceAnimTimer.Stop()
            diceFaceShown = diceAnimTargetValue
            btnRoll.Enabled = True
            lblResult.Text = "Ket qua: " & diceFaceShown.ToString()
            lblHistory.Text = "Lich su: " & String.Join(", ", rollHistory)
        Else
            diceFaceShown = diceAnimRng.Next(1, 7)
            diceTumbleIndex = ((diceAnimStep - 1) Mod 4) + 1
        End If
        picDice.Invalidate()
    End Sub

    ' ============================================================
    '  VE XUC XAC (tach nguyen ban tu Form1.vb, PicDice_Paint)
    ' ============================================================
    Private Sub PicDice_Paint(sender As Object, e As PaintEventArgs)
        Dim g As Graphics = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim rect As New Rectangle(0, 0, picDice.Width, picDice.Height)
        Dim accent As Color = Color.SteelBlue

        Dim isAnimating As Boolean = (diceAnimTimer IsNot Nothing AndAlso diceAnimTimer.Enabled)

        If isAnimating AndAlso spritesLoaded AndAlso diceTumbleSprite(diceTumbleIndex) IsNot Nothing Then
            ' Dang quay: ve frame "dang lan" (thay goc canh), kem nghieng nhe de tang cam giac xoay 3D that
            Dim oldTransform As Matrix = g.Transform
            Dim angle As Single = CSng(((diceAnimStep * 53) Mod 40) - 20) ' dao qua lai -20..+20 do moi tick
            Dim cx As Single = rect.Width / 2.0F
            Dim cy As Single = rect.Height / 2.0F
            g.TranslateTransform(cx, cy)
            g.RotateTransform(angle)
            g.TranslateTransform(-cx, -cy)
            g.DrawImage(diceTumbleSprite(diceTumbleIndex), rect)
            g.Transform = oldTransform
        ElseIf diceFaceShown >= 1 AndAlso diceFaceShown <= 6 AndAlso spritesLoaded AndAlso diceSprite(diceFaceShown) IsNot Nothing Then
            g.DrawImage(diceSprite(diceFaceShown), rect)
        ElseIf diceFaceShown >= 1 AndAlso diceFaceShown <= 6 Then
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
                        g.DrawString(diceFaceShown.ToString(), fnt, textBrush, New RectangleF(rect.X, rect.Y, rect.Width, rect.Height), sf)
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
