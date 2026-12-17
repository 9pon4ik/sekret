@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:assets\Sekret.ico /resource:assets\sekret.png,sekret.png /out:Sekret.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.Xml.dll src\*.cs
if errorlevel 1 goto failed
echo Built Sekret.exe
if /I not "%~1"=="test" goto done
start "" /wait ".\Sekret.exe" --test results.xml
if errorlevel 1 goto failed
type results.xml
start "" /wait ".\Sekret.exe" --smoke window.txt
if errorlevel 1 goto failed
type window.txt
:done
popd
exit /b 0
:failed
echo Build or test failed.
popd
exit /b 1
