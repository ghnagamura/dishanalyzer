#!/usr/bin/env pwsh
# Script para baixar as imagens de demonstração dos pratos

$imagesDir = Join-Path $PSScriptRoot "demo_images"
New-Item -ItemType Directory -Force -Path $imagesDir | Out-Null

Write-Host "📥 Baixando imagens de demonstração..." -ForegroundColor Cyan

# URLs das imagens geradas
$images = @(
    @{
        Url = "https://image.qwenlm.ai/generated-images/9b6227e4-2877-4ddd-a2b3-c58f86a4cad7/_result.png"
        Name = "prato1.png"
        Desc = "Feijoada"
    },
    @{
        Url = "https://image.qwenlm.ai/generated-images/1db80825-9402-4490-9d25-61a3d7fba1b2/_result.png"
        Name = "prato2.png"
        Desc = "Frango Grelhado"
    },
    @{
        Url = "https://image.qwenlm.ai/generated-images/9625d94e-2cab-4d8f-980e-14492ae96745/_result.png"
        Name = "prato3.png"
        Desc = "Salada Caesar"
    }
)

foreach ($img in $images) {
    $outputPath = Join-Path $imagesDir $img.Name
    Write-Host "  Baixando $($img.Desc)..." -ForegroundColor Yellow
    
    try {
        Invoke-WebRequest -Uri $img.Url -OutFile $outputPath -UseBasicParsing
        Write-Host "  ✅ $($img.Name) baixado com sucesso" -ForegroundColor Green
    }
    catch {
        Write-Host "  ❌ Erro ao baixar $($img.Name): $_" -ForegroundColor Red
    }
}

Write-Host "`n✅ Download concluído!" -ForegroundColor Green
Write-Host "Agora execute: dotnet run --project DemoGenerator" -ForegroundColor Cyan
