@echo off
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File WebView.ps1 || exit /b 1
set "FLAGS=/lib:"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\WPF" /r:WindowsBase.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:obj\w\lib\net462\Microsoft.Web.WebView2.Core.dll /resource:obj\w\lib\net462\Microsoft.Web.WebView2.Core.dll,Core.dll /resource:obj\w\build\native\x64\WebView2Loader.dll,Loader.dll /resource:obj\w\LICENSE.txt,WebView2License /resource:obj\w\NOTICE.txt,WebView2Notice /resource:Realtime.html,Realtime.html /resource:testdata\abrir.pcm,abrir.pcm /nologo /codepage:65001 /platform:x64 /optimize+ /r:System.Runtime.Serialization.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll"
"%CSC%" %FLAGS% /target:winexe /out:Brisa.exe %1 App.cs Desktop.cs Brain.cs Note.cs Auto.cs Hybrid.cs Voice.cs CodexAudio.cs WebAudio.cs FloatingBar.cs || exit /b 1
"%CSC%" %FLAGS% /target:exe /define:TESTS /main:Tests /out:Tests.exe App.cs Tests.cs Desktop.cs Brain.cs Note.cs Auto.cs Hybrid.cs Voice.cs CodexAudio.cs WebAudio.cs FloatingBar.cs || exit /b 1
Tests.exe >nul || exit /b 1
echo OK
