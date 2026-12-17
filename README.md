# Sentinela RJ

**API aberta de Inteligência de Risco Urbano (ISP-RJ) e Sentinela de Comunicados (Anti-Boato e Anti-Golpe)**  
*Hackathon de Natal — Papo de Dev RJ 2026 · Tema: Segurança Pública*

O **Sentinela RJ** ajuda moradores, entregadores, motoristas de aplicativo e comerciantes do Estado do Rio de Janeiro — com atenção especial à **Baixada Fluminense** e Região Metropolitana — a tomar decisões mais seguras antes de sair de casa e a auditar mensagens alarmantes ou links suspeitos recebidos no WhatsApp, **sem coletar nem armazenar dados pessoais**.

---

## O que o projeto entrega

1. **Inteligência de Risco por Município e Corredor (dados oficiais do ISP-RJ):**
   - Ingestão automática da base oficial `data/BaseMunicipioMensal.csv` (Instituto de Segurança Pública do RJ, 92 municípios, jan/2014 a nov/2026, 14.260 registros agregados) para SQLite.
   - Score explicável (`0–100`) e classificação (`BAIXO`, `MODERADO`, `ALTO`, `CRITICO`) calculado por perfil operacional (`entregador_moto`, `motorista_app`, `carga_comercio`, `cidadao_pedestre`), combinando:
     - **60%** percentil estadual na janela recente;
     - **25%** tendência/momentum em relação à janela anterior;
     - **15%** anomalia histórica via Z-score (últimos 24 meses).
   - Avaliação de **corredor multi-município** (1 a 8 cidades), identificando o **trecho mais crítico** (`scoreCorredor = round(0.60 * max + 0.40 * avg)`).
   - Série temporal por indicador com detecção de anomalias estatísticas (`Z-score >= 1.5`).
2. **Sentinela de Comunicados (Anti-Boato e Anti-Golpe com LGPD by Design):**
   - `PiiScrubber` mascara automaticamente CPF, telefone BR, e-mail e placa veicular (antiga e Mercosul) **antes** de qualquer regra ou resposta. Nenhum texto do usuário é persistido em banco ou logado.
   - Motor determinístico extensível (`IEnumerable<IAlertRule>`) que identifica domínios oficiais (`.rj.gov.br`, `.gov.br`, `disquedenuncia.org.br`), encurtadores (`bit.ly`, `tinyurl.com`, etc.), padrões de phishing/Pix/CPF, linguagem de pânico/corrente e ausência de data/órgão oficial.
   - Cruzamento automático com o contexto real do ISP-RJ quando o texto cita municípios do RJ + lista de canais oficiais de confirmação (PCERJ, PMERJ 190, ISP-RJ, Defesa Civil 199, Disque Denúncia, Banco Central MED).
3. **Painel Web Leve (`web/`) pronto para HostGator Plano P:**
   - 3 arquivos estáticos (`index.html`, `styles.css`, `app.js`), zero frameworks pesados e zero etapa de build.

---

## Arquitetura (DDD + SOLID em .NET 10 LTS)

```text
SentinelaRj.sln
├── src/
│   ├── SentinelaRj.Domain/          # Núcleo puro (zero pacotes externos): Common, RiskIntelligence, AlertSentinel
│   ├── SentinelaRj.Application/     # Casos de uso (Handlers), DTOs e composição AddApplication()
│   ├── SentinelaRj.Infrastructure/  # SQLite, Importador CSV ISP-RJ (ISO-8859-1 / ';') e Catálogo Oficial
│   └── SentinelaRj.Api/             # ASP.NET Core Minimal APIs (.NET 10), Swagger, CORS e RFC 7807 ProblemDetails
├── tests/
│   └── SentinelaRj.UnitTests/       # Testes unitários xUnit (Domain + Application)
├── data/
│   └── BaseMunicipioMensal.csv      # Dataset oficial ISP-RJ (sem dados pessoais)
├── web/                             # Frontend estático (HTML/CSS/JS) para HostGator Plano P
└── docs/
    ├── PRD.md
    ├── SPEC.md
    ├── GUIA-IMPLEMENTACAO-AGENTE.md
    └── perguntas-projeto.md
```

### Garantias Técnicas
- **Zero dados pessoais:** a base do ISP-RJ contém apenas contagens agregadas municipais; o verificador é stateless e higieniza PII antes de qualquer processamento.
- **Erros explícitos (RFC 7807 `ProblemDetails`):** `400 Bad Request` para filtros inválidos, `404 Not Found` para município inexistente, `200 OK` explícito para consultas válidas e `503 Service Unavailable` em falha de banco — nunca mascarando erro como "zero ocorrências".
- **Sem credenciais no repositório:** veja `.env.example` e `src/SentinelaRj.Api/appsettings.Example.json`.

---

## Como rodar localmente

### Pré-requisitos
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (LTS)

### 1. Compilar e rodar testes unitários
```bash
dotnet build SentinelaRj.sln
dotnet test SentinelaRj.sln
```

### 2. Subir a API localmente
```bash
dotnet run --project src/SentinelaRj.Api --urls http://localhost:5080
```
Na primeira execução, a API cria `data/sentinela.db` automaticamente e importa as **14.260 linhas** de `data/BaseMunicipioMensal.csv` de forma idempotente.

- **Documentação interativa Swagger/OpenAPI:** `http://localhost:5080/swagger`
- **Health Check:** `http://localhost:5080/api/v1/health`

### 3. Abrir o Frontend Estático (`web/`)
Sirva a pasta `web/` com qualquer servidor estático local (por exemplo, Live Server do VS Code na porta `5500` ou Python):
```bash
python -m http.server 5500 --directory web
```
Acesse `http://localhost:5500` (o painel aponta por padrão para `http://localhost:5080` e permite alterar a URL da API pelo botão **Configurar API** no topo).

---

## Principais Endpoints (`/api/v1`)

| Método | Rota | Descrição |
| :---: | --- | --- |
| `GET` | `/api/v1/health` | Status da API, total de registros ISP-RJ (14.260) e intervalo temporal (`2014-01` a `2026-11`). |
| `GET` | `/api/v1/municipios?regiao=Baixada&busca=caxias` | Lista os 92 municípios do RJ com filtro opcional por região e busca sem acento. |
| `GET` | `/api/v1/risco/municipio?municipio=Duque+de+Caxias&perfil=entregador_moto&meses=6` | Avalia risco operacional (0–100) de um município por perfil e janela (`3..24` meses). |
| `POST` | `/api/v1/risco/corredor` | Avalia corredor de 1 a 8 municípios, destacando `trechoMaisCritico` e `scoreCorredor`. |
| `GET` | `/api/v1/indicadores/tendencia?municipio=Nova+Iguaçu&indicador=estelionato&meses=12` | Série mensal com cálculo de `zScore` e flag `anomalia` (`Z-score >= 1.5`). |
| `POST` | `/api/v1/comunicados/verificar` | Higieniza PII (LGPD), classifica comunicado e cruza com dados oficiais do ISP-RJ. |
| `GET` | `/api/v1/whatsapp/status` | Retorna o status seguro da integração WhatsApp / Evolution API v2 (sem segredos). |
| `POST` | `/api/v1/whatsapp/webhook` | Webhook Evolution API v2 (`messages.upsert`), com suporte a `?dryRun=true` e zero persistência de PII. |

### Exemplos rápidos (`curl`)

```bash
# 1. Avaliar corredor Baixada -> Capital para entregador de moto
curl -X POST http://localhost:5080/api/v1/risco/corredor \
  -H "Content-Type: application/json" \
  -d '{"municipios":["Nova Iguaçu","Duque de Caxias","Rio de Janeiro"],"perfil":"entregador_moto","meses":6}'

# 2. Verificar comunicado suspeito com CPF fictício (mascarado automaticamente)
curl -X POST http://localhost:5080/api/v1/comunicados/verificar \
  -H "Content-Type: application/json" \
  -d '{"texto":"URGENTE REPASSEM!! Arrastão agora em Duque de Caxias, veja em http://bit.ly/alerta-rj e confirme seu CPF 123.456.789-01 via Pix"}'
```

---

## Bot de WhatsApp (Evolution API v2)

O Sentinela RJ expõe um webhook stateless compatível com o contrato oficial `messages.upsert` da **Evolution API v2**, reutilizando diretamente o motor de risco do ISP-RJ e o verificador anti-boato com `PiiScrubber` (**zero PII em logs, banco ou resposta JSON**).

### Comandos suportados no WhatsApp
- `ajuda` / `menu` / `oi` — lista os comandos disponíveis.
- `risco <município> [perfil]` — avalia o risco ISP-RJ (perfis: `moto`, `app`, `carga`, `pedestre`; padrão `moto`). Ex.: `risco Duque de Caxias moto`.
- `corredor <c1>, <c2>... [| perfil]` — avalia um corredor (aceita `,`, `;` ou `->`). Ex.: `corredor Nova Iguaçu, Duque de Caxias, Rio de Janeiro | moto`.
- `verificar <texto>` ou **qualquer mensagem encaminhada** — executa o verificador anti-boato/anti-golpe com remoção automática de PII.

### Opção A — Testar em 5 segundos (sem celular e sem Docker)
Com a API rodando localmente (`dotnet run --project src/SentinelaRj.Api --urls http://localhost:5080`):
1. **Painel Web (`web/index.html`):** abra a aba **Bot WhatsApp** (modo simulação explícito) e clique em um dos 3 atalhos rápidos (`ajuda`, `risco Duque de Caxias moto` ou `[Exemplo fictício] Golpe com CPF fictício`).
2. **Swagger / `.http`:** teste `GET /api/v1/whatsapp/status` e `POST /api/v1/whatsapp/webhook?dryRun=true` (exemplos prontos em `src/SentinelaRj.Api/SentinelaRj.Api.http`).
3. **Smoke-test automatizado:** execute `.\scripts\smoke-test.ps1` para validar todos os endpoints da API, incluindo o webhook WhatsApp e a remoção de PII.

### Opção B — WhatsApp real local (Docker Compose + QR Code)
1. Suba a API + Postgres + Evolution API v2 (sem Redis, sem salvar histórico de mensagens ou contatos):
   ```bash
   docker compose -f docker-compose.yml -f docker-compose.whatsapp.yml up -d
   ```
2. Crie a instância `sentinela` na Evolution API:
   ```powershell
   .\scripts\setup-evolution.ps1
   ```
3. Abra `http://localhost:8081/manager` (API Key padrão local: `sentinela-dev-key-local`), escaneie o QR Code no WhatsApp e envie `ajuda` ou `risco Duque de Caxias moto`.
   - *Proteção ativa por padrão:* mensagens próprias (`fromMe`), `status@broadcast` e grupos (`@g.us`) são ignorados para não interferir no celular de quem testa.

---

## Percurso Guiado de Avaliação (para Jurados)

1. Acesse `/swagger` e execute `GET /api/v1/health` para confirmar a base real do ISP-RJ carregada (`14.260` registros, `92` municípios, `2014-01` a `2026-11`).
2. No painel web (`web/index.html`), na aba **Risco de Cidade e Corredor**, clique no cenário pronto **"Rota Entrega: Nova Iguaçu / Duque de Caxias / Rio de Janeiro"** e compare o resultado mudando o perfil para **Carga e Comércio Local**.
3. Na aba **Sentinela de Comunicados**, teste os 3 botões de exemplo pronto (Comunicado oficial ISP-RJ, Boato na Baixada e Golpe com `bit.ly` + CPF fictício) e observe o mascaramento automático `[CPF_REMOVIDO]` / `[TELEFONE_REMOVIDO]` e o cruzamento automático com os indicadores oficiais do município citado.
4. Valide o tratamento explícito de erro consultando `GET /api/v1/risco/municipio?municipio=Atlantis&perfil=entregador_moto` (`404 ProblemDetails`) e `perfil=invalido` (`400 ProblemDetails`).

---

## Guia de Deploy (API .NET 10 + HostGator Plano P)

### Backend (.NET 10 LTS via Docker / Render / Fly.io / Azure / MonsterASP.NET)
O repositório inclui `Dockerfile` multi-stage (`mcr.microsoft.com/dotnet/sdk:10.0` → `mcr.microsoft.com/dotnet/aspnet:10.0`) com o CSV oficial já empacotado:
```bash
docker build -t sentinela-rj-api .
docker run -p 8080:8080 \
  -e SENTINELA_ALLOWED_ORIGINS="https://seu-dominio-hostgator.com.br,https://www.seu-dominio-hostgator.com.br" \
  sentinela-rj-api
```
Copie `.env.example` ou `src/SentinelaRj.Api/appsettings.Example.json` para configurar `SENTINELA_ALLOWED_ORIGINS` com o domínio HTTPS da HostGator.

### Frontend Estático (HostGator Plano P via cPanel)
1. Edite a linha `DEFAULT_API_BASE_URL` no topo de `web/app.js` apontando para a URL HTTPS da API publicada.
2. No **cPanel da HostGator**, abra o **Gerenciador de Arquivos** → `public_html/` (ou subpasta `public_html/sentinela/`).
3. Envie os 3 arquivos de `web/` (`index.html`, `styles.css`, `app.js`).
4. Garanta que o SSL (HTTPS) esteja ativo no domínio para permitir chamadas CORS seguras à API.
