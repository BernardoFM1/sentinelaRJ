# PRD — Sentinela RJ (Product Requirements Document)

> **Projeto:** Sentinela RJ — API de Inteligência de Risco Urbano e Verificação de Comunicados de Segurança Pública  
> **Evento:** Hackathon de Natal — Papo de Dev RJ (2026)  
> **Tema:** Segurança Pública  
> **Prazo de Entrega:** 21/12/2026 (Horário de Brasília)  
> **Stack Principal:** Backend em ASP.NET Core (.NET 10 LTS) + SQLite (`https://sentinelarj.onrender.com`) | Frontend leve em HTML/CSS/JS hospedado na HostGator (`https://sentinela.bernardofm.dev/`) | Integração WhatsApp via Evolution API v2  
> **Repositório GitHub:** https://github.com/BernardoFM1/sentinelaRJ

---

## 1. Visão Geral do Produto

### 1.1 Resumo Executivo (sem jargão técnico)
O **Sentinela RJ** é uma plataforma aberta de segurança pública voltada para moradores e trabalhadores do Estado do Rio de Janeiro — com atenção especial à **Baixada Fluminense** e Região Metropolitana. Ele combina duas capacidades em uma única API:
1. **Alerta de Risco por Cidade e Corredor:** antes de sair, o usuário informa por quais municípios vai passar e qual é o seu perfil (a pé, moto/entrega, motorista de aplicativo ou comércio/carga) e recebe um índice claro e explicável de risco baseado em dados oficiais do **ISP-RJ**, destacando o trecho mais crítico, os crimes em alta e os canais oficiais daquela área.
2. **Sentinela de Comunicados (Anti-Boato e Anti-Golpe):** quando recebe uma mensagem alarmante ou link suspeito no WhatsApp, o usuário cola o texto e o sistema analisa instantaneamente se há link oficial ou suspeito, sinais de boato/pânico ou golpe, cruza automaticamente com o cenário oficial do ISP-RJ da cidade mencionada e entrega os canais oficiais para confirmação — **sem coletar ou armazenar nenhum dado pessoal**.

### 1.2 Problema
Quem vive e trabalha no Rio de Janeiro e na Baixada Fluminense enfrenta dois problemas simultâneos que não são resolvidos pelas ferramentas atuais:
1. **Dados oficiais inacessíveis no dia a dia:** O ISP-RJ publica dados mensais confiáveis de todos os 92 municípios do estado (2014–2026), mas em arquivos CSV brutos (`ISO-8859-1`, 62 colunas) voltados a pesquisadores. Trabalhadores de rua (motoboys, motoristas de app, entregadores, comerciantes) e cidadãos comuns não têm uma forma simples e adaptada ao seu perfil de entender o risco real de um trajeto.
2. **Explosão de golpes e pânico por boatos:** Segundo dados oficiais do ISP-RJ divulgados em dezembro de 2026, **pela primeira vez em 23 anos o estelionato superou os furtos no estado** (quase 157 mil ocorrências entre jan–nov/2026, cerca de 1 golpe a cada 3 minutos). Ao mesmo tempo, boatos de WhatsApp sem fonte oficial alimentam o pânico urbano diariamente na Baixada Fluminense e na capital.

### 1.3 Diferencial Competitivo (Análise de Mercado)
| Solução Existente | Foco Atual | Lacuna Coberta pelo Sentinela RJ |
| --- | --- | --- |
| Fogo Cruzado / OTT | Tiroteios em tempo real | Não cobre crimes patrimoniais, perfis operacionais ou golpes |
| Celular Seguro (BR/RJ) | Bloqueio pós-roubo de IMEI | Atua apenas após o roubo de celular |
| Rede Mulher (PMERJ) | Emergência de violência doméstica | Recorte específico de socorro |
| ISPGeo / ISPDados | Planilhas CSV e painéis técnicos | Sem API REST pública, sem score por perfil/corredor e sem checagem de comunicados |

---

## 2. Alinhamento com os Critérios de Avaliação do Hackathon

| Critério | Peso | Como o Sentinela RJ atende |
| --- | :---: | --- |
| **Criatividade** | **30%** | Une duas frentes inéditas: motor de risco operacional explicável por corredor/perfil (dados ISP-RJ) + verificador determinístico de boatos/phishing com higienização automática de PII. |
| **Impacto Social** | **25%** | Público e dores claros (trabalhadores de rua, comerciantes e moradores da Baixada/RJ), entrega acionável e métricas claras de verificação de benefício. |
| **Escalabilidade** | **20%** | Arquitetura orientada a API REST: qualquer app de entregas, cooperativa de motoristas, rede comunitária ou prefeitura pode integrar os endpoints e importar bases de outros estados (SINESP). |
| **Parte Técnica** | **15%** | Backend ASP.NET Core (.NET 10 LTS) estruturado com DDD + SOLID, SQLite com dados reais do ISP-RJ (2014–2026), OpenAPI/Swagger, `ProblemDetails` RFC 7807, testes unitários xUnit e frontend funcional publicado na HostGator. |
| **Documentação** | **10%** | Templates oficiais (`README.md`, `docs/perguntas-projeto.md` com pitch e bibliografia citada ao longo do texto) + `.env.example` + percurso guiado de avaliação. |

---

## 3. Personas e Públicos-Alvo

1. **Entregador / Motoboy (Baixada Fluminense ↔ Capital):** Faz rotas entre Nova Iguaçu, Duque de Caxias, São João de Meriti e Rio de Janeiro; precisa saber quais trechos têm maior exposição a roubo de veículo/celular e se um alerta de "arrastão" no grupo de WhatsApp é real.
2. **Motorista de Aplicativo / Comerciante Local:** Precisa avaliar tendências recentes (roubo de veículo, carga, comércio, estelionato) na sua região e orientar clientes/funcionários contra golpes digitais.
3. **Desenvolvedor / Organização Cívica / Prefeitura:** Precisa consumir uma API REST limpa, documentada e confiável sobre dados do ISP-RJ sem ter que tratar CSVs brutos em Latin-1 toda vez.

---

## 4. Requisitos Funcionais (MVP)

### Módulo A — Inteligência de Risco Operacional (`ISP-RJ`)
- **RF-01 — Ingestão de Dados Oficiais ISP-RJ:** Carregar o arquivo oficial `BaseMunicipioMensal.csv` (ISP-RJ, delimitador `;`, encoding `ISO-8859-1`, 92 municípios, 2014–nov/2026) para um banco SQLite local, sem armazenar dados pessoais.
- **RF-02 — Listagem de Municípios e Regiões:** Endpoint `GET /api/v1/municipios` com filtro opcional por região (ex.: `Baixada Fluminense`, `Capital`, `Grande Niterói`, etc.) e busca por nome.
- **RF-03 — Avaliação de Risco por Município e Perfil:** Endpoint `GET /api/v1/risco/municipio` recebendo `municipio`, `perfil` (`entregador_moto`, `motorista_app`, `carga_comercio`, `cidadao_pedestre`) e janela opcional (`meses`, padrão `6`), retornando:
  - Score explicável de `0` a `100` e classificação (`BAIXO`, `MODERADO`, `ALTO`, `CRITICO`);
  - Decomposição do cálculo (percentil estadual, tendência recente vs período anterior, anomalia Z-score);
  - Lista de fatores explicativos em português claro (ex.: quais crimes puxaram o risco);
  - Canais oficiais e orientação preventiva para o perfil.
- **RF-04 — Avaliação de Corredor (Trajeto Multi-Município):** Endpoint `POST /api/v1/risco/corredor` recebendo uma lista ordenada de 1 a 8 municípios + `perfil` + `meses`, retornando o risco individual de cada trecho, o **trecho mais crítico**, o score consolidado do corredor e recomendações operacionais.
- **RF-05 — Evolução Temporal e Anomalias:** Endpoint `GET /api/v1/indicadores/tendencia` permitindo consultar a série histórica mensal de um indicador (ex.: `estelionato`, `roubo_celular`, `roubo_veiculo`, `roubo_carga`, `roubo_transeunte`) por município e período, destacando meses com anomalia estatística (`Z-score >= 1.5`).

### Módulo B — Sentinela de Comunicados (Anti-Boato & Anti-Golpe)
- **RF-06 — Higienização Automática de PII (LGPD):** Antes de analisar qualquer texto enviado, mascarar automaticamente CPFs, telefones, e-mails e placas veiculares. Nunca persistir o texto original do usuário nem dados pessoais em banco ou logs.
- **RF-07 — Verificação Determinística de Comunicados:** Endpoint `POST /api/v1/comunicados/verificar` recebendo um texto de alerta/mensagem e retornando:
  - Classificação: `FONTE_OFICIAL_IDENTIFICADA`, `INDICIO_DE_BOATO_PANICO`, `ALTO_RISCO_GOLPE_PHISHING` ou `NAO_VERIFICADO_CONFIRMAR_OFICIAL`;
  - Score de confiabilidade (`0` a `100`) e lista detalhada de sinais detectados (URLs fora da whitelist `.gov.br`/`.rj.gov.br`, encurtadores, gatilhos de urgência/pânico, pedidos de Pix/código/dados, ausência de data ou órgão emissor);
  - **Cruzamento automático com Módulo A:** se o texto mencionar algum dos 92 municípios do RJ (incluindo cidades da Baixada Fluminense), anexar o resumo real do ISP-RJ daquela cidade;
  - Canais oficiais de confirmação (PCERJ, PMERJ, ISP-RJ, Disque Denúncia, Defesa Civil).

### Módulo C — Interface Web Leve (HostGator Plano P) e Canal WhatsApp
- **RF-08 — Painel Web Minimalista (HTML/CSS/JS):** Publicado em `https://sentinela.bernardofm.dev/` (HostGator Plano P com SSL), contendo:
  - Aba 1: Simulador de Risco por Município/Corredor (com botões de rotas prontas da Baixada Fluminense/RJ e série histórica ISP-RJ);
  - Aba 2: Verificador de Comunicados (com 3 exemplos fictícios prontos: comunicado oficial, boato de WhatsApp e tentativa de phishing);
  - Aba 3: Simulador do Bot WhatsApp conectado em tempo real ao webhook `POST /api/v1/whatsapp/webhook?dryRun=true` (compatível com Evolution API v2, com suporte local Docker e zero persistência de PII);
  - Exibição transparente de erros/indisponibilidade (nunca mostrar falha de API como "zero ocorrências");
  - Link direto para a documentação interativa OpenAPI/Swagger (`https://sentinelarj.onrender.com/swagger`).

---

## 5. Requisitos Não Funcionais & Regras do Hackathon

- **RNF-01 — Zero Dados Pessoais:** Proibido usar dados pessoais reais (mesmo públicos). A base ISP-RJ contém apenas estatísticas agregadas por município/mês; o verificador é stateless e higieniza PII antes do processamento.
- **RNF-02 — Tratamento Explícito de Erros e Vazios:** Distinguir claramente `400 Bad Request` (filtro inválido com explicação em RFC 7807 `ProblemDetails`), `404 Not Found` (município inexistente), `200 OK` com aviso de ausência de registros e `503 Service Unavailable` (falha de serviço).
- **RNF-03 — Reprodutibilidade e Zero Credenciais no Repo:** Incluir `.env.example` (ou `appsettings.Example.json`) sem segredos reais e instruções passo a passo para rodar localmente com `dotnet run` e `dotnet test`.
- **RNF-04 — Qualidade e Testabilidade:** Cobertura de testes unitários (`xUnit`) para as regras críticas de domínio (cálculo de score, Z-score, PII Scrubber, classificação de comunicados e validação de filtros).
- **RNF-05 — Deploy & Congelamento:** Frontend na HostGator (Plano P) + API ASP.NET Core em hospedagem .NET com HTTPS e CORS configurado. Versão congelada após o envio único por e-mail até 25/12/2026.

---

## 6. Fora do Escopo (Limitações Declaradas para Próximos Passos)
- Mapa colaborativo em tempo real alimentado por usuários (evita moderação humana complexa e dados sensíveis no MVP);
- Autenticação de usuários finais e perfis persistidos;
- Geocodificação rua a rua por GPS (o recorte oficial da v1 é municipal, com arquitetura preparada para expandir para `BaseDPEvolucaoMensalCisp.csv` por delegacia/CISP e outros estados via SINESP).

---

## 7. Como Verificar o Impacto Social (Indicadores Propostos)
- Número de consultas de risco de corredor realizadas por trabalhadores/moradores da Região Metropolitana e Baixada Fluminense;
- Percentual de links/mensagens suspeitas identificadas como phishing/boato antes do compartilhamento em grupos;
- Taxa de cliques nos canais oficiais de verificação e registro (Delegacia Online PCERJ, Disque Denúncia, MED/BC).
