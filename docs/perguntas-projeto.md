# Entendimento do projeto — Sentinela RJ

[← Apresentação do projeto](../README.md)

## 1. O que motivou você a fazer esse projeto?

**Resposta:**

Quem vive e trabalha nas ruas do Estado do Rio de Janeiro, especialmente entre a **Baixada Fluminense** e a **Capital**, convive diariamente com duas barreiras práticas de segurança pública que as ferramentas atuais não resolvem juntas:

1. **Dados oficiais existem, mas não servem à decisão de quem vai sair de casa:** o Instituto de Segurança Pública do Rio de Janeiro (ISP-RJ) publica mensalmente estatísticas confiáveis de todos os 92 municípios do estado [B1], mas em planilhas brutas (`BaseMunicipioMensal.csv`, 62 colunas em `ISO-8859-1`) pensadas para pesquisadores [B2]. Um entregador de moto, um motorista de aplicativo ou um comerciante que cruza Nova Iguaçu, Duque de Caxias e a Capital não consegue consultar rapidamente qual trecho do caminho tem maior risco para o seu tipo de exposição. Na própria base oficial do ISP-RJ (jan a nov/2026), apenas **14 dos 92 municípios** (Capital e Baixada Fluminense) concentraram **89,7% de todos os roubos (70.510)**, **93,8% dos roubos de celular (17.739)**, **87,8% dos roubos de carga (2.085)** e **87,5% dos roubos de veículo (18.090)** [B1]. Cruzando a base com a estimativa populacional do IBGE 2026 [B3], **6 das 7 maiores taxas de roubo por 100 mil habitantes do estado estão na Baixada Fluminense**, lideradas por São João de Meriti (**780,9/100 mil**), acima da própria Capital (**751,9/100 mil**) [B1][B3].
2. **Explosão dos golpes (estelionato) somada a boatos de WhatsApp:** segundo os registros oficiais do ISP-RJ entre janeiro e novembro de 2026 (334 dias), o estado contabilizou **156.947 ocorrências de estelionato** (cerca de **470 golpes por dia**, ou **1 a cada 3 minutos**), superando pela primeira vez na série municipal `2014–2026` o **total de furtos (156.857)** e atingindo quase o dobro de todos os roubos somados (**78.621**) [B1]. Frente a jan a nov/2014 (32.131), os estelionatos cresceram **388% (quase 5 vezes)**, e **14,8%** frente a jan a nov/2025 (136.712) [B1]. Enquanto isso, correntes alarmistas com links encurtados e pedidos de Pix circulam diariamente em grupos de WhatsApp sem uma forma simples de checagem que respeite a privacidade do cidadão.

A motivação do **Sentinela RJ** foi juntar prevenção territorial, triagem anti-golpe/anti-boato e acesso direto pelo canal que a população já usa (painel web leve sem cadastro + API pronta para WhatsApp) em uma única ferramenta gratuita, explicável e aberta, **sem coletar nenhum dado pessoal** [B8].

---

## 2. Qual o impacto social do seu projeto?

**Resposta:**

### Quem é afetado e quem usa a solução

- **Entregadores de moto e motoristas de aplicativo:** profissionais que circulam diariamente por corredores de alta exposição. Na base oficial de jan a nov/2026, só a **Baixada Fluminense** (13 municípios) reuniu **35,8% dos roubos de carga (851)** e **30,3% dos roubos de veículo (6.273)** do estado, com Duque de Caxias em 2º lugar estadual em ambos os indicadores [B1]. O corredor pronto **Nova Iguaçu, Duque de Caxias e Rio de Janeiro** (3 de 92 municípios) concentrou sozinho **78,3% de todos os roubos do RJ (61.535)** [B1].
- **Comerciantes locais e moradores de todo o estado:** além do roubo físico na Região Metropolitana, o estelionato tem alcance estadual. Entre jan e nov/2026, o **Interior (75 municípios)** registrou **25,9% dos golpes (40.580)** e a **Grande Niterói** outros **9,5% (14.959)**, totalizando **35,4%** fora de Capital e Baixada [B1].
- **Desenvolvedores, cooperativas e entidades cívicas:** podem consumir a API REST documentada sem precisar limpar arquivos CSV em `ISO-8859-1` nem manter infraestrutura própria de ingestão.

### O que muda na prática para essas pessoas

- **Antes de sair:** a pessoa escolhe seu perfil operacional (`entregador_moto`, `motorista_app`, `carga_comercio` ou `cidadao_pedestre`) e até 8 municípios do trajeto e recebe uma nota explicável (`0` a `100`), o trecho mais crítico, os indicadores que puxaram o risco e os canais oficiais da região.
- **Ao receber uma mensagem suspeita:** cola o texto no **Sentinela de Comunicados** (ou encaminha para o **Bot WhatsApp** rodando sobre a mesma API), recebe triagem imediata de sinais de golpe/phishing ou boato já cruzada com os dados oficiais do município citado, tem qualquer CPF, telefone, e-mail ou placa mascarado automaticamente antes da análise [B8] e é direcionada para os canais oficiais verificados (Delegacia Online e portal da PCERJ [B4], PMERJ 190 e Defesa Civil RJ 199 [B5], Disque Denúncia [B6] e orientações do MED do Banco Central [B7]).

### Como o projeto pode crescer (escalabilidade)

- **Consumo por API aberta e múltiplos canais:** cooperativas de entregadores, aplicativos de rotas, comércios, portais municipais e bots de WhatsApp podem integrar diretamente os endpoints `/api/v1/risco/*`, `/api/v1/comunicados/verificar` e `/api/v1/whatsapp/webhook` sem refazer o motor.
- **Arquitetura extensível (DDD + SOLID):** novos perfis operacionais (ex.: transporte escolar, turista) exigem apenas uma nova estratégia (`IRiskWeightStrategy`); novas heurísticas de golpes exigem apenas uma nova classe `IAlertRule`; o adaptador de WhatsApp (`IWhatsAppGateway`) permite migrar da Evolution API v2 (validação de MVP) para a API oficial da Meta sem tocar no domínio; e a camada de ingestão pode incorporar a base por delegacia/CISP do ISP-RJ (`BaseDPEvolucaoMensalCisp.csv`) [B2] ou dados abertos de outros estados via SINESP/MJSP.

### Como verificar se o impacto está acontecendo

Propomos 3 indicadores objetivos e agregados (sem rastreamento individual, preservando a LGPD [B8]):

1. **Planejamento preventivo:** volume mensal de consultas de risco por município e corredor, com acompanhamento específico da Baixada Fluminense e Região Metropolitana.
2. **Triagem antes do compartilhamento:** percentual de mensagens verificadas que recebem alerta de golpe/phishing (`ALTO_RISCO_GOLPE_PHISHING`) ou boato (`INDICIO_DE_BOATO_PANICO`) antes de serem repassadas em grupos.
3. **Encaminhamento a fontes oficiais:** taxa de cliques nos canais oficiais verificados exibidos no resultado (Delegacia Online PCERJ [B4], Disque Denúncia [B6] e MED do Banco Central [B7]).

---

## 3. Como o seu projeto funciona?

**Resposta:**

### Percurso principal (do início ao fim)

1. **Ingestão automática (backend):** ao subir, a API em `.NET 10 LTS` (`https://sentinelarj.onrender.com`) lê o arquivo oficial `data/BaseMunicipioMensal.csv` do ISP-RJ (`ISO-8859-1`, delimitador `;`) [B1] e carrega os **14.260 registros agregados** (92 municípios, jan/2014 a nov/2026) em um banco SQLite local de forma idempotente.
2. **Consulta de Risco de Cidade e Corredor (Aba 1):** no painel publicado na HostGator (`https://sentinela.bernardofm.dev/`), o usuário escolhe de 1 a 8 municípios, seu perfil operacional e a janela (3 a 24 meses). A API calcula o score (`0` a `100`) combinando **60%** percentil estadual na janela recente, **25%** tendência/momentum frente à janela anterior e **15%** anomalia histórica via Z-score (24 meses), além do `scoreCorredor = round(0.60 * max + 0.40 * avg)` e da série mensal de tendências (`Z-score >= 1,5`).
3. **Verificação de Comunicados (Aba 2 — Anti-Boato e Anti-Golpe):** o usuário cola um texto (ou testa um dos 3 cenários fictícios prontos). O `PiiScrubber` substitui CPF, telefone, e-mail e placa veicular por marcadores (`[CPF_REMOVIDO]`, `[TELEFONE_REMOVIDO]`, `[EMAIL_REMOVIDO]`, `[PLACA_REMOVIDA]`) antes de qualquer regra ou retorno [B8]. O motor determinístico (`IEnumerable<IAlertRule>`) verifica domínios oficiais (`.rj.gov.br`, `.gov.br`, `disquedenuncia.org.br`), encurtadores (`bit.ly`, `tinyurl.com`), padrões de phishing/Pix, linguagem de pânico e ausência de órgão/data oficial, cruza com os indicadores reais do ISP-RJ para cidades mencionadas e devolve canais oficiais de confirmação [B4][B5][B6][B7]. Nenhum texto do usuário é salvo em banco ou log.
4. **Bot de WhatsApp (Aba 3 — mesmo motor via webhook):** recebe eventos no contrato `messages.upsert` da Evolution API v2 (`POST /api/v1/whatsapp/webhook`), interpreta comandos (`ajuda`, `risco`, `corredor` ou mensagem encaminhada para triagem anti-golpe), aplica o mesmo `PiiScrubber` e nunca persiste número, `remoteJid`, `pushName` ou histórico de conversas. Na aba 3 do site, o avaliador testa o fluxo completo em tempo real via `?dryRun=true`, sem precisar parear celular.

### Tecnologias e decisões técnicas

- **Backend em ASP.NET Core (.NET 10 LTS)** com arquitetura DDD + SOLID em 4 camadas (`Domain`, `Application`, `Infrastructure` e `Api`), **8 endpoints `/api/v1`**, documentação interativa Swagger/OpenAPI (`https://sentinelarj.onrender.com/swagger`), **65 testes unitários em xUnit**, **19 validações E2E** (`scripts/smoke-test.ps1`) e erros explícitos seguindo **RFC 9457 / RFC 7807 `ProblemDetails`** [B9] (`400`, `404` e `503` nunca mascarados como "zero ocorrências").
- **Frontend estático leve (`web/`)** em HTML5, CSS3 e JavaScript puro (3 arquivos, zero build), publicado na **HostGator** em `https://sentinela.bernardofm.dev/` e conectado por HTTPS com CORS restrito à API Docker publicada no **Render** (arranjo liberado pela organização do evento).

### Origem dos dados (reais vs. fictícios)

- **Dados públicos reais (sem dados pessoais):** toda a camada de risco, corredores e tendências usa exclusivamente a base municipal agregada oficial do ISP-RJ (`data/BaseMunicipioMensal.csv`, 14.260 registros, 92 municípios, jan/2014 a nov/2026) [B1].
- **Dados fictícios claramente identificados:** os botões de demonstração das abas **Sentinela de Comunicados** e **Bot WhatsApp** contêm mensagens e identificadores 100% sintéticos (como CPF fictício `123.456.789-01`, telefone `(21) 99876-5432` e link ilustrativo `http://bit.ly/alerta-rj`) criados apenas para demonstrar as regras e o mascaramento LGPD, sem representar pessoas ou ocorrências reais.

### O que já funciona e limitações atuais

- **Já funcionando em produção:** aplicação web publicada em `https://sentinela.bernardofm.dev/`, API .NET 10 no ar em `https://sentinelarj.onrender.com` (Swagger ativo), 8 endpoints `/api/v1`, ingestão real dos 14.260 registros do ISP-RJ, 65 testes unitários + 19 testes E2E aprovados, mascaramento automático de PII e simulador real do Bot WhatsApp (`dryRun=true`) + suporte local Docker para Evolution API v2.
- **Limitações declaradas (escopo honesto do MVP):**
  - Granularidade municipal e mensal (não opera em tempo real nem por rua/bairro; evolução prevista para base CISP/delegacia `BaseDPEvolucaoMensalCisp.csv` [B2]).
  - Meses mais recentes da base oficial (`out/2026` e `nov/2026`) constam no ISP-RJ como `fase 2` (consolidado sem errata), sujeitos a ajustes oficiais [B1][B2].
  - O percentil estadual do MVP considera volume absoluto de ocorrências; a normalização por 100 mil habitantes com estimativas populacionais do IBGE 2026 [B3] está mapeada como evolução direta.
  - O verificador de comunicados analisa apenas texto (áudios/imagens sem texto recebem aviso explícito) e não substitui checagem oficial para boatos bem redigidos sem links.
  - A Delegacia Online da PCERJ não registra roubo/furto de veículos (exige comparecimento à delegacia física) [B4].

---

## 4. Faça o pitch do seu projeto

**Resposta:**

- **Vídeo do pitch (até 1min30):** [PREENCHER: Link público/não listado do vídeo no YouTube, Google Drive ou Loom]

**Resumo executivo apresentado no pitch:**
- No Estado do Rio de Janeiro, entre janeiro e novembro de 2026, o estelionato atingiu **156.947 registros** (~470 golpes por dia, **1 a cada 3 minutos**, +388% frente a 2014), superando todos os furtos (**156.857**) pela primeira vez na série oficial do ISP-RJ [B1]. Ao mesmo tempo, apenas **3 municípios** (Rio de Janeiro, Duque de Caxias e Nova Iguaçu) concentraram **78,3% de todos os roubos do estado (61.535)**, e **6 das 7 maiores taxas de roubo por 100 mil habitantes** estão na Baixada Fluminense [B1][B3].
- O **Sentinela RJ** entrega em produção (`https://sentinela.bernardofm.dev/` + API aberta `https://sentinelarj.onrender.com/swagger`) uma resposta prática com **zero dados pessoais** [B8]: consulta explicável de risco por cidade e corredor usando **14.260 registros oficiais do ISP-RJ** [B1], verificador anti-golpe/anti-boato com higienização automática de CPF/telefone/e-mail/placa e o mesmo motor pronto para operar via **Bot de WhatsApp**.

---

## Bibliografia

### B1 — ISPDados: Base de Dados Estatísticos de Segurança Pública por Município (`BaseMunicipioMensal.csv`)

- **Autor ou instituição:** Instituto de Segurança Pública do Estado do Rio de Janeiro (ISP-RJ)
- **Publicação:** Série mensal jan/2014 a nov/2026 (atualização 2026; jan a set/2026 em `fase 3` e out a nov/2026 em `fase 2`)
- **Link ou identificação da fonte:** https://www.ispdados.rj.gov.br/ (arquivo oficial `BaseMunicipioMensal.csv` embarcado em `data/BaseMunicipioMensal.csv`)
- **Data de acesso:** 17/12/2026
- **Informação utilizada:** Estatísticas criminais agregadas dos 92 municípios do RJ (14.260 registros, 62 colunas), fundamentando os números de estelionato (156.947), furtos (156.857), roubos totais (78.621), roubos de veículo (20.678), carga (2.376) e celular (18.909) em jan a nov/2026, a concentração territorial na Capital e Baixada Fluminense, a distribuição estadual do estelionato e o cálculo do score de risco da API.
- **Onde foi utilizada:** Perguntas 1, 2, 3 e 4; `README.md`.

### B2 — Catálogo Dados Abertos RJ (Organização ISP) e Notas Metodológicas / Dicionário de Variáveis

- **Autor ou instituição:** Instituto de Segurança Pública do Estado do Rio de Janeiro (ISP-RJ) / Governo do Estado do RJ
- **Publicação:** Atualização contínua (consulta em 2026)
- **Link ou identificação da fonte:** https://www.dadosabertos.rj.gov.br/dataset/isp-estatisticas-de-seguranca-publica
- **Data de acesso:** 17/12/2026
- **Informação utilizada:** Definição das variáveis da série municipal, significado da coluna `fase` (`2` consolidado sem errata; `3` consolidado com errata) e existência da base complementar por delegacia/CISP (`BaseDPEvolucaoMensalCisp.csv`, em https://www.ispdados.rj.gov.br/Arquivos/BaseDPEvolucaoMensalCisp.csv) para escalabilidade futura.
- **Onde foi utilizada:** Perguntas 1, 2 e 3; `README.md`.

### B3 — Estimativas da População Residente por Município (Tabela SIDRA 6579, Variável 9324 — Ano 2026)

- **Autor ou instituição:** Instituto Brasileiro de Geografia e Estatística (IBGE)
- **Publicação:** 2026
- **Link ou identificação da fonte:** https://servicodados.ibge.gov.br/api/v3/agregados/6579/periodos/2026/variaveis/9324?localidades=N6[N3[33]]
- **Data de acesso:** 17/12/2026
- **Informação utilizada:** População residente estimada em 2026 dos 92 municípios do Estado do Rio de Janeiro, utilizada na auditoria metodológica de taxas por 100 mil habitantes (confirmando que 6 das 7 maiores taxas de roubo estão na Baixada Fluminense, lideradas por São João de Meriti com 780,9/100 mil acima da Capital com 751,9/100 mil).
- **Onde foi utilizada:** Perguntas 1, 3 e 4; `README.md`.

### B4 — Delegacia Online e Portal Institucional da Polícia Civil do Estado do Rio de Janeiro (PCERJ)

- **Autor ou instituição:** Secretaria de Estado de Polícia Civil do Rio de Janeiro (SEPOL / PCERJ)
- **Publicação:** Serviços oficiais vigentes em 2026
- **Link ou identificação da fonte:** https://delegaciaonline.pcivil.rj.gov.br/ e https://www.policiacivil.rj.gov.br/
- **Data de acesso:** 17/12/2026
- **Informação utilizada:** Endereço oficial ativo para registro eletrônico de ocorrências (incluindo estelionato e furto, com ressalva de que roubo e furto de veículos exigem atendimento presencial em delegacia física) e portal institucional de verificação.
- **Onde foi utilizada:** Perguntas 2 e 3; catálogo de canais oficiais da API (`OfficialChannelsCatalog.cs`).

### B5 — Portal da Polícia Militar do Estado do Rio de Janeiro (SEPM / PMERJ) e Defesa Civil RJ

- **Autor ou instituição:** Secretaria de Estado de Polícia Militar (SEPM) e Defesa Civil do Estado do Rio de Janeiro
- **Publicação:** Serviços oficiais vigentes em 2026
- **Link ou identificação da fonte:** https://portal.pmerj.rj.gov.br/ (emergência 190) e https://www.defesacivil.rj.gov.br/ (emergência 199)
- **Data de acesso:** 17/12/2026
- **Informação utilizada:** Canais oficiais de emergência e confirmação de alertas urbanos exibidos pelo Sentinela de Comunicados e pelo módulo de risco operacional.
- **Onde foi utilizada:** Perguntas 2 e 3; catálogo de canais oficiais da API.

### B6 — Disque Denúncia Rio de Janeiro

- **Autor ou instituição:** Instituto MovRio / Disque Denúncia RJ
- **Publicação:** Serviço oficial vigente em 2026
- **Link ou identificação da fonte:** https://www.disquedenuncia.org.br/ (Telefone: (21) 2253-1177)
- **Data de acesso:** 17/12/2026
- **Informação utilizada:** Canal oficial de denúncia anônima no Estado do RJ e domínio confiável reconhecido pela regra `OfficialDomainRule`.
- **Onde foi utilizada:** Perguntas 2 e 3; regras de verificação e catálogo de canais oficiais.

### B7 — Mecanismo Especial de Devolução (MED) — Orientações sobre Golpes via Pix

- **Autor ou instituição:** Banco Central do Brasil (BCB)
- **Publicação:** Perguntas frequentes vigentes em 2026
- **Link ou identificação da fonte:** https://www.bcb.gov.br/meubc/faqs/p/o-que-e-e-como-funciona-o-mecanismo-especial-de-devolucao-med
- **Data de acesso:** 17/12/2026
- **Informação utilizada:** Procedimento oficial de contestação em casos de fraude ou golpe financeiro envolvendo transferências Pix, exibido ao usuário quando o verificador detecta sinais de phishing/golpe.
- **Onde foi utilizada:** Perguntas 2 e 3; catálogo de canais oficiais da API.

### B8 — Lei Geral de Proteção de Dados Pessoais (LGPD — Lei nº 13.709/2018)

- **Autor ou instituição:** Presidência da República — Brasil
- **Publicação:** 14/08/2018 (legislação vigente em 2026)
- **Link ou identificação da fonte:** https://www.planalto.gov.br/ccivil_03/_ato2015-2018/2018/lei/l13709.htm
- **Data de acesso:** 17/12/2026
- **Informação utilizada:** Princípios de minimização de dados e privacidade desde a concepção (*privacy by design*) que fundamentam a arquitetura sem armazenamento de texto do usuário e a higienização automática de PII (`PiiScrubber`).
- **Onde foi utilizada:** Perguntas 1, 2, 3 e 4; `README.md`.

### B9 — RFC 9457 (atualização da RFC 7807): Problem Details for HTTP APIs

- **Autor ou instituição:** Internet Engineering Task Force (IETF) — M. Nottingham, E. Wilde, S. Dalal
- **Publicação:** Julho de 2023 (RFC 9457, atualizando RFC 7807 de março de 2016)
- **Link ou identificação da fonte:** https://datatracker.ietf.org/doc/html/rfc9457
- **Data de acesso:** 17/12/2026
- **Informação utilizada:** Padrão de respostas estruturadas de erro HTTP (`ProblemDetails`) usado na API para diferenciar explicitamente filtros inválidos (`400`), município inexistente (`404`) e indisponibilidade (`503`), evitando mascarar falhas como ausência de ocorrências.
- **Onde foi utilizada:** Pergunta 3; `README.md`.
