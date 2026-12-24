@echo off
setlocal

set PROJECT=%~dp0TwitchAudio.csproj
set OUTPUT=%~dp0bin\Release
set TARGET=Z:\PLugins Dev\TwitchAudio
set SKIP=*.pdb
if not exist "%~dp0libmpv-2.dll" set SKIP=*.pdb libmpv-2.dll

echo Building Release...
dotnet build "%PROJECT%" -c Release
if errorlevel 1 goto :builderror

if not exist "%OUTPUT%\TwitchAudio.dll" (
    echo.
    echo Build output not found at %OUTPUT%.
    exit /b 1
)

if not exist "Z:\" (
    echo.
    echo Drive Z: is not available.
    exit /b 1
)

echo.
echo Copying to %TARGET%...
robocopy "%OUTPUT%" "%TARGET%" /MIR /XD "%OUTPUT%\TwitchAudio" /XF %SKIP% /R:3 /W:1 /NFL /NDL /NJH /NP
if errorlevel 8 goto :copyerror

echo.
echo Twitchy Player deployed to %TARGET%
echo Dev Plugin Location: %TARGET%\TwitchAudio.dll
if not exist "%TARGET%\libmpv-2.dll" (
    echo.
    echo Warning: libmpv-2.dll is missing, so this build can't play audio.
    echo Put it in %~dp0 and run this again.
)
exit /b 0

:builderror
echo.
echo Build failed.
exit /b 1

:copyerror
echo.
echo Copy failed. If the game is running, unload Twitchy Player in /xlplugins and run this again.
exit /b 1
