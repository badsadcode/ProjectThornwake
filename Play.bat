@echo off
cd /d "%~dp0"
dotnet build || (pause & exit /b 1)
"F:\Godot4.8\Godot_v4.8-stable_mono_win64_console.exe" --headless --import
start "" "F:\Godot4.8\Godot_v4.8-stable_mono_win64.exe" --path "%cd%"
