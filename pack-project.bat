@echo off
REM Script para gerar arquivo compactado do projeto Dish Analyzer
REM Execute: pack-project.bat

echo.
echo  ============================================
echo   Dish Analyzer - Gerando arquivo compactado
echo  ============================================
echo.

set PROJECT_NAME=DishAnalyzer
set TIMESTAMP=%DATE:~-4%%DATE:~3,2%%DATE:~0,2%_%TIME:~0,2%%TIME:~3,2%%TIME:~6,2%
set TIMESTAMP=%TIMESTAMP: =0%
set OUTPUT_FILE=%PROJECT_NAME%-%TIMESTAMP%.zip

echo Empacotando projeto...
echo.

REM Criar pasta temporaria
set TEMP_DIR=%TEMP%\%PROJECT_NAME%-pack-%TIMESTAMP%
if exist "%TEMP_DIR%" rmdir /s /q "%TEMP_DIR%"
mkdir "%TEMP_DIR%"

REM Copiar arquivos principais
copy DishAnalyzer.sln "%TEMP_DIR%\" >nul
copy README.md "%TEMP_DIR%\" >nul

REM Copiar pasta DishAnalyzer (excluindo bin/obj)
xcopy DishAnalyzer "%TEMP_DIR%\DishAnalyzer\" /s /e /i /q /exclude:excludes.txt >nul 2>&1
if errorlevel 1 (
    xcopy DishAnalyzer "%TEMP_DIR%\DishAnalyzer\" /s /e /i /q >nul
)

REM Copiar pasta Tests (excluindo bin/obj)
xcopy DishAnalyzer.Tests "%TEMP_DIR%\DishAnalyzer.Tests\" /s /e /i /q >nul

REM Remover pastas bin e obj
for /d /r "%TEMP_DIR%" %%d in (bin obj) do (
    if exist "%%d" rmdir /s /q "%%d"
)

REM Remover arquivo zip existente
if exist "%OUTPUT_FILE%" del "%OUTPUT_FILE%"

REM Criar arquivo ZIP usando PowerShell
powershell -Command "Compress-Archive -Path '%TEMP_DIR%\*' -DestinationPath '%OUTPUT_FILE%' -CompressionLevel Optimal -Force"

REM Limpar pasta temporaria
rmdir /s /q "%TEMP_DIR%"

echo.
echo  ============================================
echo   Arquivo criado com sucesso!
echo  ============================================
echo.
echo   Arquivo: %OUTPUT_FILE%
echo.
echo   Para extrair, use:
echo   Expand-Archive -Path '%OUTPUT_FILE%' -DestinationPath '.\%PROJECT_NAME%'
echo.
pause
