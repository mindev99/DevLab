@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
set "rc=1"
set "cli="
set "builder="

rem Check the SDK selected for this folder, not just the presence of a runtime.
for %%I in (dotnet.exe) do set "cli=%%~$PATH:I"
if not defined cli if defined DOTNET_ROOT if exist "%DOTNET_ROOT%\dotnet.exe" set "cli=%DOTNET_ROOT%\dotnet.exe"
if not defined cli if exist "%ProgramFiles%\dotnet\dotnet.exe" set "cli=%ProgramFiles%\dotnet\dotnet.exe"
if not defined cli goto desktop
"%cli%" --version 2>nul | "%SystemRoot%\System32\findstr.exe" /r /b "[6-9]\. [1-9][0-9][0-9]*\." >nul
if errorlevel 1 goto desktop

echo Building with .NET SDK:
"%cli%" --version
"%cli%" build "__PROJECT__.csproj" --configuration Release --nologo --verbosity minimal
set "rc=%errorlevel%"
goto result

:desktop
rem A standalone desktop MSBuild installation can build without the dotnet CLI.
set "vswhere=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if exist "%vswhere%" for /f "usebackq delims=" %%I in (`"%vswhere%" -latest -products * -requires Microsoft.Component.MSBuild -find MSBuild\Current\Bin\MSBuild.exe`) do set "builder=%%I"
if not defined builder for %%I in (MSBuild.exe) do set "builder=%%~$PATH:I"
if not defined builder (
    echo No compatible .NET SDK or MSBuild found. The .NET runtime alone cannot build plugins.
    echo Install a .NET SDK supporting C# 10 ^(6.0 or newer^) and check dotnet --version.
    echo Alternatively install MSBuild 17+ with the .NET Framework 4.8 targeting pack.
    goto finish
)
echo Building with desktop MSBuild:
"%builder%" "__PROJECT__.csproj" /nologo /t:Build /p:Configuration=Release /p:Platform=AnyCPU /v:minimal
set "rc=%errorlevel%"

:result
if "%rc%"=="0" echo Ready: bin\Release\__PROJECT__.dll
:finish
popd
if /i not "%~1"=="--no-pause" pause
exit /b %rc%
