@echo off
rem Codepper DPI kurulumu: Program Files'a kopyalar, masaustu ve Baslat kisayolu olusturur.
rem Metinler bilerek ASCII: .bat dosyalarinda Turkce karakter kod sayfasina gore bozulur.
title Codepper DPI Kurulum

rem yonetici degilsek kendimizi yonetici olarak yeniden baslat
net session >nul 2>&1
if errorlevel 1 (
    powershell -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)

tasklist /FI "IMAGENAME eq CodepperDPI.exe" | find /I "CodepperDPI.exe" >nul
if not errorlevel 1 (
    rem zorla kapatmiyoruz: duzgun cikis DNS ayarini geri yukler
    echo Codepper DPI su an acik. Tepsideki simgeye sag tiklayip "Cikis" de, sonra kur.bat'i yeniden calistir.
    pause
    exit /b 1
)

set "HEDEF=%ProgramFiles%\Codepper DPI"
echo Kuruluyor: %HEDEF%
robocopy "%~dp0." "%HEDEF%" /E /XF kur.bat >nul
if errorlevel 8 (
    echo Dosyalar kopyalanamadi. Antivirus engelliyor olabilir.
    pause
    exit /b 1
)

powershell -NoProfile -Command "$w = New-Object -ComObject WScript.Shell; foreach ($d in @([Environment]::GetFolderPath('CommonDesktopDirectory'), [Environment]::GetFolderPath('CommonPrograms'))) { $s = $w.CreateShortcut((Join-Path $d 'Codepper DPI.lnk')); $s.TargetPath = Join-Path $env:ProgramFiles 'Codepper DPI\CodepperDPI.exe'; $s.WorkingDirectory = Join-Path $env:ProgramFiles 'Codepper DPI'; $s.Save() }"

echo.
echo Kurulum tamamlandi. Masaustundeki "Codepper DPI" kisayolundan acabilirsin.
start "" "%HEDEF%\CodepperDPI.exe"
timeout /t 4 >nul
