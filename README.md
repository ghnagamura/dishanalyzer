Projeto criado para o Hackathon FMU
Infelizmente, o projeto não pôde ser concluído a tempo e tive que utilizar pesadamente a IA para terminar.
Mesmo assim, estou postando porque o resultado final ficou satisfatório.


## Observações e limitações

O funcionamento do app depende de uma API paga. Para fins de teste, é possível fazer o sign-up com trial de 30 dias. O plano para um uso comercial (mais ou menos 600 clientes por dia), sairia por volta de 9 dólares por dia + 69 dólares por mês pela assinatura. 

A alternativa para não pagar tão caro é rodar o próprio modelo. Eu consegui criar um, mas não tive tempo de treinar, ele mal reconhece uma porção de arroz com feijão.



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

## 🔒 Segurança

O projeto implementa as seguintes medidas de segurança:

### Proteção contra XSS (Cross-Site Scripting)
- Todos os dados inseridos no relatório HTML são codificados com `WebUtility.HtmlEncode()`
- Inclui dados vindos da API Edamam, nomes de arquivo e números de comanda

### Proteção contra Path Traversal
- Nomes de arquivo são sanitizados com `Path.GetFileName()` e remoção de caracteres inválidos
- Verificação adicional com `Path.GetFullPath()` para garantir que arquivos ficam dentro do diretório de trabalho

### Validação de Conteúdo (Magic Numbers)
- Upload de vídeo: verifica bytes `ftyp` no offset 4 (formato MP4 real)
- Upload de Excel: verifica bytes `PK\x03\x04` (XLSX/ZIP) ou `D0CF11E0` (XLS/OLE2)
- Impede upload de arquivos maliciosos com extensão renomeada

### Proteção contra CSV/Formula Injection no Excel
- Valores que começam com `=`, `+`, `-`, `@`, tab ou CR são prefixados com `'`
- Previne execução de fórmulas maliciosas ao abrir o arquivo no Excel

### Gestão de Credenciais
- Chaves da API são configuradas via `appsettings.json` (não commitar com valores reais)
- Use User Secrets ou variáveis de ambiente em produção
- Respostas de erro da API são truncadas nos logs (máx. 500 caracteres)
- Mensagens de erro não expõem conteúdo bruto da API ao usuário

### Sessão Server-Side
- Dados da sessão são armazenados em `IMemoryCache` (servidor) em vez de cookies (cliente)
- Expiração automática após 30 minutos
- Previne exposição de dados sensíveis no navegador

### Rate Limiting para API
- Mínimo de 500ms entre chamadas à API Edamam (máx. 2 req/s)
- Previne abuso e exceder limites da API

### Limpeza Automática de Temporários
- Arquivos temporários com mais de 1 hora são removidos automaticamente
- Limpeza a cada 30 minutos em background
- Previne esgotamento de disco

### Timeout de Requisições
- HttpClient configurado com timeout de 60 segundos
- Previne requisições penduradas indefinidamente

### Limites de Upload
- Vídeo: máximo 500 MB
- Excel: máximo 10 MB
- Configurável via `appsettings.json`

## Limitações Conhecidas

- A API Edamam Vision está em **Beta** — pode ter limitações de taxa
- Estimativas de peso são **aproximadas** pela API
- O FFmpeg é baixado automaticamente na primeira execução (requer internet)

## 🎬 Demonstração Rápida

Quer testar o Dish Analyzer rapidamente? Use os arquivos de demonstração:

```bash
# 1. Baixar imagens de pratos (IA)
.\download_demo_images.ps1  # Windows
./download_demo_images.sh   # Linux/Mac

# 2. Gerar vídeo e Excel de demonstração
dotnet run --project DemoGenerator

# 3. Testar o Dish Analyzer
dotnet run --project DishAnalyzer
# Acesse: https://localhost:5001
# Upload: demo_files/video_restaurante.mp4 + demo_files/transacoes_softcom.xlsx
```

Veja [QUICKSTART_DEMO.md](QUICKSTART_DEMO.md) para mais detalhes.

## Requisitos

- .NET 10.0 SDK
- Conexão com internet (para API Edamam e download do FFmpeg na 1ª execução)
- Navegador moderno
