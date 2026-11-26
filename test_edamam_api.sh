#!/bin/bash
# Script para testar a API Edamam Vision
# Uso: ./test_edamam_api.sh

# Verificar se o arquivo de imagem existe
IMAGE_FILE="demo_images/prato1.png"

if [ ! -f "$IMAGE_FILE" ]; then
    echo "❌ Imagem não encontrada: $IMAGE_FILE"
    echo "Execute primeiro: dotnet run --project DemoGenerator"
    exit 1
fi

# Ler credenciais dos User Secrets
SECRETS_FILE="$HOME/.microsoft/usersecrets/DishAnalyzer-2024-Secrets/secrets.json"

if [ ! -f "$SECRETS_FILE" ]; then
    echo "❌ Arquivo de secrets não encontrado: $SECRETS_FILE"
    echo "Execute: dotnet user-secrets init"
    echo "         dotnet user-secrets set \"Edamam:AppId\" \"SEU_APP_ID\""
    echo "         dotnet user-secrets set \"Edamam:AppKey\" \"SEU_APP_KEY\""
    exit 1
fi

# Extrair credenciais do JSON (usando grep/sed simples)
APP_ID=$(grep -o '"Edamam:AppId"[[:space:]]*:[[:space:]]*"[^"]*"' "$SECRETS_FILE" | cut -d'"' -f4)
APP_KEY=$(grep -o '"Edamam:AppKey"[[:space:]]*:[[:space:]]*"[^"]*"' "$SECRETS_FILE" | cut -d'"' -f4)

if [ -z "$APP_ID" ] || [ -z "$APP_KEY" ] || [ "$APP_ID" = "YOUR_APP_ID" ]; then
    echo "❌ Credenciais não configuradas ou são placeholders"
    echo "Execute: dotnet user-secrets set \"Edamam:AppId\" \"SEU_APP_ID\""
    echo "         dotnet user-secrets set \"Edamam:AppKey\" \"SEU_APP_KEY\""
    exit 1
fi

echo "🔍 Testando API Edamam Vision..."
echo "   AppId: ${APP_ID:0:4}..."
echo "   Imagem: $IMAGE_FILE"
echo ""

# Fazer a requisição
RESPONSE=$(curl -s -w "\n%{http_code}" -X POST \
    "https://api.edamam.com/api/vision/v1/nutrients?app_id=${APP_ID}&app_key=${APP_KEY}&beta=true" \
    -H "Content-Type: image/jpeg" \
    --data-binary "@${IMAGE_FILE}")

# Separar body e status code
HTTP_CODE=$(echo "$RESPONSE" | tail -n1)
BODY=$(echo "$RESPONSE" | sed '$d')

echo "📡 Status HTTP: $HTTP_CODE"
echo ""

if [ "$HTTP_CODE" = "200" ]; then
    echo "✅ API funcionando corretamente!"
    echo ""
    echo "📊 Resposta (primeiros 500 caracteres):"
    echo "$BODY" | head -c 500
    echo ""
elif [ "$HTTP_CODE" = "401" ]; then
    echo "❌ Credenciais inválidas (401 Unauthorized)"
    echo "   Verifique seu App ID e App Key no dashboard da Edamam"
    echo "   https://developer.edamam.com/"
elif [ "$HTTP_CODE" = "403" ]; then
    echo "❌ Acesso negado (403 Forbidden)"
    echo "   Sua conta pode não ter acesso à Vision API (Beta)"
    echo "   Verifique: https://developer.edamam.com/"
else
    echo "❌ Erro inesperado"
    echo "   Resposta:"
    echo "$BODY" | head -c 500
    echo ""
fi
