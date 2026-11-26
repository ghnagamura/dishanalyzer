#!/bin/bash
# Script para baixar as imagens de demonstração dos pratos

IMAGES_DIR="./demo_images"
mkdir -p "$IMAGES_DIR"

echo "📥 Baixando imagens de demonstração..."

# URLs das imagens geradas
declare -A IMAGES=(
    ["prato1.png"]="https://image.qwenlm.ai/generated-images/9b6227e4-2877-4ddd-a2b3-c58f86a4cad7/_result.png"
    ["prato2.png"]="https://image.qwenlm.ai/generated-images/1db80825-9402-4490-9d25-61a3d7fba1b2/_result.png"
    ["prato3.png"]="https://image.qwenlm.ai/generated-images/9625d94e-2cab-4d8f-980e-14492ae96745/_result.png"
)

declare -A DESCS=(
    ["prato1.png"]="Feijoada"
    ["prato2.png"]="Frango Grelhado"
    ["prato3.png"]="Salada Caesar"
)

for name in "${!IMAGES[@]}"; do
    url="${IMAGES[$name]}"
    desc="${DESCS[$name]}"
    output="$IMAGES_DIR/$name"
    
    echo "  Baixando $desc..."
    
    if curl -L -s -o "$output" "$url"; then
        echo "  ✅ $name baixado com sucesso"
    else
        echo "  ❌ Erro ao baixar $name"
    fi
done

echo ""
echo "✅ Download concluído!"
echo "Agora execute: dotnet run --project DemoGenerator"
