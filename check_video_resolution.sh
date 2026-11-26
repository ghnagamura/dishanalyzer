#!/bin/bash
# Script para verificar a resolução do vídeo de demonstração
# Uso: ./check_video_resolution.sh

VIDEO_FILE="demo_files/video.mp4"

if [ ! -f "$VIDEO_FILE" ]; then
    echo "❌ Vídeo não encontrado: $VIDEO_FILE"
    echo "Execute primeiro: dotnet run --project DemoGenerator"
    exit 1
fi

echo "📹 Verificando vídeo: $VIDEO_FILE"
echo ""

# Usar ffprobe para obter informações do vídeo
FFMPEG_DIR="$HOME/.local/share/DishAnalyzer/ffmpeg"
FFPROBE="$FFMPEG_DIR/ffprobe"

if [ ! -f "$FFPROBE" ]; then
    # Tentar caminho alternativo
    FFPROBE="ffprobe"
fi

# Obter resolução
RESOLUTION=$($FFPROBE -v error -select_streams v:0 -show_entries stream=width,height -of csv=s=x:p=0 "$VIDEO_FILE" 2>/dev/null)

if [ -z "$RESOLUTION" ]; then
    echo "❌ Não foi possível obter a resolução do vídeo"
    echo "Certifique-se que o ffprobe está instalado"
    exit 1
fi

WIDTH=$(echo $RESOLUTION | cut -d'x' -f1)
HEIGHT=$(echo $RESOLUTION | cut -d'x' -f2)

echo "✅ Resolução: ${WIDTH}x${HEIGHT}"
echo ""

# Verificar se é resolução adequada
if [ "$WIDTH" -lt 1024 ] || [ "$HEIGHT" -lt 1024 ]; then
    echo "⚠️  Resolução pode ser muito baixa para a API Edamam Vision"
    echo "   Recomendação: mínimo 1024x1024"
    echo ""
    echo "💡 Para regenerar com resolução maior:"
    echo "   1. Edite DemoGenerator/Program.cs"
    echo "   2. Altere 'scale=640:480' para 'scale=1024:1024'"
    echo "   3. Execute: dotnet run --project DemoGenerator"
else
    echo "✅ Resolução adequada para a API Edamam Vision"
fi

# Mostrar duração
DURATION=$($FFPROBE -v error -show_entries format=duration -of default=noprint_wrappers=1:nokey=1 "$VIDEO_FILE" 2>/dev/null)
echo ""
echo "⏱️  Duração: ${DURATION}s"

# Mostrar tamanho do arquivo
SIZE=$(du -h "$VIDEO_FILE" | cut -f1)
echo "💾 Tamanho: $SIZE"
