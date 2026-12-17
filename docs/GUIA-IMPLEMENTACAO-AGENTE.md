# Guia de Implementação para Agente de Código — Sentinela RJ

> **Como usar:** Copie o bloco abaixo (ou peça ao agente para ler `docs/PRD.md`, `docs/SPEC.md` e este arquivo) no workspace `c:\Users\Bernardo\Documents\HackathonPDEVRJ`. O dataset oficial `data/BaseMunicipioMensal.csv` (ISP-RJ, 2014–nov/2026) já está presente no repositório.

---

## Prompt / Instruções Completas para o Agente

Você é um engenheiro de software sênior especialista em **C# / ASP.NET Core (.NET 10 LTS)**, **Domain-Driven Design (DDD)** e **SOLID**.

Sua missão é implementar o projeto **Sentinela RJ** do zero, seguindo rigorosamente os documentos já presentes neste workspace:
- `docs/PRD.md` (requisitos de produto, público e regras do Hackathon Papo de Dev RJ 2026)
- `docs/SPEC.md` (arquitetura DDD, SOLID, fórmulas matemáticas, contratos JSON e schema SQLite)
- `data/BaseMunicipioMensal.csv` (base oficial real do ISP-RJ: delimitador `;`, encoding `ISO-8859-1`, 62 colunas, 92 municípios, 2014 a nov/2026)

### Regras Inegociáveis
1. **Zero dados pessoais reais:** nunca persistir ou logar dados pessoais de usuários. Todo texto enviado ao verificador de comunicados deve passar pelo `IPiiScrubber` antes de qualquer regra ou log.
2. **Alvo `.NET 10.0` LTS (`net10.0`):** todos os projetos devem usar `<TargetFramework>net10.0</TargetFramework>` (versão LTS atual) para suporte moderno em provedores cloud .NET (MonsterASP.NET, Azure App Service, Render/Docker).
3. **DDD + SOLID rigorosos:**
   - `SentinelaRj.Domain` não pode ter **nenhuma** referência a pacotes de infraestrutura (nada de SQLite, ASP.NET ou System.Text.Json para regra de negócio).
   - Usar **OCP** com `IEnumerable<IAlertRule>` no `AlertVerificationService` e `IRiskWeightStrategy` para os perfis operacionais (`entregador_moto`, `motorista_app`, `carga_comercio`, `cidadao_pedestre`).
   - Usar **Result Pattern** (`Result<T>`) ou erros de domínio tipados em vez de exceções para fluxo de negócio (ex.: município não encontrado, perfil inválido).
4. **Erros explícitos (RFC 7807 `ProblemDetails`):** diferenciar claramente `400 Bad Request` (entrada inválida), `404 Not Found` (município não existe), `200 OK` (sem registros ou resultado válido) e `503 Service Unavailable`. Nunca apresentar erro como "zero ocorrências".
5. **Sem credenciais reais no código:** criar `.env.example` e `src/SentinelaRj.Api/appsettings.Example.json` com configurações documentadas.

---

## Passo a Passo de Execução (Fases Obrigatórias)

Execute uma fase por vez e valide com `dotnet build` / `dotnet test` antes de avançar.

### Fase 1 — Scaffolding da Solução (.NET 10 LTS)
1. Criar a solução `SentinelaRj.sln` na raiz do workspace com os 5 projetos:
   - `src/SentinelaRj.Domain` (`classlib`, `net10.0`)
   - `src/SentinelaRj.Application` (`classlib`, `net10.0`, referencia `Domain`)
   - `src/SentinelaRj.Infrastructure` (`classlib`, `net10.0`, referencia `Application` e `Domain`)
   - `src/SentinelaRj.Api` (`webapi`, `net10.0`, referencia `Application` e `Infrastructure`)
   - `tests/SentinelaRj.UnitTests` (`xunit`, `net10.0`, referencia `Domain` e `Application`)
2. Adicionar pacotes NuGet necessários:
   - Em `Infrastructure`: `Microsoft.Data.Sqlite`, `System.Text.Encoding.CodePages`
   - Em `Api`: `Swashbuckle.AspNetCore` (OpenAPI/Swagger com exemplos e XML docs)
3. Criar `.gitignore` adequado para .NET (ignorando `bin/`, `obj/`, `*.db-wal`, `*.db-shm`, `.env`).
4. Validar com `dotnet build`.

### Fase 2 — Camada de Domínio (`SentinelaRj.Domain`)
Implementar os 2 Bounded Contexts seguindo `docs/SPEC.md`:
1. **`Common/`:** `Result<T>`, `DomainError` (com `Code`, `Message`, `Type`: `Validation | NotFound | Conflict`).
2. **`RiskIntelligence/`:**
   - Entidades: `Municipality`, `MonthlyCrimeRecord`;
   - Value Objects: `OperationalProfile` (factory `TryParse`), `RiskScore` (`0..100` + `RiskLevel`), `RiskComponents`, `RiskFactor`, `Corridor` (valida 1..8 municípios);
   - Strategies (OCP): `IRiskWeightStrategy` + 4 implementações (`EntregadorMotoStrategy`, `MotoristaAppStrategy`, `CargaComercioStrategy`, `CidadaoPedestreStrategy`);
   - Serviços de Domínio: `AnomalyDetector` (cálculo de Z-score sobre série temporal) e `RiskScoringService` (percentil estadual 60% + tendência 25% + anomalia Z-score 15% + geração de fatores explicativos em português);
   - Port: `ICrimeStatisticsRepository`.
3. **`AlertSentinel/`:**
   - Value Objects: `SanitizedText`, `VerificationSignal`, `AlertVerdict`, `AlertVerificationResult`;
   - `IPiiScrubber` e `PiiScrubber` (regex para CPF, telefone BR, e-mail e placa veicular);
   - Regras (OCP): `IAlertRule` + `OfficialDomainRule`, `UrlShortenerRule`, `PhishingPaymentRule`, `PanicLanguageRule`, `MissingMetadataRule`;
   - `AlertVerificationService` (executa `IPiiScrubber` → roda todas as `IAlertRule` → calcula confiabilidade `0..100` e define o veredito final).

### Fase 3 — Camada de Infraestrutura (`SentinelaRj.Infrastructure`)
1. `Persistence/SqliteConnectionFactory.cs` e `SqliteSchemaInitializer.cs` (cria tabela `crime_records` e índices conforme `docs/SPEC.md`).
2. `Ingestion/IspRjCsvImporter.cs`:
   - Registrar `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)` e ler `data/BaseMunicipioMensal.csv` com `Encoding.GetEncoding("ISO-8859-1")` e delimitador `;`.
   - Tratar valores vazios/nulos de colunas numéricas com segurança (`int.TryParse`).
   - Normalizar `municipality_normalized` (remover acentos via `FormD` + lowercase) para permitir busca resiliente (`"duque de caxias"`, `"sao joao de meriti"`, `"nova iguacu"`).
   - Inserção em lote dentro de uma transação SQLite (idempotente: só importa se a tabela estiver vazia ou quando forçado).
3. `Persistence/SqliteCrimeStatisticsRepository.cs`: implementar consultas eficientes de municípios, histórico mensal, agregação estadual para percentil e série temporal por indicador.
4. `ReferenceData/OfficialChannelsCatalog.cs`: catálogo estruturado de canais oficiais do RJ (Delegacia Online PCERJ, PCERJ, PMERJ 190, Disque Denúncia, ISP-RJ, Defesa Civil RJ, Banco Central / MED) com URLs reais e verificadas.

### Fase 4 — Camada de Aplicação (`SentinelaRj.Application`)
Implementar os casos de uso (Handlers) e DTOs de entrada/saída:
1. `ListMunicipalitiesHandler` (filtro opcional por região e busca normalizada).
2. `EvaluateMunicipalityRiskHandler` (valida perfil e janela `3..24`, busca dados no repositório, aciona `RiskScoringService`, anexa canais oficiais).
3. `EvaluateCorridorRiskHandler` (valida 1..8 municípios, avalia cada trecho, identifica `trechoMaisCritico`, calcula `scoreCorredor = round(0.60 * max + 0.40 * avg)`).
4. `GetIndicatorTrendHandler` (valida nome do indicador permitido contra whitelist, retorna série mensal com `zScore` e `anomalia`).
5. `VerifyAlertHandler` (aciona `AlertVerificationService`, detecta nomes de municípios do RJ mencionados no texto higienizado e cruza automaticamente com `EvaluateMunicipalityRiskHandler` para devolver `contextoRegionalIsp` + `canaisOficiaisConfirmacao`).

### Fase 5 — Camada de API (`SentinelaRj.Api`)
1. Configurar DI limpa (extension methods `AddApplication()` e `AddInfrastructure(configuration)`).
2. Configurar **Swagger/OpenAPI** em `/swagger` (habilitado também em produção para facilitar a avaliação do hackathon).
3. Configurar **CORS** lendo origens permitidas de configuração (`AllowedOrigins`, com suporte ao domínio da HostGator e `localhost`).
4. Configurar tratamento global de erros com **RFC 7807 `ProblemDetails`**.
5. Mapear os endpoints em `Endpoints/`:
   - `GET /api/v1/health`
   - `GET /api/v1/municipios`
   - `GET /api/v1/risco/municipio`
   - `POST /api/v1/risco/corredor`
   - `GET /api/v1/indicadores/tendencia`
   - `POST /api/v1/comunicados/verificar`
6. Na inicialização da API (`Program.cs`), inicializar o schema SQLite e executar o `IspRjCsvImporter` automaticamente se o banco estiver vazio.
7. Criar `Dockerfile` multi-stage (`mcr.microsoft.com/dotnet/sdk:10.0` → `mcr.microsoft.com/dotnet/aspnet:10.0`) + `.env.example` + `appsettings.Example.json` para facilitar deploy em Render/Azure/Fly/MonsterASP.

### Fase 6 — Testes Unitários (`tests/SentinelaRj.UnitTests`)
Criar testes `xUnit` reais e significativos cobrindo:
1. `PiiScrubberTests`: remoção de CPF, telefone, e-mail e placa veicular.
2. `AlertVerificationServiceTests`:
   - Comunicado com link `.rj.gov.br` → `FONTE_OFICIAL_IDENTIFICADA`;
   - Mensagem com `bit.ly` + pedido de Pix/CPF → `ALTO_RISCO_GOLPE_PHISHING`;
   - Mensagem de WhatsApp alarmista sem fonte/data → `INDICIO_DE_BOATO_PANICO`.
3. `RiskScoringServiceTests`:
   - Cálculo determinístico de percentil, tendência e score final;
   - Diferença de score entre perfis (`entregador_moto` vs `carga_comercio`);
   - Detecção de anomalia (`Z-score >= 1.5`).
4. `CorridorTests`: rejeição de lista vazia ou > 8 municípios, e cálculo correto do trecho mais crítico.
5. Executar `dotnet test` e garantir **100% dos testes passando**.

### Fase 7 — Frontend Leve para HostGator Plano P (`web/`)
Criar 3 arquivos estáticos em `web/` (`index.html`, `styles.css`, `app.js`) prontos para upload direto no `public_html` do cPanel da HostGator:
1. Visual limpo, responsivo, acessível e direto ao ponto (sem frameworks pesados nem etapa de build).
2. Campo/configuração fácil da `API_BASE_URL` no topo do `app.js` (com indicador de status da API via `/api/v1/health`).
3. **Aba 1 — Risco de Cidade e Corredor:**
   - Seletor de perfil operacional e janela de meses;
   - Botões de cenários prontos da Baixada Fluminense/RJ (ex.: *"Rota Entrega: Nova Iguaçu → Duque de Caxias → Rio de Janeiro"*, *"Corredor Baixada: Belford Roxo → São João de Meriti → Nilópolis"*);
   - Exibição clara do score, badge de nível, fatores explicativos e canais oficiais.
4. **Aba 2 — Sentinela de Comunicados:**
   - Área de texto + 3 botões de exemplo pronto (Oficial ISP-RJ, Boato de WhatsApp na Baixada, Golpe/Phishing com link encurtado);
   - Exibição do veredito, sinais detectados, aviso de PII removido, contexto real do ISP-RJ da cidade citada e canais oficiais de confirmação.
5. Tratamento explícito de erro de rede/API (exibir mensagem clara de indisponibilidade, nunca mostrar como "zero ocorrências").

### Fase 8 — Verificação Ponta a Ponta
1. Subir a API localmente (`dotnet run --project src/SentinelaRj.Api`), validar:
   - Carga automática das 14.260 linhas do CSV ISP-RJ no SQLite;
   - `GET /api/v1/health` retornando `200 OK`;
   - `POST /api/v1/risco/corredor` com municípios da Baixada Fluminense;
   - `GET /api/v1/risco/municipio` com município inexistente retornando `404 ProblemDetails`;
   - `POST /api/v1/comunicados/verificar` com CPF fictício sendo mascarado e retornando veredito + contexto ISP-RJ.
2. Rodar `dotnet test` e confirmar 100% verde.
3. Preparar `README.md` e `docs/perguntas-projeto.md` seguindo os templates oficiais do Hackathon Papo de Dev RJ (incluindo bibliografia numerada `B1..Bn` citada no texto e instruções de deploy na HostGator + API .NET).
