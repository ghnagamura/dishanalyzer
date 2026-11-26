# Script para gerar arquivo compactado do projeto Dish Analyzer
# Execute: powershell -ExecutionPolicy Bypass -File .\pack-project.ps1

$projectName = "DishAnalyzer"
$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$outputFile = "$projectName-$timestamp.zip"

Write-Host "🍽️ Empacotando projeto $projectName..." -ForegroundColor Cyan
Write-Host ""

# Arquivos e pastas do projeto
$itemsToInclude = @(
    "DishAnalyzer.sln",
    "README.md",
    "DishAnalyzer",
    "DishAnalyzer.Tests"
)

# Criar arquivo temporário com lista de arquivos
$tempDir = Join-Path $env:TEMP "$projectName-pack-$timestamp"
New-Item -ItemType Directory -Path $tempDir -Force | Out-Null

# Copiar estrutura
foreach ($item in $itemsToInclude) {
    $sourcePath = Join-Path $PSScriptRoot $item
    $destPath = Join-Path $tempDir $item
    
    if (Test-Path $sourcePath) {
        if ((Get-Item $sourcePath).PSIsContainer) {
            # É uma pasta - copiar recursivamente excluindo bin/obj
            Copy-Item -Path $sourcePath -Destination $destPath -Recurse -Force
            # Remover pastas bin e obj
            Get-ChildItem -Path $destPath -Directory -Recurse -Include "bin", "obj" | Remove-Item -Recurse -Force
        } else {
            # É um arquivo
            $destDir = Split-Path $destPath -Parent
            if (-not (Test-Path $destDir)) {
                New-Item -ItemType Directory -Path $destDir -Force | Out-Null
            }
            Copy-Item -Path $sourcePath -Destination $destPath -Force
        }
    }
}

# Criar arquivo ZIP
$outputPath = Join-Path $PSScriptRoot $outputFile

if (Test-Path $outputPath) {
    Remove-Item $outputPath -Force
}

Compress-Archive -Path "$tempDir\*" -DestinationPath $outputPath -CompressionLevel Optimal

# Limpar temp
Remove-Item -Path $tempDir -Recurse -Force

# Resultado
$fileSize = (Get-Item $outputPath).Length / 1KB
Write-Host "✅ Arquivo criado com sucesso!" -ForegroundColor Green
Write-Host ""
Write-Host "📦 Arquivo: $outputFile" -ForegroundColor Yellow
Write-Host "📏 Tamanho: $([math]::Round($fileSize, 2)) KB" -ForegroundColor Yellow
Write-Host ""
Write-Host "Para extrair:" -ForegroundColor Cyan
Write-Host "  Expand-Archive -Path '$outputFile' -DestinationPath '.\$projectName'" -ForegroundColor White
