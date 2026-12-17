@echo off
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "FLAGS=/nologo /codepage:65001 /platform:x64 /optimize+ /r:System.Runtime.Serialization.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll"
"%CSC%" %FLAGS% /target:winexe /resource:alvo.jpg,alvo.jpg /out:Brisa.exe %1 App.cs Desktop.cs Brain.cs Note.cs Auto.cs Voice.cs || exit /b 1
"%CSC%" %FLAGS% /target:exe /define:TESTS /main:Tests /out:Tests.exe App.cs Tests.cs Desktop.cs Brain.cs Note.cs Auto.cs Voice.cs || exit /b 1
Tests.exe >nul || exit /b 1
echo OK
