@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 1
if not exist bin mkdir bin
for %%A in (Paint SaiLiquifyReplay) do (
  "%CSC%" /nologo /debug- /optimize+ /target:winexe /platform:x64 /out:bin\%%A.exe src\%%A.cs
  if errorlevel 1 exit /b 1
)
echo Build OK
