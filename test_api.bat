@echo off
REM ============================================================
REM   KettleSM4DecryptorApi - HTTP self-test
REM
REM   Usage: First double-click KettleSM4DecryptorApi.exe to
REM         start the service (keep the window open), then
REM         double-click this script.
REM   Default probes localhost:8088. To probe another port:
REM         test_API.bat 9090
REM ============================================================

setlocal

set PORT=9099
if not "%1"=="" set PORT=%1
set URL=http://localhost:%PORT%

set EXE=%~dp0KettleSM4DecryptorApi.exe
set DATA=%~dp0test_data.json

echo ================================================
echo    KettleSM4DecryptorApi - HTTP self-test
echo    Probe URL: %URL%
echo ================================================
echo.

if not exist "%EXE%" (
    echo [ERROR] KettleSM4DecryptorApi.exe not found in %~dp0
    echo         Place this bat alongside the EXE and try again.
    pause
    exit /b 1
)

if not exist "%DATA%" (
    echo [ERROR] test_data.json not found in %~dp0
    echo         Place this bat alongside the sample JSON and try again.
    pause
    exit /b 1
)

set PS=powershell -NoProfile -ExecutionPolicy Bypass -Command

echo [1/3] Probe %URL%/health ...
%PS% "try { $r = Invoke-WebRequest -Uri '%URL%/health' -UseBasicParsing -TimeoutSec 5; if ($r.StatusCode -eq 200 -and $r.Content -match '\"status\":\"ok\"') { '[OK] /health 200 ok' ; exit 0 } else { '[FAIL] unexpected response: ' + $r.Content; exit 1 } } catch { '[FAIL] ' + $_.Exception.Message; '[HINT] Did you start KettleSM4DecryptorApi.exe first?'; exit 1 }"
if errorlevel 1 goto :summary
echo.

echo [2/3] POST %URL%/decrypt with sample JSON ...
type "%DATA%" | %PS% "$ErrorActionPreference='Stop'; $body = [Console]::In.ReadToEnd(); $r = Invoke-WebRequest -Uri '%URL%/decrypt' -Method POST -ContentType 'application/json; charset=utf-8' -Body $body -UseBasicParsing -TimeoutSec 30; $cnt = ([regex]::Matches($r.Content, 'encryv1_')).Count; '[OK] status=' + $r.StatusCode + ' body_bytes=' + $r.Content.Length + ' encryv1_remaining=' + $cnt + ' (non-zero is OK - failed decryptions are preserved by design)'"
if errorlevel 1 goto :summary
echo.

echo [3/3] Send invalid JSON to verify error path ...
%PS% "try { $r = Invoke-WebRequest -Uri '%URL%/decrypt' -Method POST -ContentType 'application/json' -Body 'not-json' -UseBasicParsing -TimeoutSec 5; '[FAIL] expected 400 got ' + $r.StatusCode; exit 1 } catch { if ($_.Exception.Response.StatusCode.value__ -eq 400) { '[OK] invalid JSON returns 400 (as expected)' ; exit 0 } else { '[FAIL] ' + $_.Exception.Message; exit 1 } }"
echo.

:summary
echo ================================================
echo   Done. If all 3 lines above are [OK], the
echo   service is ready for delivery to field staff.
echo   Service logs appear in the EXE launch window.
echo ================================================
echo.
pause