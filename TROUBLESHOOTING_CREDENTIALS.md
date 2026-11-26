# 🔧 Troubleshooting: Credenciais Edamam

## Problema: "App is showing error for app id"

### ✅ Correção Aplicada

Adicionei o `<UserSecretsId>` ao `.csproj` (estava faltando!) e logs de diagnóstico.

---

## 🚀 Passos para Resolver

### 1. Re-inicializar User Secrets

Como o `UserSecretsId` foi adicionado agora, você precisa re-inicializar:

```bash
cd /home/george/Documents/workspace5/DishAnalyzer

# Remover secrets antigos (se existirem)
rm -rf ~/.microsoft/usersecrets/DishAnalyzer-2024-Secrets

# Inicializar com o novo ID
dotnet user-secrets init

# Adicionar suas credenciais
dotnet user-secrets set "Edamam:AppId" "SEU_APP_ID_AQUI"
dotnet user-secrets set "Edamam:AppKey" "SEU_APP_KEY_AQUI"

# Verificar se foram salvas
dotnet user-secrets list
```

**Saída esperada:**
```
Edamam:AppId = seu_app_id_real
Edamam:AppKey = seu_app_key_real
```

### 2. Verificar o Ambiente

User Secrets **só funcionam no ambiente Development**. Execute:

```bash
dotnet run --project DishAnalyzer
```

Nos logs, procure por:
```
Environment: Development
User Secrets enabled: True
Edamam API configured - AppId: abcd..., Using default: False
```

Se aparecer `Using default: True`, as credenciais **não foram carregadas**.

### 3. Forçar Ambiente Development

Se o ambiente não estiver como Development, force com:

```bash
# Opção 1: Variável de ambiente
export ASPNETCORE_ENVIRONMENT=Development
dotnet run --project DishAnalyzer

# Opção 2: Inline (Linux/Mac)
ASPNETCORE_ENVIRONMENT=Development dotnet run --project DishAnalyzer

# Opção 3: Inline (Windows PowerShell)
$env:ASPNETCORE_ENVIRONMENT="Development"; dotnet run --project DishAnalyzer
```

### 4. Verificar o Arquivo de Secrets

O arquivo deve estar em:

**Linux/Mac:**
```
~/.microsoft/usersecrets/DishAnalyzer-2024-Secrets/secrets.json
```

**Conteúdo esperado:**
```json
{
  "Edamam:AppId": "seu_app_id_real",
  "Edamam:AppKey": "seu_app_key_real"
}
```

### 5. Verificar Credenciais no Dashboard Edamam

1. Acesse: https://developer.edamam.com/
2. Faça login
3. Vá em **Dashboard** → **Applications**
4. Copie o **Application ID** e **Application Keys**
5. Confirme que está usando a **Food Database API v2** (não a Recipe API)

---

## 🔍 Diagnóstico com Logs

Após aplicar as correções, execute e observe os logs:

### ✅ Cenário Correto
```
Environment: Development
User Secrets enabled: True
Edamam API configured - AppId: abcd..., Using default: False
```

### ❌ Cenário 1: Secrets não carregados
```
Environment: Production
User Secrets enabled: False
Edamam API configured - AppId: YOUR..., Using default: True
⚠️  Edamam credentials not configured!
```
**Solução:** Force o ambiente para Development (passo 3)

### ❌ Cenário 2: Secrets com valores errados
```
Environment: Development
User Secrets enabled: True
Edamam API configured - AppId: YOUR..., Using default: True
⚠️  Edamam credentials not configured!
```
**Solução:** Re-execute os comandos do passo 1

### ❌ Cenário 3: Credenciais inválidas na API
```
Environment: Development
User Secrets enabled: True
Edamam API configured - AppId: abcd..., Using default: False
Edamam API error: 401 - {"message":"Invalid API key"}
```
**Solução:** Verifique as credenciais no dashboard da Edamam (passo 5)

---

## 🧪 Teste Rápido da API

Teste diretamente no terminal para validar suas credenciais:

```bash
# Substitua SEU_APP_ID e SEU_APP_KEY
curl -X POST "https://api.edamam.com/api/vision/v1/nutrients?app_id=SEU_APP_ID&app_key=SEU_APP_KEY&beta=true" \
  -H "Content-Type: image/jpeg" \
  --data-binary @demo_images/prato1.png
```

**Resposta esperada (200 OK):**
```json
{
  "combined": {
    "recipe": {
      "label": "...",
      "calories": 123,
      ...
    }
  },
  "dishes": [...]
}
```

**Se retornar 401:**
```json
{
  "message": "Invalid API key"
}
```
→ Suas credenciais estão incorretas ou expiradas

**Se retornar 403:**
```json
{
  "message": "Forbidden"
}
```
→ Sua conta não tem acesso à Vision API (Beta)

---

## 📋 Checklist Final

- [ ] `<UserSecretsId>` adicionado ao `.csproj`
- [ ] `dotnet user-secrets init` executado
- [ ] Credenciais adicionadas com `dotnet user-secrets set`
- [ ] `dotnet user-secrets list` mostra os valores corretos
- [ ] Ambiente configurado como `Development`
- [ ] Credenciais validadas no dashboard da Edamam
- [ ] Teste direto com `curl` funciona

---

## 🆘 Ainda com problemas?

Se nada funcionar, me envie:

1. Saída de `dotnet user-secrets list` (oculte os valores reais)
2. Logs completos do `dotnet run`
3. Resultado do teste com `curl`
4. Conteúdo do arquivo `secrets.json` (oculte os valores reais)

Com essas informações posso ajudar a identificar o problema exato!
