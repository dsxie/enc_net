@echo off
REM ============================================================
REM   Kettle SM4 Decryptor - Packaging tool
REM   Builds both the stdin EXE and the HTTP API EXE.
REM
REM   Usage: double-click this file. Output lands in
REM          KettleSM4Decryptor_Delivery\ next to this bat.
REM
REM   Why ASCII only: cmd.exe parses bat files using the system
REM   ANSI codepage (GBK on Chinese Windows). If the bat itself
REM   contains UTF-8 encoded Chinese filenames, cmd misreads the
REM   bytes and treats the surrounding ASCII fragments as new
REM   commands. In particular, if set MSBUILD=... fails to bind,
REM   the later "%MSBUILD%" "%SOLUTION%" line launches whatever
REM   Windows associates with .sln - usually Visual Studio. So
REM   this file stays 100%% ASCII; Chinese filenames are handled
REM   by a sibling PowerShell script that PowerShell reads as
REM   UTF-8 (because that file is saved with a BOM).
REM ============================================================
setlocal

echo ========================================
echo   Kettle SM4 Decryptor - Packaging tool
echo   Output: stdin EXE + HTTP API EXE
echo ========================================
echo.

set MSBUILD=C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe
set SOLUTION=%~dp0ConsoleApp1.sln
set DIST=%~dp0KettleSM4Decryptor_Delivery

if not exist "%MSBUILD%" (
    echo [ERROR] MSBuild.exe not found at %MSBUILD%.
    echo         Install .NET Framework SDK or fix the path.
    pause
    exit /b 1
)

echo [1/4] Building Release configuration...
"%MSBUILD%" "%SOLUTION%" /p:Configuration=Release /nologo /verbosity:quiet
if errorlevel 1 (
    echo [ERROR] Build failed.
    pause
    exit /b 1
)
echo [OK] Build succeeded.
echo.

echo [2/4] Preparing delivery directory...
if exist "%DIST%" rmdir /s /q "%DIST%"
mkdir "%DIST%"
echo [OK] %DIST%
echo.

echo [3/4] Copying ASCII-named artifacts...
copy "%~dp0ConsoleApp1\bin\Release\ConsoleApp1.exe"        "%DIST%\KettleSM4Decryptor.exe"      >nul
copy "%~dp0ConsoleApp1.Api\bin\Release\KettleSM4DecryptorApi.exe" "%DIST%\KettleSM4DecryptorApi.exe" >nul
copy "%~dp0ConsoleApp1\dll\BouncyCastle.Crypto.dll"        "%DIST%\"                             >nul
copy "%~dp0ConsoleApp1\dll\MyModularity.Printer.dll"       "%DIST%\"                             >nul
copy "%~dp0test_legacy.bat"                                "%DIST%\"                             >nul
copy "%~dp0test_api.bat"                                   "%DIST%\"                             >nul
copy "%~dp0test_data.json"                                 "%DIST%\"                             >nul
echo [OK] ASCII-named artifacts in place.
echo.

echo [4/4] Copying Chinese-named files via PowerShell...
if exist "%~dp0_copy_cn.ps1" (
    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0_copy_cn.ps1"
    if errorlevel 1 (
        echo [WARN] Some Chinese-named files may not have been copied.
    ) else (
        echo [OK] Chinese-named files copied.
    )
) else (
    echo [WARN] _copy_cn.ps1 not found, skipping Chinese-named files.
)
echo.

echo ========================================
echo   Delivery directory contents:
echo.
dir /b "%DIST%"
echo.
echo   Pack complete!
echo   Delivery directory: %DIST%
echo.
echo   Next steps:
echo     1. Send the entire KettleSM4Decryptor_Delivery
echo        folder to field staff.
echo     2. On the target machine, double-click
echo        KettleSM4DecryptorApi.exe to start the service.
echo     3. Double-click test_api.bat to verify health.
echo     4. Configure Kettle HTTP client step:
echo        POST http://target-ip:8088/decrypt
echo ========================================
echo.
pause