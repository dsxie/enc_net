@echo off
setlocal enabledelayedexpansion

echo ========================================
echo   Kettle SM4 Decryptor - Packing Tool
echo ========================================
echo.

set MSBUILD=C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe
set SOLUTION=%~dp0ConsoleApp1.sln
set DIST=%~dp0KettleSM4Decryptor_Delivery

echo [1/3] Building project...
echo.

if not exist "%MSBUILD%" (
    echo [ERROR] MSBuild not found. Please install .NET Framework SDK.
    pause
    exit /b 1
)

"%MSBUILD%" "%SOLUTION%" /p:Configuration=Debug /nologo /verbosity:quiet

if %ERRORLEVEL% NEQ 0 (
    echo [ERROR] Build failed.
    pause
    exit /b 1
)

echo [OK] Build success.
echo.

echo [2/3] Creating delivery folder...

if exist "%DIST%" rmdir /s /q "%DIST%"
mkdir "%DIST%"

copy "%~dp0ConsoleApp1\bin\Debug\ConsoleApp1.exe" "%DIST%\KettleSM4Decryptor.exe" >nul
copy "%~dp0ConsoleApp1\dll\BouncyCastle.Crypto.dll" "%DIST%\" >nul
copy "%~dp0ConsoleApp1\dll\MyModularity.Printer.dll" "%DIST%\" >nul
copy "%~dp0测试.bat" "%DIST%\" >nul
copy "%~dp0测试数据.json" "%DIST%\" >nul
copy "%~dp0Kettle集成示例.ktr" "%DIST%\" >nul
copy "%~dp0实施手册.md" "%DIST%\" >nul

echo [OK] Delivery folder created: %DIST%
echo.

echo [3/3] Files in package:
echo.
dir /b "%DIST%"

echo.
echo ========================================
echo   Packing complete!
echo   Delivery folder: %DIST%
echo.
echo   Send this folder to field staff.
echo ========================================
echo.
pause
