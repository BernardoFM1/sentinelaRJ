# SPEC — Especificação Técnica e Arquitetural (DDD + SOLID)

> **Projeto:** Sentinela RJ (`https://github.com/BernardoFM1/sentinelaRJ`)  
> **Runtime Alvo:** `.NET 10.0` LTS (`ASP.NET Core Minimal APIs`) — versão LTS vigente com suporte em provedores cloud .NET (MonsterASP.NET, Azure App Service, Render/Docker)  
> **Banco de Dados:** SQLite (`Microsoft.Data.Sqlite` / EF Core ou Dapper)  
> **Testes:** `xUnit` + `FluentAssertions` (ou `Assert` nativo)  
> **Frontend:** HTML5 + CSS3 + JavaScript ES6 Vanilla (zero build, deploy direto na HostGator Plano P via cPanel)

---

## 1. Arquitetura Domain-Driven Design (DDD)

### 1.1 Linguagem Ubíqua (Ubiquitous Language)
| Termo de Domínio | Definição |
| --- | --- |
| **Município** | Unidade territorial oficial do RJ presente na base do ISP-RJ (`fmun_cod`, `fmun`, `regiao`). |
| **RegistroMensalCrime** | Snapshot estatístico agregado de um município em um determinado `(ano, mes)`, sem dados pessoais. |
| **PerfilOperacional** | Papel do usuário em circulação (`entregador_moto`, `motorista_app`, `carga_comercio`, `cidadao_pedestre`) que determina os pesos de cada crime. |
| **AvaliacaoRiscoMunicipio** | Resultado explicável (score `0..100`, nível, percentil, tendência, Z-score e fatores) para um município + perfil + janela de meses. |
| **CorredorUrbano** | Sequência ordenada de 1 a 8 municípios que representam um trajeto (ex.: Nova Iguaçu → Duque de Caxias → Rio de Janeiro). |
| **Comunicado** | Texto submetido para análise de confiabilidade, obrigatoriamente higienizado de PII antes do processamento. |
| **VereditoComunicado** | Classificação determinística do comunicado (`FONTE_OFICIAL_IDENTIFICADA`, `INDICIO_DE_BOATO_PANICO`, `ALTO_RISCO_GOLPE_PHISHING`, `NAO_VERIFICADO_CONFIRMAR_OFICIAL`) com evidências e contexto regional. |

### 1.2 Bounded Contexts (Contextos Delimitados)
A solução é dividida em **2 Bounded Contexts** principais que se comunicam via contrato de aplicação (sem acoplamento direto de banco):
1. **RiscoUrbano (`RiskIntelligence`)**: Ingestão e consulta de indicadores ISP-RJ, cálculo de score por perfil operacional, avaliação de corredor e detecção de anomalias temporais.
2. **VerificacaoComunicados (`AlertSentinel`)**: Higienização de PII, extração e validação de URLs/domínios oficiais, detecção de sinais de boato/pânico/phishing e enriquecimento com contexto regional (consumindo um *Port* de leitura do contexto `RiscoUrbano`).

### 1.3 Estrutura de Projetos (.NET Solution — Clean Architecture + DDD)
```text
SentinelaRj.sln
├── src/
│   ├── SentinelaRj.Domain/                  # Núcleo puro (zero dependências externas)
│   │   ├── Common/                          # Result<T>, DomainError, Guard
│   │   ├── RiskIntelligence/
│   │   │   ├── Entities/                    # Municipality, MonthlyCrimeRecord
│   │   │   ├── ValueObjects/                # OperationalProfile, RiskScore, RiskLevel, RiskFactor, Corridor
│   │   │   ├── Services/                    # IRiskScoringPolicy, RiskScoringService, AnomalyDetector
│   │   │   └── Repositories/                # ICrimeStatisticsRepository (Port)
│   │   └── AlertSentinel/
│   │       ├── ValueObjects/                # SanitizedText, ExtractedUrl, VerificationSignal, AlertVerdict
│   │       ├── Rules/                       # IAlertRule (OCP!), OfficialDomainRule, UrlShortenerRule,
│   │       │                                # PanicLanguageRule, PhishingPaymentRule, MissingMetadataRule
│   │       └── Services/                    # IPiiScrubber, PiiScrubber, AlertVerificationService
│   ├── SentinelaRj.Application/             # Casos de uso (orquestração, DTOs, validações)
│   │   ├── RiskIntelligence/
│   │   │   ├── Queries/                     # ListMunicipalitiesHandler, EvaluateMunicipalityRiskHandler,
│   │   │   │                                # EvaluateCorridorRiskHandler, GetIndicatorTrendHandler
│   │   │   └── DTOs/
│   │   └── AlertSentinel/
│   │       ├── Commands/                    # VerifyAlertHandler
│   │       └── DTOs/
│   ├── SentinelaRj.Infrastructure/          # Adaptadores (SQLite, CSV ISP-RJ, Catálogo Oficial)
│   │   ├── Persistence/                     # SqliteConnectionFactory, SqliteSchemaInitializer,
│   │   │                                    # SqliteCrimeStatisticsRepository
│   │   ├── Ingestion/                       # IspRjCsvImporter (ISO-8859-1, ';')
│   │   └── ReferenceData/                   # OfficialChannelsCatalog (PCERJ, PMERJ, ISP, Disque Denúncia)
│   └── SentinelaRj.Api/                     # Minimal APIs, Swagger/OpenAPI, ProblemDetails, CORS
│       ├── Endpoints/                       # MunicipalityEndpoints, RiskEndpoints, AlertEndpoints, HealthEndpoints
│       ├── Middleware/                      # GlobalExceptionHandler (RFC 7807)
│       ├── Program.cs
│       └── appsettings.Example.json
├── tests/
│   └── SentinelaRj.UnitTests/               # Testes xUnit cobrindo Domain + Application
├── data/
│   └── BaseMunicipioMensal.csv              # Dataset oficial ISP-RJ (sem dados pessoais)
├── web/                                     # Frontend estático para HostGator Plano P
│   ├── index.html
│   ├── styles.css
│   └── app.js
└── docs/
    ├── PRD.md
    ├── SPEC.md
    ├── GUIA-IMPLEMENTACAO-AGENTE.md
    └── perguntas-projeto.md                 # Template oficial do hackathon
```

---

## 2. Aplicação Explícita dos Princípios SOLID

| Princípio | Como é aplicado no Sentinela RJ |
| --- | --- |
| **S — Single Responsibility** | `PiiScrubber` só higieniza dados pessoais; `IspRjCsvImporter` só faz parse e carga do CSV; `RiskScoringService` só calcula score; cada endpoint só traduz HTTP ↔ Application DTO. |
| **O — Open/Closed** | `AlertVerificationService` recebe `IEnumerable<IAlertRule>`. Para adicionar uma nova regra de detecção de golpe/boato, basta criar uma nova classe implementando `IAlertRule` e registrá-la na DI — sem modificar o serviço existente. O mesmo vale para perfis operacionais via `IRiskWeightStrategy`. |
| **L — Liskov Substitution** | Qualquer implementação de `IAlertRule`, `IRiskWeightStrategy` ou `ICrimeStatisticsRepository` (SQLite real ou InMemory nos testes) pode substituir outra mantendo exatamente o mesmo contrato e invariantes. |
| **I — Interface Segregation** | Interfaces pequenas e focadas: `ICrimeStatisticsRepository` (leitura de indicadores), `ICrimeDataIngestionRepository` (escrita na carga inicial), `IOfficialChannelsProvider` (consulta de canais oficiais), `IPiiScrubber`. |
| **D — Dependency Inversion** | `Domain` e `Application` dependem apenas de abstrações (`ICrimeStatisticsRepository`, `IAlertRule`, `IPiiScrubber`). `Infrastructure` implementa e `Api` faz a composição via `IServiceCollection`. |

---

## 3. Especificação dos Dados (ISP-RJ + SQLite)

### 3.1 Fonte Real Verificada (`data/BaseMunicipioMensal.csv`)
- **Origem:** Instituto de Segurança Pública do RJ (`https://www.ispdados.rj.gov.br/Arquivos/BaseMunicipioMensal.csv`)
- **Formato:** CSV delimitado por `;`, encoding `ISO-8859-1` (`CodePagesEncodingProvider` no .NET)
- **Volume:** 14.260 linhas · 92 municípios · Jan/2014 a Nov/2026
- **Colunas utilizadas pelo domínio:**
  `fmun_cod`, `fmun`, `ano`, `mes`, `mes_ano`, `regiao`, `roubo_transeunte`, `roubo_celular`, `roubo_em_coletivo`, `roubo_rua`, `roubo_veiculo`, `roubo_carga`, `roubo_comercio`, `total_roubos`, `furto_veiculos`, `furto_celular`, `total_furtos`, `estelionato`, `extorsao`, `sequestro_relampago`, `letalidade_violenta`, `recuperacao_veiculos`, `registro_ocorrencias`

### 3.2 Schema SQLite (`sentinela.db`)
```sql
CREATE TABLE IF NOT EXISTS crime_records (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    municipality_code INTEGER NOT NULL,
    municipality_name TEXT NOT NULL,
    municipality_normalized TEXT NOT NULL, -- sem acentos e lowercase para busca resiliente
    region TEXT NOT NULL,
    year INTEGER NOT NULL,
    month INTEGER NOT NULL,
    roubo_transeunte INTEGER NOT NULL DEFAULT 0,
    roubo_celular INTEGER NOT NULL DEFAULT 0,
    roubo_em_coletivo INTEGER NOT NULL DEFAULT 0,
    roubo_rua INTEGER NOT NULL DEFAULT 0,
    roubo_veiculo INTEGER NOT NULL DEFAULT 0,
    roubo_carga INTEGER NOT NULL DEFAULT 0,
    roubo_comercio INTEGER NOT NULL DEFAULT 0,
    total_roubos INTEGER NOT NULL DEFAULT 0,
    furto_veiculos INTEGER NOT NULL DEFAULT 0,
    furto_celular INTEGER NOT NULL DEFAULT 0,
    total_furtos INTEGER NOT NULL DEFAULT 0,
    estelionato INTEGER NOT NULL DEFAULT 0,
    extorsao INTEGER NOT NULL DEFAULT 0,
    sequestro_relampago INTEGER NOT NULL DEFAULT 0,
    letalidade_violenta INTEGER NOT NULL DEFAULT 0,
    recuperacao_veiculos INTEGER NOT NULL DEFAULT 0,
    registro_ocorrencias INTEGER NOT NULL DEFAULT 0,
    UNIQUE(municipality_code, year, month)
);

CREATE INDEX IF NOT EXISTS idx_crime_muni_ym ON crime_records(municipality_normalized, year, month);
CREATE INDEX IF NOT EXISTS idx_crime_region ON crime_records(region);
```

---

## 4. Regras de Domínio & Fórmulas Matemáticas

### 4.1 Perfis Operacionais e Pesos (`IRiskWeightStrategy`)
Cada perfil define um índice ponderado mensal $I_{m,t}$ a partir das ocorrências do município $m$ no mês $t$:
- **`entregador_moto`**: `0.40 * roubo_veiculo + 0.35 * roubo_celular + 0.25 * roubo_transeunte`
- **`motorista_app`**: `0.45 * roubo_veiculo + 0.30 * roubo_celular + 0.15 * roubo_transeunte + 0.10 * sequestro_relampago`
- **`carga_comercio`**: `0.40 * roubo_carga + 0.30 * roubo_comercio + 0.30 * estelionato`
- **`cidadao_pedestre`**: `0.35 * roubo_transeunte + 0.30 * roubo_celular + 0.20 * roubo_em_coletivo + 0.15 * furto_celular`

### 4.2 Cálculo do Score de Risco (`0` a `100`)
Dada uma janela de $W$ meses recentes (padrão $W = 6$, intervalo válido `3..24`) encerrada no último mês disponível na base:
1. **Componente 1 — Posição Relativa Estadual (peso 60%):**
   - Soma $S_m$ do índice ponderado nos últimos $W$ meses para cada um dos 92 municípios;
   - Percentil relativo $P_m \in [0, 100]$ do município $m$ entre os 92 municípios do estado.
2. **Componente 2 — Tendência / Momentum (peso 25%):**
   - Compara $S_m$ (últimos $W$ meses) com $S_{m,\text{prev}}$ ($W$ meses imediatamente anteriores):
   - $\Delta\% = \frac{S_m - S_{m,\text{prev}}}{\max(S_{m,\text{prev}}, 1)} \times 100$
   - Mapeado linearmente para $[0, 100]$ com saturação em $[-50\%, +50\%]$: $T_m = \text{clamp}(50 + \Delta\%, 0, 100)$.
3. **Componente 3 — Anomalia Histórica / Z-Score (peso 15%):**
   - Calcula média $\mu$ e desvio padrão $\sigma$ dos últimos 24 meses de $I_{m,t}$;
   - $z = \frac{I_{m,\text{ultimo}} - \mu}{\max(\sigma, 0.001)}$;
   - Mapeado para $[0, 100]$: $A_m = \text{clamp}(50 + 20 \cdot z, 0, 100)$.
4. **Score Final:**
   $$\text{Score} = \text{round}(0.60 \cdot P_m + 0.25 \cdot T_m + 0.15 \cdot A_m)$$
5. **Classificação (`RiskLevel`):**
   - `0..34`: `BAIXO`
   - `35..59`: `MODERADO`
   - `60..79`: `ALTO`
   - `80..100`: `CRITICO`

### 4.3 Avaliação de Corredor (`Corridor`)
Para uma lista de $k$ municípios ($1 \le k \le 8$):
- Calcula a `AvaliacaoRiscoMunicipio` de cada trecho;
- `trechoMaisCritico` = município com maior score;
- `scoreCorredor` = `round(0.60 * max(scores) + 0.40 * avg(scores))` (o elo mais fraco pesa mais na segurança do trajeto).

### 4.4 Regras Determinísticas do Sentinela (`IAlertRule`)
1. **PII Scrubber (executado primeiro):**
   - CPF (`\b\d{3}\.?\d{3}\.?\d{3}-?\d{2}\b`) → `[CPF_REMOVIDO]`
   - Telefone BR (`\b(?:\+?55\s?)?(?:\(?\d{2}\)?\s?)?9?\d{4}-?\d{4}\b`) → `[TELEFONE_REMOVIDO]`
   - E-mail → `[EMAIL_REMOVIDO]`
   - Placa veicular (padrão antigo/Mercosul) → `[PLACA_REMOVIDA]`
2. **Regras (`IAlertRule`)** — cada regra retorna um `VerificationSignal` (código, severidade, delta de confiança, explicação):
   - `OfficialDomainRule`: extrai URLs; se domínio termina em `.rj.gov.br`, `.gov.br`, `ispdados.rj.gov.br`, `disquedenuncia.org.br`, soma confiança (`+30`); se domínio externo não oficial, reduz (`-25`).
   - `UrlShortenerRule`: detecta `bit.ly`, `tinyurl.com`, `t.co`, `cutt.ly`, `shorturl.at` (`-25`, risco de ocultação de destino).
   - `PhishingPaymentRule`: detecta combinação de termos como `pix`, `chave`, `codigo`, `clique aqui`, `atualize seu cadastro`, `conta bloqueada`, `taxa`, `transferencia` (`-40`, alto risco de golpe).
   - `PanicLanguageRule`: detecta gatilhos clássicos de boato (`repassem`, `urgente`, `compartilhe`, `um amigo da policia`, `toque de recolher`, `arrastao geral`, excesso de caixa alta/exclamações) (`-25`).
   - `MissingMetadataRule`: se o texto afirma um evento urgente sem mencionar data/horário ou órgão oficial identificável (`-15`).
3. **Veredito Final (score base = `60`, clamp `0..100`):**
   - Se acionou `PhishingPaymentRule` ou URL suspeita + pedido de ação → `ALTO_RISCO_GOLPE_PHISHING`;
   - Senão, se acionou `OfficialDomainRule` (positivo) e score ≥ 75 → `FONTE_OFICIAL_IDENTIFICADA`;
   - Senão, se score ≤ 40 → `INDICIO_DE_BOATO_PANICO`;
   - Caso contrário → `NAO_VERIFICADO_CONFIRMAR_OFICIAL`.

---

## 5. Contratos da API REST (`/api/v1`)

### 5.1 `GET /api/v1/health`
Retorna status da API, versão, total de registros carregados no SQLite e intervalo temporal da base ISP-RJ (`2014-01` a `2026-11`).

### 5.2 `GET /api/v1/municipios?regiao=Baixada&busca=caxias`
Retorna lista de municípios disponíveis com `codigo`, `nome` e `regiao`.

### 5.3 `GET /api/v1/risco/municipio?municipio=Duque+de+Caxias&perfil=entregador_moto&meses=6`
**Resposta `200 OK`:**
```json
{
  "municipio": "Duque de Caxias",
  "regiao": "Baixada Fluminense",
  "perfil": "entregador_moto",
  "janelaMeses": 6,
  "periodoAnalisado": "2026-06 a 2026-11",
  "score": 84,
  "nivel": "CRITICO",
  "componentes": {
    "percentilEstadual": 96.7,
    "tendenciaPercentual": 8.4,
    "zScoreUltimoMes": 0.62
  },
  "principaisIndicadores": {
    "rouboVeiculo": 412,
    "rouboCelular": 538,
    "rouboTranseunte": 310,
    "estelionato": 2890
  },
  "fatores": [
    "Município no percentil 96,7 do estado para o perfil entregador_moto nos últimos 6 meses.",
    "Variação de +8,4% no índice ponderado em relação aos 6 meses anteriores."
  ],
  "canaisOficiais": [
    { "nome": "Delegacia Online PCERJ", "url": "https://delegaciaonline.pcivil.rj.gov.br/", "tipo": "Registro de Ocorrência" },
    { "nome": "Disque Denúncia RJ", "contato": "(21) 2253-1177", "url": "https://www.disquedenuncia.org.br/", "tipo": "Denúncia Anônima" },
    { "nome": "Polícia Militar (Emergência)", "contato": "190", "tipo": "Emergência" }
  ],
  "fonteDados": "ISP-RJ — BaseMunicipioMensal.csv (dados públicos agregados sem dados pessoais)"
}
```

### 5.4 `POST /api/v1/risco/corredor`
**Request:**
```json
{
  "municipios": ["Nova Iguaçu", "Duque de Caxias", "Rio de Janeiro"],
  "perfil": "entregador_moto",
  "meses": 6
}
```
**Resposta `200 OK`:** retorna `scoreCorredor`, `nivelCorredor`, `trechoMaisCritico`, lista detalhada `trechos[]` e `recomendacoes[]`.

### 5.5 `GET /api/v1/indicadores/tendencia?municipio=Nova+Iguaçu&indicador=estelionato&meses=12`
Retorna série mensal com `ano`, `mes`, `valor`, `zScore` e `anomalia: true|false`.

### 5.6 `POST /api/v1/comunicados/verificar`
**Request:**
```json
{
  "texto": "URGENTE REPASSEM!! Arrastão agora em Duque de Caxias, veja os bloqueios em http://bit.ly/alerta-rj e confirme seu CPF"
}
```
**Resposta `200 OK`:**
```json
{
  "veredito": "ALTO_RISCO_GOLPE_PHISHING",
  "confiabilidade": 15,
  "piiRemovido": true,
  "textoHigienizado": "URGENTE REPASSEM!! Arrastão agora em Duque de Caxias, veja os bloqueios em http://bit.ly/alerta-rj e confirme seu CPF",
  "sinais": [
    { "codigo": "URL_ENCURTADA", "severidade": "ALTA", "descricao": "Link encurtado (bit.ly) oculta o destino real." },
    { "codigo": "LINGUAGEM_PANICO", "severidade": "MEDIA", "descricao": "Uso de gatilhos de urgência/repasse sem órgão oficial ou data." }
  ],
  "municipiosMencionados": ["Duque de Caxias"],
  "contextoRegionalIsp": {
    "municipio": "Duque de Caxias",
    "nivelGeral": "CRITICO",
    "score": 84,
    "periodo": "2026-06 a 2026-11"
  },
  "canaisOficiaisConfirmacao": [
    { "nome": "Polícia Civil RJ (PCERJ)", "url": "https://www.policiacivil.rj.gov.br/" },
    { "nome": "Polícia Militar RJ (PMERJ)", "url": "https://portal.pmerj.rj.gov.br/" },
    { "nome": "ISP Dados Abertos", "url": "https://www.ispdados.rj.gov.br/" }
  ]
}
```

### 5.7 Padrão de Erros (`ProblemDetails` RFC 7807)
- `400 Bad Request`: perfil inválido, lista de municípios vazia ou > 8 itens, janela fora de `3..24`, texto vazio ou > 4000 caracteres.
- `404 Not Found`: município não encontrado na base oficial do ISP-RJ (sugerindo consultar `GET /api/v1/municipios`).
- `503 Service Unavailable`: falha de acesso ao banco SQLite (nunca mascarar erro como "zero ocorrências").
