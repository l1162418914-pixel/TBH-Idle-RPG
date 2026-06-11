Option Explicit

Dim fso, sh, root, exe, buildCmd, rc, q

q = Chr(34)
Set fso = CreateObject("Scripting.FileSystemObject")
Set sh = CreateObject("WScript.Shell")
root = fso.GetParentFolderName(WScript.ScriptFullName)
exe = root & "\Build\TBH_CQ.exe"
buildCmd = "cmd /c " & q & root & "\BUILD.cmd" & q

If Not fso.FileExists(exe) Then
    Dim answer
    answer = MsgBox("Build\TBH_CQ.exe not found." & vbCrLf & vbCrLf & "Build now? (2-5 min, close Unity first)", 4 + 32, "TBH CQ")
    If answer <> 6 Then WScript.Quit 1
    sh.Run buildCmd, 1, True
End If

If Not fso.FileExists(exe) Then
    MsgBox "Build incomplete. Run BUILD.cmd first.", 16, "TBH CQ"
    WScript.Quit 1
End If

sh.Run "taskkill /IM TBH_CQ.exe /F", 0, True
WScript.Sleep 600
sh.CurrentDirectory = root & "\Build"
rc = sh.Run(q & exe & q & " --desktop", 1, False)

If rc <> 0 Then
    MsgBox "Failed to start TBH_CQ.exe (code " & rc & ").", 16, "TBH CQ"
End If
