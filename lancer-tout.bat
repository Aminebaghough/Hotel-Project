@echo off
chcp 65001 >nul
title HotelApp - Lanceur Web + Desktop
cd /d "%~dp0"

echo Fermeture des anciennes instances si ouvertes...
taskkill /f /im HotelApp.Web.exe >nul 2>&1
taskkill /f /im HotelApp.Desktop.exe >nul 2>&1
timeout /t 1 /nobreak >nul

echo Demarrage du Front-Office Web (HotelApp.Web)...
start "HotelApp.Web (Site)" cmd /k "dotnet run --project HotelApp.Web\HotelApp.Web\HotelApp.Web.csproj --launch-profile https"

echo Demarrage du Back-Office Desktop (HotelApp.Desktop)...
start "HotelApp.Desktop (Back-office)" cmd /k "dotnet run --project HotelBackend\HotelApp.Desktop\HotelApp.Desktop.csproj"

echo.
echo Les deux applications demarrent dans leurs fenetres respectives.
echo Web : https://localhost:7130 (ou http://localhost:5195)
pause
