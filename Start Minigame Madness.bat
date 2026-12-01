@echo off
rem ==========================================================
rem  Minigame Madness starten: dubbelklik op dit bestand.
rem  1. Maakt de online server wakker (gratis Render-server slaapt na 15 min)
rem  2. Bouwt de game als die nog niet gebouwd is (eenmalig, duurt een paar minuten)
rem  3. Start de game (volledig scherm, F11 = venster)
rem ==========================================================
title Minigame Madness
cd /d "%~dp0"

set SERVER=https://minigame-madness-06au.onrender.com
set GAME=unity\MinigameMadness\Builds\Windows\MinigameMadness.exe
set UNITY=C:\Program Files\Unity\Hub\Editor\6000.2.3f1\Editor\Unity.exe

echo.
echo   MINIGAME MADNESS
echo   ----------------
echo.

rem ---- 1. Server wakker maken (max ~90 sec proberen) ----
echo   Server wakker maken...
set /a tries=0
:wachten
curl -s -f -m 10 -o nul "%SERVER%/health"
if %errorlevel%==0 goto server_ok
set /a tries+=1
if %tries% geq 9 goto server_traag
echo   ...nog even geduld (server start op)
goto wachten
:server_traag
echo   Server reageert nog niet. De game blijft het zelf opnieuw proberen.
goto game
:server_ok
echo   Server is wakker!

rem ---- 2. Game bouwen als hij er nog niet is ----
:game
if exist "%GAME%" goto starten
echo.
echo   De game is nog niet gebouwd. Nu bouwen (eenmalig, een paar minuten)...
if not exist "%UNITY%" (
    echo   Unity 6000.2.3f1 niet gevonden op "%UNITY%".
    echo   Installeer die versie via Unity Hub, of bouw de game in Unity: menu Minigame Madness ^> Build Windows.
    pause
    exit /b 1
)
"%UNITY%" -batchmode -quit -projectPath "%~dp0unity\MinigameMadness" -executeMethod ProjectSetup.BuildWindows -logFile "%~dp0build.log"
if not exist "%GAME%" (
    echo   Bouwen mislukt. Kijk in build.log wat er mis ging.
    pause
    exit /b 1
)

rem ---- 3. Starten ----
:starten
echo.
echo   Game starten... Scan de QR-code met je telefoon en druk op SPATIE om te beginnen.
start "" "%GAME%"
ping -n 4 127.0.0.1 >nul
