@echo off
rem Copyright 2026 Reem (7T2)
rem Licensed under the Apache License, Version 2.0. See the LICENSE file in the repository root.
rem
rem Builds the rules and the test tool with the compiler that ships with Windows (.NET Framework 4)
rem and runs every recorded test vector. Nothing is installed; the build goes to the TEMP folder.
setlocal
set "HERE=%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto nocsc
set "OUT=%TEMP%\ArabicRulesTests"
if not exist "%OUT%" mkdir "%OUT%"
"%CSC%" /nologo /codepage:65001 /warn:4 "/out:%OUT%\VectorTool.exe" "%HERE%..\src\ArabicRules\Core.cs" "%HERE%..\src\ArabicRules\ArabicText.cs" "%HERE%..\src\ArabicRules\TextUnits.cs" "%HERE%..\src\Optional\WindowsIcuBreaks.cs" "%HERE%VectorTool.cs"
if errorlevel 1 goto buildfailed
"%OUT%\VectorTool.exe" verify "%HERE%vectors"
if errorlevel 1 goto testsfailed
"%OUT%\VectorTool.exe" facade "%HERE%corpus.txt"
if errorlevel 1 goto testsfailed
echo ALL TESTS PASSED
exit /b 0

:nocsc
echo The .NET Framework 4 compiler was not found on this PC.
echo With the .NET SDK installed, run this instead from the tests folder:
echo   dotnet run -c Release -- verify vectors
exit /b 2

:buildfailed
echo BUILD FAILED
exit /b 1

:testsfailed
echo TESTS FAILED
exit /b 1
