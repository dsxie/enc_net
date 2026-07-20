@echo off

echo ================================================
echo     Kettle SM4 Decryptor - Test Tool
echo     Double click to verify the tool works
echo ================================================
echo.

if not exist "%~dp0KettleSM4Decryptor.exe" (
    echo [ERROR] KettleSM4Decryptor.exe not found.
    echo        Please run this bat in the same folder as the exe.
    pause
    exit /b 1
)

if not exist "%~dp0测试数据.json" (
    echo [ERROR] 测试数据.json not found.
    pause
    exit /b 1
)

echo [Step 1/2] Running decryption test...
echo.
echo Input data:
type "%~dp0测试数据.json"
echo.
echo --------------------------------------------------
echo Decrypted result:
echo.

type "%~dp0测试数据.json" | "%~dp0KettleSM4Decryptor.exe"

echo.
echo --------------------------------------------------
echo Result check:
echo.
echo  - If "name" shows Chinese text (e.g., "张三")
echo    - Tool is working normally.
echo.
echo  - If "name" still shows "encryv1_..."
echo    - Check .NET Framework or contact developer.
echo.
pause
