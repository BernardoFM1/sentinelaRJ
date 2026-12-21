# Sentinela RJ

**Hackathon de Natal — Papo de Dev RJ · 2026**  
**Tema:** Segurança Pública  
**Participante:** [PREENCHER: Nome completo]  
**Área de atuação:** [PREENCHER: ex. Back End / Full Stack]  
**Formato da entrega:** Aplicação web interativa (frontend estático na HostGator + API REST aberta em .NET 10 LTS + integração WhatsApp via Evolution API v2)  
**Pitch:** [PREENCHER: Link público/não listado do vídeo de até 1min30]  
**Perfil para divulgação em caso de premiação:** [PREENCHER: Link do LinkedIn / GitHub / Instagram]

---

## Sobre o projeto

O **Sentinela RJ** é uma plataforma aberta de segurança pública voltada para moradores, entregadores, motoristas de aplicativo e comerciantes do Estado do Rio de Janeiro, com atenção especial à **Baixada Fluminense** e Região Metropolitana. A solução reúne prevenção territorial, verificação anti-golpe e acesso sem atrito no WhatsApp em uma única API aberta, **sem coletar nem armazenar dados pessoais**:

1. **Inteligência de Risco por Município e Corredor (dados públicos reais do ISP-RJ):** traduz a base oficial `data/BaseMunicipioMensal.csv` (92 municípios, jan/2014 a nov/2026, 14.260 registros agregados) em um score explicável de `0` a `100` por perfil operacional (`entregador_moto`, `motorista_app`, `carga_comercio` e `cidadao_pedestre`), destacando o trecho mais crítico de um trajeto (1 a 8 municípios) e anomalias mensais (`Z-score >= 1,5`).
2. **Sentinela de Comunicados (Anti-Boato e Anti-Golpe com LGPD by Design):** permite auditar mensagens alarmantes ou links suspeitos recebidos no WhatsApp. Antes de qualquer análise, o `PiiScrubber` mascara automaticamente CPF, telefone, e-mail e placa veicular, executa regras determinísticas auditáveis, cruza com o cenário oficial do ISP-RJ da cidade citada e direciona para canais oficiais verificados.
3. **Bot de WhatsApp (mesmo motor via Evolution API v2):** expõe um webhook stateless compatível com `messages.upsert` (testável em 5 segundos no painel web em modo simulação `dryRun=true`, ou conectável via Docker Compose com QR Code) para levar a consulta de risco e a triagem de golpes diretamente ao aplicativo mais usado no dia a dia.

---

## Acesso à entrega

- **Aplicação web (HostGator):** https://sentinela.bernardofm.dev/
- **API pública — Swagger / OpenAPI (Render):** https://sentinelarj.onrender.com/swagger
- **Health Check da API (dados ISP-RJ carregados):** https://sentinelarj.onrender.com/api/v1/health
- **Código-fonte:** https://github.com/BernardoFM1/sentinelaRJ

> Nota de hospedagem: o frontend estático (`web/`, sem etapa de build) está publicado na **HostGator** em `https://sentinela.bernardofm.dev/` e consome por HTTPS/CORS a API `.NET 10` publicada no **Render** (`https://sentinelarj.onrender.com`), conforme arranjo previamente alinhado com a organização do evento.

---

## Versão entregue

**Identificação da versão:** [PREENCHER_NO_COMMIT_FINAL: https://github.com/BernardoFM1/sentinelaRJ/tree/v1.0.0-entrega]

Esta é a versão exata registrada no primeiro e-mail de submissão, correspondente à aplicação publicada em `https://sentinela.bernardofm.dev/`, à API em produção (`https://sentinelarj.onrender.com`) e aos documentos do repositório. O repositório e todos os materiais permanecem acessíveis e inalterados de **21 a 25/12/2026**, inclusive.

---

## Funcionalidades e resultados

- **Ingestão automática e idempotente da base oficial do ISP-RJ:** na inicialização, a API importa `data/BaseMunicipioMensal.csv` (`ISO-8859-1`, delimitador `;`, 14.260 registros, 92 municípios, 62 colunas) para SQLite local sem nenhum dado pessoal.
- **Score de risco explicável por perfil (`0` a `100`):** classifica municípios em `BAIXO`, `MODERADO`, `ALTO` ou `CRITICO` combinando **60%** percentil estadual na janela recente, **25%** tendência/momentum em relação à janela anterior e **15%** anomalia histórica via Z-score (últimos 24 meses).
- **Avaliação de corredor multi-município (1 a 8 cidades):** calcula `scoreCorredor = round(0.60 * max + 0.40 * avg)` e destaca o `trechoMaisCritico`, fatores explicativos e canais oficiais da área.
- **Série temporal com detecção de anomalias:** devolve a evolução mensal por indicador e sinaliza picos atípicos (`Z-score >= 1,5`).
- **Sentinela de Comunicados com higienização automática (LGPD):** remove CPF, telefone, e-mail e placa veicular (`[CPF_REMOVIDO]`, `[TELEFONE_REMOVIDO]`, `[EMAIL_REMOVIDO]`, `[PLACA_REMOVIDA]`) antes das regras (`IEnumerable<IAlertRule>`) e nunca grava nem registra em log o texto enviado pelo usuário.
- **Bot de WhatsApp stateless (Evolution API v2):** aceita comandos `ajuda`, `risco <município> [perfil]`, `corredor <c1>, <c2> | <perfil>` e verificação automática de mensagens encaminhadas, com modo `dryRun=true` no painel web (Aba 3) e zero persistência de telefone, `remoteJid` ou `pushName`.
- **Erros explícitos (RFC 9457 / RFC 7807 `ProblemDetails`):** retorna `400 Bad Request` para filtros inválidos, `404 Not Found` para município inexistente e `503 Service Unavailable` em indisponibilidade de banco, nunca mascarando falha como "zero ocorrências".
- **Qualidade verificada:** **65 testes unitários automatizados** (`xUnit`) e **19 validações E2E** (`scripts/smoke-test.ps1`) aprovadas contra a API em produção.

### Principais endpoints (`/api/v1`)

| Método | Rota | Descrição |
| :---: | --- | --- |
| `GET` | `/api/v1/health` | Status da API, contagem da base ISP-RJ (`14.260` registros, `92` municípios) e período (`2014-01` a `2026-11`). |
| `GET` | `/api/v1/municipios?regiao=Baixada&busca=caxias` | Lista os 92 municípios do RJ com filtro por região e busca sem acento. |
| `GET` | `/api/v1/risco/municipio?municipio=Duque+de+Caxias&perfil=entregador_moto&meses=6` | Score explicável (`0–100`) por município, perfil e janela (`3..24` meses). |
| `POST` | `/api/v1/risco/corredor` | Avaliação consolidada de corredor (1 a 8 municípios), destacando `trechoMaisCritico`. |
| `GET` | `/api/v1/indicadores/tendencia?municipio=Nova+Iguaçu&indicador=estelionato&meses=12` | Série histórica mensal com `zScore` e flag `anomalia` (`Z-score >= 1,5`). |
| `POST` | `/api/v1/comunicados/verificar` | Higienização de PII (LGPD), triagem determinística anti-golpe/boato e cruzamento com dados do ISP-RJ. |
| `GET` | `/api/v1/whatsapp/status` | Status seguro da integração WhatsApp / Evolution API v2 (sem segredos). |
| `POST` | `/api/v1/whatsapp/webhook` | Webhook Evolution API v2 (`messages.upsert`), com suporte a `?dryRun=true` e zero persistência de PII. |

---

## Tecnologias utilizadas

- **Backend:** C# / ASP.NET Core Minimal APIs (`.NET 10 LTS`), arquitetura DDD + SOLID em 4 camadas (`Domain`, `Application`, `Infrastructure`, `Api`), SQLite, OpenAPI/Swagger e RFC 9457 / 7807 `ProblemDetails`.
- **Testes e validação:** xUnit (`tests/SentinelaRj.UnitTests` com **65 testes unitários** de domínio e aplicação) + script E2E (`scripts/smoke-test.ps1` com **19 validações** automatizadas).
- **Frontend:** HTML5, CSS3 e JavaScript ES6 puro (`web/index.html`, `web/styles.css`, `web/app.js`), sem frameworks pesados nem etapa de build, publicado na **HostGator** (`https://sentinela.bernardofm.dev/`).
- **Empacotamento, nuvem e mensageria:** Docker multi-stage (`mcr.microsoft.com/dotnet/sdk:10.0` e `aspnet:10.0`) publicado no **Render** + Docker Compose opcional para **Evolution API v2** (`docker-compose.whatsapp.yml`).
- **Apoio no desenvolvimento:** ferramentas de IA utilizadas como apoio de engenharia, revisão documental e análise exploratória dos dados públicos do ISP-RJ, com validação humana, testes automatizados e auditoria em produção.

---

## Percurso para avaliação (para Jurados)

O painel publicado em **https://sentinela.bernardofm.dev/** já está conectado à API real em **https://sentinelarj.onrender.com** e permite validar toda a solução em menos de 3 minutos:

1. **Confirmar a base pública real do ISP-RJ:** acesse `https://sentinelarj.onrender.com/api/v1/health` (ou o Swagger em `https://sentinelarj.onrender.com/swagger`) e confirme `14.260` registros carregados, `92` municípios e período `2014-01` a `2026-11`. *(Nota de transparência: `out/2026` e `nov/2026` constam na base oficial do ISP-RJ como `fase 2`, consolidado sem errata, sujeitos a eventuais ajustes oficiais.)*
2. **Aba 1 — Risco de Cidade e Corredor (dados públicos reais):** em `https://sentinela.bernardofm.dev/`, clique na rota pronta **"Nova Iguaçu / Duque de Caxias / Rio de Janeiro"** para ver o score explicável, o trecho mais crítico, os indicadores que puxaram o risco e a série histórica do ISP-RJ. Alterne o perfil para **Carga e Comércio Local** para comparar o peso de roubo de carga/comércio.
3. **Aba 2 — Sentinela de Comunicados (exemplos 100% fictícios sinalizados):** clique nos 3 botões de exemplo pronto (`[Exemplo fictício]` — comunicado oficial, boato na Baixada e golpe com `bit.ly` + CPF fictício `123.456.789-01` + telefone fictício `(21) 99876-5432`). Observe o mascaramento automático `[CPF_REMOVIDO]` / `[TELEFONE_REMOVIDO]`, os sinais disparados e o cruzamento automático com os indicadores reais do ISP-RJ para Duque de Caxias.
4. **Aba 3 — Bot WhatsApp (simulação real na API):** clique em `risco Duque de Caxias moto` e em `[Exemplo fictício] Golpe com CPF` para testar o webhook `POST /api/v1/whatsapp/webhook?dryRun=true` rodando no mesmo motor `.NET 10`, com remoção automática de PII e resposta formatada para WhatsApp.
5. **Validar erros explícitos (RFC 9457 / 7807):** no Swagger ou navegador, consulte `GET /api/v1/risco/municipio?municipio=Atlantis&perfil=entregador_moto` (`404 ProblemDetails`) e `perfil=invalido` (`400 ProblemDetails`).

> **Separação transparente de dados:** toda a camada de risco, corredores e tendências usa **dados públicos reais agregados do ISP-RJ** (sem dados pessoais). Os exemplos prontos das Abas 2 e 3 são **100% fictícios/sintéticos**, criados apenas para demonstrar as regras anti-golpe e a higienização LGPD, sem representar pessoas ou eventos reais.

---

## Como executar e testar localmente

### Pré-requisitos
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (LTS)
- Python 3 (opcional, apenas para servir `web/` localmente)
- Docker Desktop (opcional, apenas para rodar via container ou conectar WhatsApp real local via Evolution API v2)

### 1. Compilar e rodar os 65 testes unitários
```bash
dotnet build SentinelaRj.sln
dotnet test SentinelaRj.sln
```

### 2. Executar a API localmente
```bash
dotnet run --project src/SentinelaRj.Api --urls http://localhost:5080
```
Na primeira execução, a API cria `data/sentinela.db` automaticamente e importa as **14.260 linhas** oficiais de `data/BaseMunicipioMensal.csv`.
- Swagger/OpenAPI: `http://localhost:5080/swagger`
- Health Check: `http://localhost:5080/api/v1/health`

### 3. Executar as 19 validações E2E (`smoke-test.ps1`)
```powershell
.\scripts\smoke-test.ps1 -BaseUrl "http://localhost:5080"
```

### 4. Abrir o frontend localmente
```bash
python -m http.server 5500 --directory web
```
Acesse `http://localhost:5500`. Como o painel aponta por padrão para a API em produção (`https://sentinelarj.onrender.com`), clique em **Configurar API** no topo caso queira testar contra `http://localhost:5080`.

### 5. Executar via Docker (e opção WhatsApp real local via Evolution API v2)
```bash
# Somente API em container
docker build -t sentinela-rj-api .
docker run -p 8080:8080 \
  -e SENTINELA_ALLOWED_ORIGINS="https://sentinela.bernardofm.dev,http://localhost:5500" \
  sentinela-rj-api

# Opcional: API + Evolution API v2 local (sem salvar histórico de mensagens ou contatos)
docker compose -f docker-compose.yml -f docker-compose.whatsapp.yml up -d
.\scripts\setup-evolution.ps1
```

---

## Configuração e variáveis de ambiente

O projeto **não exige chaves de API nem credenciais reais** para rodar o painel web, a API de risco e o verificador de comunicados. As variáveis estão documentadas em [.env.example](.env.example) e [src/SentinelaRj.Api/appsettings.Example.json](src/SentinelaRj.Api/appsettings.Example.json):

| Variável | Obrigatória | Finalidade | Exemplo seguro |
| --- | :---: | --- | --- |
| `ASPNETCORE_ENVIRONMENT` | Não | Ambiente de execução da API | `Production` |
| `ASPNETCORE_URLS` | Não | Porta/endereço HTTP local (em cloud, `PORT` também é suportada) | `http://+:8080` |
| `SENTINELA_DB_PATH` | Não | Caminho do arquivo SQLite gerado na inicialização | `data/sentinela.db` |
| `SENTINELA_CSV_PATH` | Não | Caminho da base oficial do ISP-RJ | `data/BaseMunicipioMensal.csv` |
| `SENTINELA_ALLOWED_ORIGINS` | Sim (produção) | Origens HTTPS liberadas no CORS (separadas por vírgula) | `https://sentinela.bernardofm.dev,http://localhost:5500` |
| `EVOLUTION_ENABLED` | Não | Ativa envio real para WhatsApp via Evolution API v2 (padrão `false`) | `false` |
| `EVOLUTION_BASE_URL` | Não | URL da instância Evolution API v2 (quando habilitada) | `http://localhost:8081` |
| `EVOLUTION_API_KEY` | Não | Chave da sua própria instância Evolution API v2 (manter vazia no repo) | *(vazio)* |
| `EVOLUTION_INSTANCE` | Não | Nome da instância na Evolution API v2 | `sentinela` |
| `EVOLUTION_WEBHOOK_SECRET` | Não | Segredo opcional para autenticar chamadas ao webhook | *(vazio)* |
| `EVOLUTION_ALLOW_GROUPS` | Não | Permite ou ignora grupos do WhatsApp (padrão seguro `false`) | `false` |

Nenhuma senha, token ou credencial real está presente no repositório.

---

## Organização do projeto

```text
README.md
.env.example
Dockerfile
docker-compose.yml
docker-compose.whatsapp.yml
SentinelaRj.sln
data/
  BaseMunicipioMensal.csv        # Dataset público oficial do ISP-RJ (sem dados pessoais)
docs/
  perguntas-projeto.md           # 4 respostas obrigatórias, pitch e bibliografia (B1–B9)
  PRD.md                         # Documento de requisitos do produto
  SPEC.md                        # Especificação técnica e arquitetural (DDD + SOLID)
  GUIA-IMPLEMENTACAO-AGENTE.md   # Guia de arquitetura e padrões da solução
scripts/
  smoke-test.ps1                 # 19 validações automatizadas E2E
  setup-evolution.ps1            # Provisionamento local opcional da Evolution API v2
src/
  SentinelaRj.Domain/            # Núcleo puro (scoring, Z-score, PiiScrubber, IAlertRule, WhatsApp parser)
  SentinelaRj.Application/       # Casos de uso (Handlers), DTOs e composição
  SentinelaRj.Infrastructure/    # SQLite, importador CSV ISP-RJ, catálogo oficial e gateway Evolution API v2
  SentinelaRj.Api/               # Minimal APIs (.NET 10), Swagger, CORS e RFC 9457/7807 ProblemDetails
tests/
  SentinelaRj.UnitTests/         # 65 testes unitários xUnit (Domain e Application)
web/
  index.html                     # Painel estático de 3 abas publicado na HostGator
  styles.css
  app.js
```

---

## Documentação complementar

Consulte o documento de [entendimento do projeto](docs/perguntas-projeto.md), com as respostas às quatro perguntas obrigatórias (motivação, impacto social, funcionamento e pitch), além da bibliografia completa (`B1` a `B9`) com as fontes oficiais que fundamentam as informações apresentadas.

---

## Limitações e próximos passos

- **Recorte municipal e mensal no MVP:** a versão atual utiliza a série oficial municipal do ISP-RJ (`BaseMunicipioMensal.csv`), sem granularidade em tempo real nem por rua/bairro (não substitui aplicativos de trânsito ou alertas instantâneos de tiroteio). O próximo passo é incorporar a base por CISP/delegacia (`BaseDPEvolucaoMensalCisp.csv`).
- **Meses recentes em consolidação parcial (`fase 2`):** `out/2026` e `nov/2026` constam na base oficial do ISP-RJ como `fase 2` (consolidado sem errata), sujeitos a eventuais ajustes oficiais na atualização da série.
- **Volume absoluto no score v1:** o percentil estadual atual reflete o volume absoluto de ocorrências do município; a evolução planejada inclui alternância para taxa proporcional por 100 mil habitantes usando estimativas populacionais oficiais do IBGE 2026 (Tabela SIDRA 6579).
- **Verificador focado em texto:** mensagens somente de áudio ou imagem sem texto recebem aviso explícito de suporte apenas a texto; boatos bem redigidos sem links ou padrões suspeitos continuam exigindo confirmação nos canais oficiais indicados.
- **Integração WhatsApp:** a Evolution API v2 atende à validação do MVP sem custo de licenciamento; em produção em escala, o adaptador desacoplado (`IWhatsAppGateway`) permite migração direta para a API oficial da Meta (WhatsApp Business Cloud API).
- **Delegacia Online PCERJ:** os canais oficiais direcionam para [delegaciaonline.pcivil.rj.gov.br](https://delegaciaonline.pcivil.rj.gov.br/), com a ressalva de que roubo e furto de veículos exigem registro presencial em delegacia física.
