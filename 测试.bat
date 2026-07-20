@echo off
chcp 65001 >nul

echo ================================================
echo     Kettle SM4 解密工具 - 功能测试
echo     双击本文件即可验证工具是否正常
echo ================================================
echo.

REM 检查 EXE 是否存在
if not exist "%~dp0KettleSM4Decryptor.exe" (
    echo [!] 未找到 KettleSM4Decryptor.exe
    echo     请确认 测试.bat 和主程序在同一目录下。
    echo.
    pause
    exit /b 1
)

REM 检查测试数据是否存在
if not exist "%~dp0测试数据.json" (
    echo [!] 未找到 测试数据.json
    echo     请确认 测试.bat 和测试数据在同一目录下。
    echo.
    pause
    exit /b 1
)

echo [1/3] 正在测试工具能否正常运行...
echo.

REM 执行解密（将测试数据从 stdin 传入 EXE）
type "%~dp0测试数据.json" | "%~dp0KettleSM4Decryptor.exe"

echo.
echo ================================================
echo  结果说明：
echo.
echo  - 如果看到 "name" 字段显示中文姓名（如"张三"）
echo    说明工具运行正常，可以对接 Kettle。
echo.
echo  - 如果 name 字段还是 encryv1_ 开头或报错
echo    请检查 .NET Framework 或联系开发人员。
echo ================================================
echo.

pause
