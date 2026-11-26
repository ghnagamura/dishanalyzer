# 🎬 Arquivos de Demonstração - Dish Analyzer

Este diretório contém um gerador automático de arquivos de demonstração para testar o Dish Analyzer.

## 📋 O que será gerado

1. **Arquivo Excel** (`transacoes_softcom.xlsx`) - Simula o export da Softcom com:
   - Cartão 0042 - 00:00:05 (Feijoada)
   - Cartão 0043 - 00:00:15 (Frango Grelhado)
   - Cartão 0044 - 00:00:25 (Salada Caesar)

2. **Vídeo MP4** (`video_restaurante.mp4`) - Vídeo de 30 segundos mostrando:
   - 0-10s: Feijoada brasileira
   - 10-20s: Frango grelhado com vegetais
   - 20-30s: Salada Caesar

## 🚀 Como usar

### Opção 1: Usar as imagens geradas por IA (recomendado)

1. **Baixar as imagens:**
   ```bash
   # No PowerShell (Windows)
   .\download_demo_images.ps1
   
   # No Linux/Mac
   chmod +x download_demo_images.sh
   ./download_demo_images.sh
   ```

2. **Gerar os arquivos de demonstração:**
   ```bash
   dotnet run --project DemoGenerator
   ```

3. **Os arquivos serão criados em:**
   ```
   demo_files/
   ├── transacoes_softcom.xlsx
   └── video_restaurante.mp4
   ```

### Opção 2: Usar suas próprias imagens

Se você preferir usar fotos reais de pratos:

1. **Coloque 3 imagens no diretório `demo_images/`:**
   ```
   demo_images/
   ├── prato1.png  (aparece em 00:00:05)
   ├── prato2.png  (aparece em 00:00:15)
   └── prato3.png  (aparece em 00:00:25)
   ```

2. **Gere os arquivos:**
   ```bash
   dotnet run --project DemoGenerator
   ```

## 🧪 Testando o Dish Analyzer

Após gerar os arquivos:

1. **Inicie o Dish Analyzer:**
   ```bash
   dotnet run --project DishAnalyzer
   ```

2. **Acesse:** https://localhost:5001

3. **Faça upload:**
   - Vídeo: `demo_files/video_restaurante.mp4`
   - Excel: `demo_files/transacoes_softcom.xlsx`

4. **Aguarde a análise** - O sistema irá:
   - Extrair 3 frames nos timestamps especificados
   - Enviar cada frame para a API Edamam
   - Gerar relatório com ingredientes e pesos

## 📊 Resultado Esperado

O relatório mostrará:

### Prato 1 (Cartão 0042) - Feijoada
- Arroz branco (~200g)
- Feijão preto (~250g)
- Carne de porco (~150g)
- Couve (~30g)
- Laranja (~100g)

### Prato 2 (Cartão 0043) - Frango Grelhado
- Peito de frango (~180g)
- Batata assada (~150g)
- Cenoura (~80g)
- Brócolis (~100g)

### Prato 3 (Cartão 0044) - Salada Caesar
- Alface romana (~150g)
- Frango grelhado (~120g)
- Queijo parmesão (~30g)
- Croutons (~40g)
- Molho Caesar (~50g)

## ⚙️ Requisitos

- .NET 10.0 SDK
- Conexão com internet (para baixar FFmpeg na primeira execução)
- ~100MB de espaço em disco para FFmpeg

## 🐛 Solução de Problemas

### FFmpeg não baixa
```bash
# Baixe manualmente de: https://ffmpeg.org/download.html
# Extraia em: %TEMP%/DishAnalyzer/ffmpeg/ (Windows)
# Ou: /tmp/DishAnalyzer/ffmpeg/ (Linux/Mac)
```

### Erro ao gerar vídeo
```bash
# Verifique se as imagens existem:
ls demo_images/

# Devem aparecer: prato1.png, prato2.png, prato3.png
```

### Vídeo muito grande
- O gerador cria um vídeo de 30 segundos
- Tamanho típico: ~5-10 MB
- Se precisar menor, edite `Program.cs` e reduza a duração

## 📝 Personalizando

Para criar seus próprios dados de demonstração:

1. **Edite `DemoGenerator/Program.cs`**
2. **Altere os timestamps e números de cartão:**
   ```csharp
   var transactions = new[]
   {
       new { Cartao = "0100", Horario = TimeSpan.FromSeconds(3) },
       new { Cartao = "0101", Horario = TimeSpan.FromSeconds(8) },
       // ...
   };
   ```

3. **Regenere os arquivos:**
   ```bash
   dotnet run --project DemoGenerator
   ```

## 🎯 Próximos Passos

Após testar com os arquivos de demonstração:

1. Configure suas credenciais Edamam em `appsettings.json`
2. Teste com vídeos reais do seu restaurante
3. Ajuste os timestamps conforme necessário
4. Exporte relatórios para Excel e analise os dados

---

**Dica:** As imagens geradas por IA são apenas para demonstração. Para resultados mais precisos, use fotos reais dos pratos do seu restaurante.
