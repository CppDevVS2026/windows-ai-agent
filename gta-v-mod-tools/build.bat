@echo off
REM ================================================================
REM  GTA V Mod Tools — Build Script
REM  Uses ONLY native Windows 10 .NET Framework components.
REM  No Visual Studio, no .NET SDK, no NuGet required.
REM ================================================================

set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set OUT=bin\GtaVModTools.exe
set FW=C:\Windows\Microsoft.NET\Framework64\v4.0.30319

echo.
echo  GTA V Mod Tools — Build
echo  =======================
echo  Compiler: %CSC%
echo.

if not exist bin mkdir bin

echo  Compiling...
"%CSC%" /nologo /target:winexe /out:"%OUT%" ^
    /r:"%FW%\System.dll" ^
    /r:"%FW%\System.Core.dll" ^
    /r:"%FW%\System.Drawing.dll" ^
    /r:"%FW%\System.Windows.Forms.dll" ^
    /r:"%FW%\Microsoft.CSharp.dll" ^
    /r:"%FW%\System.Xml.dll" ^
    /optimize+ ^
    /warn:4 ^
    src\Program.cs ^
    src\MainForm.cs ^
    src\ILDisassembler.cs ^
    src\CSharpReconstructor.cs ^
    src\CompilerEngine.cs ^
    src\SyntaxHighlighter.cs ^
    src\GtaVTemplates.cs

if %ERRORLEVEL% neq 0 (
    echo.
    echo  BUILD FAILED
    exit /b 1
)

echo.
echo  BUILD SUCCEEDED
echo  Output: %OUT%
echo.
echo  Run with: bin\GtaVModTools.exe
