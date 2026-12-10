@echo off
setlocal
cd /d "%~dp0"

where dotnet >nul 2>&1
if errorlevel 1 (
    echo ERROR: .NET SDK is required to build this mod.
    exit /b 1
)

rem Paths are relative to this Build.bat file.
set "GAME_ROOT=..\.."
set "HARMONY_PATH=%GAME_ROOT%\..\..\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll"

if not exist "%GAME_ROOT%\Assembly-CSharp.dll" (
    echo ERROR: Could not find "%GAME_ROOT%\Assembly-CSharp.dll".
    echo Expected the RimWorld installation two levels above this mod folder.
    exit /b 1
)

if not exist "%GAME_ROOT%\UnityStubs.dll" (
    echo ERROR: Could not find "%GAME_ROOT%\UnityStubs.dll".
    exit /b 1
)

if not exist "%HARMONY_PATH%" (
    echo ERROR: Could not find "%HARMONY_PATH%".
    exit /b 1
)

rem Do not pass relative paths as MSBuild properties.
rem The project computes GameRoot and HarmonyPath from MSBuildProjectDirectory.
dotnet build "Source\Lilly.FixedPawnGenerateDeveloperToolsPatch.csproj" --configuration Release --nologo
if errorlevel 1 exit /b %ERRORLEVEL%

echo.
echo Build succeeded: "1.7\Assemblies\Lilly.FixedPawnGenerateDeveloperToolsPatch.dll"
exit /b 0
