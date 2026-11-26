# 🧪 EdamamTest - Teste Direto da API

Programa simples para testar o upload de imagem e envio direto para a API Edamam Vision.

## 🚀 Como Usar

### 1. Testar com uma imagem:

```bash
dotnet run --project EdamamTest -- <caminho-da-imagem>
```

### Exemplos:

```bash
# Com imagem de demonstração
dotnet run --project EdamamTest -- demo_images/prato1.png

# Com qualquer outra imagem
dotnet run --project EdamamTest -- minha-foto.jpg

# Com caminho absoluto
dotnet run --project EdamamTest -- /home/user/Downloads/prato.png
```

## 📊 O que o programa faz:

1. ✅ Lê as credenciais dos User Secrets
2. ✅ Carrega a imagem especificada
3. ✅ Envia para a API Edamam Vision
4. ✅ Mostra a resposta JSON completa
5. ✅ Faz parsing e mostra resumo formatado:
   - Nome do prato detectado
   - Peso total
   - Calorias
   - Lista de ingredientes com pesos
   - Diet labels
   - Health labels

## 📋 Saída de Exemplo:

```
📷 Imagem: demo_images/prato1.png
🔑 AppId: abcd1234...

💾 Tamanho: 245,678 bytes

🚀 Enviando para Edamam Vision API...

⏱️  Tempo: 2345ms
📡 Status: 200 OK

📋 Resposta JSON completa:
────────────────────────────────────────────────────────────────────────────────
{
  "combined": {
    "recipe": {
      "label": "Feijoada",
      "totalWeight": 450.5,
      "calories": 680,
      "ingredients": [
        {
          "food": "Black beans",
          "weight": 200.0,
          "quantity": 1.0,
          "measure": "cup"
        },
        ...
      ]
    }
  }
}
────────────────────────────────────────────────────────────────────────────────

📊 Resumo:
────────────────────────────────────────────────────────────────────────────────
🍽️  Prato: Feijoada
⚖️  Peso total: 450.5g
🔥 Calorias: 680 kcal

🥘 Ingredientes (5):
   • Black beans
     Peso: 200.0g | Qtd: 1.00 cup
   • White rice
     Peso: 150.0g | Qtd: 1.00 cup
   ...

🏷️  Diet Labels:
   • HIGH_PROTEIN
   • HIGH_FIBER

💚 Health Labels:
   • GLUTEN_FREE
────────────────────────────────────────────────────────────────────────────────
```

## 🔍 Diagnóstico

### Se retornar erro 401:
- Credenciais inválidas
- Verifique com `dotnet user-secrets list`

### Se retornar erro 403:
- Conta sem acesso à Vision API (Beta)
- Verifique no dashboard da Edamam

### Se retornar 200 mas sem ingredientes:
- Imagem com resolução muito baixa (mínimo 1024x1024)
- Imagem gerada por IA (use fotos reais)
- Prato não reconhecido pelo modelo

### Se retornar 200 com ingredientes:
- ✅ API funcionando corretamente!
- O problema está no DishAnalyzer (extração de frames)

## 💡 Dicas

- Use imagens de **mínimo 1024x1024** pixels
- Prefira **fotos reais** em vez de imagens geradas por IA
- Boa **iluminação** e ângulo **superior** (top-down)
- Formatos suportados: JPG, PNG

## 🐛 Troubleshooting

Se o programa não encontrar as credenciais:

```bash
cd EdamamTest
dotnet user-secrets init
dotnet user-secrets set "Edamam:AppId" "SEU_APP_ID"
dotnet user-secrets set "Edamam:AppKey" "SEU_APP_KEY"
```

## 📝 Nota

Este programa usa o mesmo `UserSecretsId` do DishAnalyzer, então as credenciais são compartilhadas.
