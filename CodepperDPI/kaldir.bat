@echo off
rem Codepper DPI'i kaldirir: kisayollar, acilis gorevi, ayarlar ve program klasoru.
title Codepper DPI Kaldir

net session >nul 2>&1
if errorlevel 1 (
    powershell -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)

tasklist /FI "IMAGENAME eq CodepperDPI.exe" | find /I "CodepperDPI.exe" >nul
if not errorlevel 1 (
    rem zorla kapatmiyoruz: duzgun cikis DNS ayarini geri yukler
    echo Codepper DPI su an acik. Tepsideki simgeye sag tiklayip "Cikis" de, sonra kaldir.bat'i yeniden calistir.
    pause
    exit /b 1
)

schtasks /Delete /TN CodepperDPI /F >nul 2>&1
powershell -NoProfile -Command "foreach ($d in @([Environment]::GetFolderPath('CommonDesktopDirectory'), [Environment]::GetFolderPath('CommonPrograms'))) { Remove-Item (Join-Path $d 'Codepper DPI.lnk') -ErrorAction SilentlyContinue }"
rmdir /S /Q "%LOCALAPPDATA%\CodepperDPI" >nul 2>&1

echo Codepper DPI kaldirildi.
timeout /t 3 >nul
rem yalnizca Program Files'taki kurulu kopyayi sil; baska yerden calistirildiysa klasore dokunma
if /I "%~dp0"=="%ProgramFiles%\Codepper DPI\" (
    cd /d "%TEMP%"
    rem (goto) numarasi: calisan .bat kendini silerken hata vermesin
    (goto) 2>nul & rmdir /S /Q "%ProgramFiles%\Codepper DPI"
)
