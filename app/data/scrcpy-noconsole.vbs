' Local modification: use the optional Windows drop launcher for files.
Set fs = CreateObject("Scripting.FileSystemObject")
Set shell = CreateObject("Wscript.Shell")
launcher = fs.BuildPath(fs.GetParentFolderName(WScript.ScriptFullName), "PhoneDrop.exe")
useLauncher = fs.FileExists(launcher)
For Each Arg In WScript.Arguments
    If Not fs.FileExists(Arg) Then useLauncher = False
Next
If useLauncher Then
    launchLine = """" & launcher & """"
    For Each Arg In WScript.Arguments
        launchLine = launchLine & " """ & fs.GetAbsolutePathName(Arg) & """"
    Next
    shell.Run launchLine, 1, False
    WScript.Quit
End If

strCommand = "cmd /c scrcpy.exe"

For Each Arg In WScript.Arguments
    strCommand = strCommand & " """ & replace(Arg, """", """""""""") & """"
Next

CreateObject("Wscript.Shell").Run strCommand, 0, false
