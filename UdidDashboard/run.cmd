@echo off
rem Starts the State Nodal dashboard using the .NET SDK installed for this Windows user.
rem Works even when "dotnet" is not on the PATH of the current terminal.
cd /d "%~dp0"
set "DOTNET=%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe"
if not exist "%DOTNET%" set "DOTNET=dotnet"
set DOTNET_CLI_TELEMETRY_OPTOUT=1
set DOTNET_NOLOGO=1
echo Starting dashboard at http://localhost:5080  (press Ctrl+C to stop)
start "" http://localhost:5080
"%DOTNET%" run --urls http://localhost:5080
