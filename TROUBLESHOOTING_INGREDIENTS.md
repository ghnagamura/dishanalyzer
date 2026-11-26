# 🔧 Troubleshooting: Ingredientes Não Detectados

## Problema
A API Edamam retornou o nome do prato, mas a lista de ingredientes está vazia.

## Causas Comuns

### 1. Resolução da Imagem Muito Baixa ⚠️
**Causa:** A API Vision precisa de imagens com resolução mínima de 1024x1024 para detectar ingredientes individuais.

**Sintoma:** Prato é identificado, mas ingredientes não.

**Solução:**
```bash
# Verificar resolução atual
chmod +x check_video_resolution.sh
./check_video_resolution.sh

# Se for menor que 1024x1024, regenere o vídeo:
# 1. Edite DemoGenerator/Program.cs
# 2. Altere a linha do ffmpeg para usar scale=1024:1024
# 3. Execute novamente:
dotnet run --project DemoGenerator
```

### 2. Imagem Gerada por IA 🎨
**Causa:** Imagens geradas por IA podem não ter detalhes realistas suficientes para a API detectar ingredientes.

**Sintoma:** Prato parece real, mas ingredientes não são detectados.

**Solução:** Use fotos reais de pratos:
- Tire uma foto do prato com seu celular
- Boa iluminação natural
- Ângulo superior (top-down)
- Resolução alta (mínimo 1024x1024)
- Salve como JPG ou PNG

### 3. API Vision em Modo Beta 🧪
**Causa:** A API Edamam Vision está em Beta e pode ter limitações de detecção.

**Sintoma:** Alguns pratos funcionam, outros não.

**Solução:**
- Teste com diferentes tipos de pratos
- Pratos mais simples (saladas, grelhados) tendem a funcionar melhor
- Pratos complexos (feijoada, moqueca) podem ter detecção limitada

### 4. Iluminação e Ângulo Inadequados 💡
**Causa:** Sombras, reflexos ou ângulos ruins dificultam a detecção.

**Solução:**
- Use iluminação natural ou luz branca
- Evite sombras no prato
- Ângulo superior (90°) funciona melhor
- Fundo neutro (mesa branca ou de madeira)

## Como Diagnosticar

### 1. Ver os Logs da API
Execute o app e procure nos logs:
```
Edamam API response received - Length: XXX chars
Parsed result - Dish: [nome], Ingredients: 0, Weight: XXXg, Calories: XXX
⚠️  No ingredients detected by Edamam API
```

### 2. Ver a Resposta Bruta da API
Em modo Debug, o log mostra a resposta completa:
```bash
# Execute com logging detalhado
dotnet run --project DishAnalyzer --environment Development
```

Procure por:
```
Full API response: {...}
```

### 3. Testar Direto com curl
```bash
# Extrair um frame do vídeo
ffmpeg -i demo_files/video.mp4 -ss 00:00:01 -vframes 1 test_frame.jpg

# Testar direto na API
curl -X POST "https://api.edamam.com/api/vision/v1/nutrients?app_id=SEU_ID&app_key=SEU_KEY&beta=true" \
  -H "Content-Type: image/jpeg" \
  --data-binary "@test_frame.jpg"
```

## Soluções Práticas

### Opção 1: Melhorar a Imagem
```bash
# 1. Use uma foto real de alta qualidade
# 2. Salve em demo_images/prato1.png (1024x1024 ou maior)
# 3. Regenere o vídeo:
dotnet run --project DemoGenerator

# 4. Teste novamente no app
```

### Opção 2: Testar com Imagens de Exemplo
Baixe imagens de pratos reais de sites como:
- Unsplash (https://unsplash.com/s/photos/food)
- Pexels (https://www.pexels.com/search/food/)
- Seu próprio repositório de fotos

### Opção 3: Verificar se a API Funciona
```bash
# Teste com uma imagem de exemplo da própria Edamam
# (se disponível na documentação)
```

## Exemplos de Imagens que Funcionam Bem

✅ **Boas:**
- Salada Caesar com ingredientes visíveis
- Prato de grelhados com arroz e legumes
- Pizza com toppings visíveis
- Sushi bem iluminado

❌ **Difíceis:**
- Pratos muito escuros ou com sombras
- Imagens com resolução < 800x800
- Fotos tiradas de ângulo lateral
- Pratos muito complexos (muitos ingredientes sobrepostos)

## Próximos Passos

1. **Verifique a resolução:** `./check_video_resolution.sh`
2. **Use imagem real:** Substitua `demo_images/prato1.png` por uma foto real
3. **Regenere o vídeo:** `dotnet run --project DemoGenerator`
4. **Teste novamente:** Faça upload no app
5. **Verifique os logs:** Procure por mensagens de debug

## Ainda com Problemas?

Se nada funcionar, me envie:
1. Resolução do vídeo (saída do `check_video_resolution.sh`)
2. Logs completos do app (incluindo "Full API response")
3. Descrição do prato na imagem
4. Resultado do teste com curl (se possível)

Com essas informações posso ajudar a identificar o problema exato!
