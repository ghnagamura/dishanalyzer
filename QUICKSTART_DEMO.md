# 🚀 Guia Rápido de Demonstração

## Passo a Passo

### 1. Baixar as imagens dos pratos

**Windows (PowerShell):**
```powershell
.\download_demo_images.ps1
```

**Linux/Mac:**
```bash
chmod +x download_demo_images.sh
./download_demo_images.sh
```

**Manual (qualquer sistema):**
Baixe estas 3 imagens e salve na pasta `demo_images/`:
- https://image.qwenlm.ai/generated-images/9b6227e4-2877-4ddd-a2b3-c58f86a4cad7/_result.png → `prato1.png`
- https://image.qwenlm.ai/generated-images/1db80825-9402-4490-9d25-61a3d7fba1b2/_result.png → `prato2.png`
- https://image.qwenlm.ai/generated-images/9625d94e-2cab-4d8f-980e-14492ae96745/_result.png → `prato3.png`

### 2. Gerar arquivos de demonstração

```bash
dotnet run --project DemoGenerator
```

Isso criará:
- `demo_files/transacoes_softcom.xlsx` - Arquivo Excel com 3 transações
- `demo_files/video_restaurante.mp4` - Vídeo de 30 segundos com os 3 pratos

### 3. Testar o Dish Analyzer

```bash
# Iniciar o aplicativo
dotnet run --project DishAnalyzer

# Acessar no navegador
# https://localhost:5001
```

Faça upload dos arquivos gerados:
- **Vídeo:** `demo_files/video_restaurante.mp4`
- **Excel:** `demo_files/transacoes_softcom.xlsx`

## 📊 Dados de Demonstração

| Cartão | Timestamp | Prato |
|--------|-----------|-------|
| 0042 | 00:00:05 | Feijoada |
| 0043 | 00:00:15 | Frango Grelhado |
| 0044 | 00:00:25 | Salada Caesar |

## ⚠️ Importante

- Configure suas credenciais Edamam em `DishAnalyzer/appsettings.json` antes de testar
- A primeira execução baixa o FFmpeg (~100MB)
- As imagens geradas por IA são para demonstração; use fotos reais para resultados precisos
