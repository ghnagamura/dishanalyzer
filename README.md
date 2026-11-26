# 🍽️ Dish Analyzer

Aplicação ASP.NET para análise nutricional de pratos a partir de vídeos de transações de restaurante.

## Visão Geral

O Dish Analyzer é uma aplicação web local que:

1. Recebe um **vídeo MP4** contendo imagens de pratos montados por clientes
2. Recebe um **arquivo Excel** da Softcom com os registros de transação (número do cartão de comanda + horário)
3. Extrai frames do vídeo nos horários das transações
4. Envia cada frame para a **Edamam Vision API** para análise nutricional
5. Gera um **relatório HTML** com ingredientes e pesos por prato
6. Permite **exportar para Excel** com dados consolidados

## Arquitetura

```
┌─────────────┐     ┌──────────────┐     ┌──────────────┐     ┌─────────────┐     ┌──────────────┐
│  Upload     │────▶│  Extrair     │────▶│  Salvar      │────▶│  Edamam     │────▶│  Relatório   │
│  MP4+Excel  │     │  Frames      │     │  Localmente  │     │  Vision API │     │  HTML + Excel│
└─────────────┘     └──────────────┘     └──────────────┘     └─────────────┘     └──────────────┘
```

### Estrutura do Projeto

```
DishAnalyzer/
├── DishAnalyzer.csproj          # Projeto principal (ASP.NET Razor Pages)
├── Program.cs                   # Configuração e DI
├── appsettings.json             # Configurações (API keys, storage)
│
├── Models/
│   ├── TransactionRecord.cs     # Cartão + Timestamp (do Excel Softcom)
│   ├── FrameAnalysis.cs         # Frame extraída + resultado da análise
│   ├── DishAnalysisResult.cs    # Resultado da API Edamam por dish
│   ├── IngredientInfo.cs        # Ingrediente + peso + nutrientes
│   └── AnalysisSession.cs       # Sessão completa de análise
│
├── Services/
│   ├── ExcelParsingService.cs   # Leitura do Excel da Softcom
│   ├── VideoProcessingService.cs# Extração de frames (Xabe.FFmpeg)
│   ├── EdamamVisionService.cs   # Chamada à API Edamam Vision
│   └── ReportGenerationService.cs # Geração de relatórios HTML/Excel
│
├── Pages/
│   ├── Index.cshtml             # Upload de arquivos
│   ├── Report.cshtml            # Visualização do relatório
│   └── Shared/_Layout.cshtml    # Layout base (Bootstrap 5)
│
└── wwwroot/
    └── css/site.css             # Estilos customizados

DishAnalyzer.Tests/
├── DishAnalyzer.Tests.csproj    # Projeto de testes (xUnit)
├── Services/
│   ├── ExcelParsingServiceTests.cs
│   ├── EdamamVisionServiceTests.cs
│   └── ReportGenerationServiceTests.cs
└── Models/
    └── ModelTests.cs
```

## Tecnologias

| Componente | Tecnologia | Função |
|-----------|-----------|--------|
| Framework | ASP.NET 8.0 (Razor Pages) | Web UI |
| CSS | Bootstrap 5.3 | Estilização responsiva |
| Vídeo | Xabe.FFmpeg | Extração de frames do MP4 |
| Excel Input | ExcelDataReader | Leitura do arquivo da Softcom |
| Excel Output | ClosedXML | Geração do relatório Excel |
| API | Edamam Vision API v1 (Beta) | Análise nutricional por imagem |
| Testes | xUnit + Moq + FluentAssertions | Testes de unidade |

## Configuração

### 1. API Edamam

Edite o `appsettings.json` com suas credenciais:

```json
{
  "Edamam": {
    "AppId": "SEU_APP_ID",
    "AppKey": "SEU_APP_KEY"
  }
}
```

> Obtenha suas credenciais no [Edamam Developer Dashboard](https://developer.edamam.com/)

### 2. Arquivo Excel da Softcom

O arquivo Excel deve conter pelo menos duas colunas:
- **Número do Cartão/Comanda** (identificador da transação)
- **Horário** (formato HH:MM:SS)

O sistema tenta identificar as colunas pelos cabeçalhos. Nomes aceitos:
- Cartão: "cartão", "cartao", "comanda", "card", "número", "numero", "nro"
- Horário: "horário", "horario", "hora", "time", "transação", "transacao"

Se não encontrar pelos nomes, assume: primeira coluna = cartão, segunda = horário.

## Como Executar

```bash
# Restaurar pacotes
dotnet restore

# Executar a aplicação
dotnet run --project DishAnalyzer

# Executar testes
dotnet test
```

A aplicação estará disponível em `https://localhost:5001` (ou porta configurada).

## Fluxo de Uso

1. Acesse a página inicial
2. Faça upload do vídeo MP4
3. Faça upload do arquivo Excel da Softcom
4. O sistema processa automaticamente:
   - Lê as transações do Excel
   - Extrai frames nos timestamps indicados
   - Analisa cada frame na API Edamam
5. Visualize o relatório com:
   - Resumo geral (total de pratos, peso, calorias)
   - Ingredientes consolidados de todos os pratos
   - Detalhamento por prato (comanda + ingredientes + pesos)
6. Exporte para Excel se necessário

## Relatório Excel

O arquivo Excel gerado contém 3 abas:

| Aba | Conteúdo |
|-----|----------|
| **Resumo** | Dados da sessão, totais e ingredientes consolidados |
| **Detalhamento por Prato** | Cada ingrediente por comanda com pesos e medidas |
| **Transações Softcom** | Lista das transações com status da análise |

## API Edamam Vision

Endpoint utilizado: `POST /api/vision/v1/nutrients`

- **Input:** Imagem (JPEG) de um prato
- **Output:** Ingredientes detectados, pesos estimados, calorias, labels de dieta/saúde
- **Documentação:** https://api.edamam.com/doc/open-api/food-db-v2.yaml

## Testes

O projeto inclui testes de unidade cobrindo:

- **ExcelParsingService:** Parsing de diferentes formatos de Excel
- **EdamamVisionService:** Parsing de respostas da API, tratamento de erros
- **ReportGenerationService:** Geração de HTML e Excel, cálculos de agregação
- **Models:** Validação de modelos e valores padrão

```bash
# Executar todos os testes
dotnet test

# Com cobertura de código
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=cobertura
```

## Limitações Conhecidas

- A API Edamam Vision está em **Beta** — pode ter limitações de taxa
- Estimativas de peso são **aproximadas** pela API
- O FFmpeg é baixado automaticamente na primeira execução (requer internet)
- Arquivos temporários não são limpos automaticamente

## Requisitos

- .NET 8.0 SDK
- Conexão com internet (para API Edamam e download do FFmpeg na 1ª execução)
- Navegador moderno
