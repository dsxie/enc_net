@echo off
chcp 65001 >nul

setlocal enabledelayedexpansion

echo ========================================
echo   Kettle SM4 解密工具 - 打包脚本
echo   编译项目并生成交付目录
echo ========================================
echo.

set MSBUILD=C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe
set SOLUTION=%~dp0ConsoleApp1.sln
set DIST=%~dp0KettleSM4Decryptor_交付包

REM ===== 第 1 步：编译 =====
echo [1/3] 正在编译项目...
echo.

if not exist "%MSBUILD%" (
    echo [!] 未找到 MSBuild，请确认已安装 .NET Framework SDK。
    pause
    exit /b 1
)

"%MSBUILD%" "%SOLUTION%" /p:Configuration=Debug /nologo /verbosity:quiet

if %ERRORLEVEL% NEQ 0 (
    echo [!] 编译失败，请检查代码。
    pause
    exit /b 1
)

echo [OK] 编译成功
echo.

REM ===== 第 2 步：创建交付目录 =====
echo [2/3] 正在创建交付目录...

if exist "%DIST%" rmdir /s /q "%DIST%"
mkdir "%DIST%"

REM 复制 EXE 和 DLL
copy "%~dp0ConsoleApp1\bin\Debug\ConsoleApp1.exe" "%DIST%\KettleSM4Decryptor.exe" >nul
copy "%~dp0ConsoleApp1\dll\BouncyCastle.Crypto.dll" "%DIST%\" >nul
copy "%~dp0ConsoleApp1\dll\MyModularity.Printer.dll" "%DIST%\" >nul

REM 复制测试文件和文档
copy "%~dp0测试.bat" "%DIST%\" >nul
copy "%~dp0测试数据.json" "%DIST%\" >nul
copy "%~dp0Kettle集成示例.ktr" "%DIST%\" >nul
copy "%~dp0实施手册.md" "%DIST%\" >nul

echo [OK] 交付目录已生成：%DIST%
echo.

REM ===== 第 3 步：列出文件 =====
echo [3/3] 交付包内容：
echo.
dir /b "%DIST%"
echo.

REM ===== 计算总大小 =====
set TOTAL=0
for %%f in ("%DIST%\*") do set /a TOTAL+=%%~zf
set /a TOTALKB=TOTAL/1024

echo.
echo ========================================
echo  打包完成！
echo  交付目录：%DIST%
echo  总大小：%TOTALKB% KB
echo.
echo  将 "%DIST%" 文件夹整体发给现场实施人员即可。
echo ========================================

pause
