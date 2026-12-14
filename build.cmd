@echo off
setlocal
cd /d "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo The .NET Framework 4 compiler was not found on this computer.
  exit /b 1
)

if not exist "build" mkdir "build"

set "REFS=/r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll"

echo Compiling the setup stub...
"%CSC%" /nologo /target:winexe /out:"build\Stub.exe" %REFS% "Stub.cs"
if errorlevel 1 exit /b 1

echo Compiling the uninstaller...
"%CSC%" /nologo /target:winexe /out:"build\Uninstall.exe" %REFS% "Uninstall.cs"
if errorlevel 1 exit /b 1

echo Compiling the builder...
"%CSC%" /nologo /target:winexe /out:"InstallerBuilder.exe" /win32icon:"app.ico" "/resource:build\Stub.exe,StubPayload" "/resource:build\Uninstall.exe,UninstallStub" %REFS% "Builder.cs" "Package.cs" "IconTool.cs" "SignTool.cs"
if errorlevel 1 exit /b 1

echo Done: InstallerBuilder.exe
exit /b 0
