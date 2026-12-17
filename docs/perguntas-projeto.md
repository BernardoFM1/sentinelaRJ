# Perguntas do Projeto — Sentinela RJ

> **Evento:** Hackathon de Natal — Papo de Dev RJ (2026)  
> **Tema:** Segurança Pública  
> **Projeto:** Sentinela RJ — Inteligência de Risco Urbano (ISP-RJ) e Sentinela de Comunicados  
> **Repositório:** https://github.com/BernardoFM1/sentinelaRJ

---

## 1. Pitch / Resumo Executivo (sem jargão técnico)

Quem trabalha nas ruas do Rio de Janeiro e da Baixada Fluminense — entregadores, motoristas de aplicativo, comerciantes e moradores — enfrenta dois problemas todos os dias: primeiro, não sabe de forma clara qual trecho do seu trajeto exige mais atenção para o tipo de risco que realmente sofre; segundo, recebe o tempo todo mensagens alarmantes e links suspeitos no WhatsApp que espalham pânico ou aplicam golpes financeiros.

O **Sentinela RJ** resolve essas duas dores em uma plataforma aberta simples e explicável:
1. **Risco de Cidade e Corredor:** antes de sair, a pessoa escolhe seu perfil (moto/entrega, motorista de app, carga/comércio ou pedestre) e as cidades do caminho. Usando dados oficiais do Instituto de Segurança Pública do RJ (`ISP-RJ`, 2014–2026) [B1], o sistema calcula uma nota de `0` a `100`, aponta o trecho mais crítico, explica quais crimes puxaram o risco e entrega os canais oficiais daquela área.
2. **Sentinela de Comunicados:** ao receber um alerta duvidoso no WhatsApp, a pessoa cola o texto e descobre na hora se há link oficial, sinal de boato/pânico ou indício de golpe/phishing, já cruzado com a realidade oficial da cidade citada — removendo automaticamente qualquer CPF, telefone, e-mail ou placa antes de analisar, sem guardar nenhum dado pessoal [B3].

---

## 2. Qual problema real o projeto resolve e por que ele é urgente?

1. **Dados públicos existem, mas não chegam traduzidos para a decisão cotidiana:** O ISP-RJ disponibiliza mensalmente dados confiáveis dos 92 municípios do estado (`BaseMunicipioMensal.csv`, 62 colunas em `ISO-8859-1`) [B1], mas esse formato é voltado a pesquisadores e gestores, não a um entregador que faz rota entre Nova Iguaçu, Duque de Caxias e a Capital.
2. **Avanço histórico dos golpes digitais (estelionato) combinado à desinformação urbana:** Segundo balanços oficiais do ISP-RJ divulgados ao longo de 2026, o estelionato tornou-se um dos maiores vetores criminais do estado, superando os furtos no acumulado anual [B2]. Paralelamente, correntes falsas sobre "arrastões" e "toques de recolher" em grupos locais geram desinformação diária e levam cidadãos a clicar em links encurtados maliciosos ou realizar transferências Pix fraudulentas.

---

## 3. Quem é o público-alvo?

- **Trabalhadores de rua e logística urbana:** entregadores/motoboys e motoristas de aplicativo que cruzam diariamente corredores da Baixada Fluminense (Nova Iguaçu, Duque de Caxias, Belford Roxo, São João de Meriti, Nilópolis) rumo à Capital e Grande Niterói.
- **Comerciantes locais e moradores:** pessoas expostas a roubo a comércio, roubo de carga, estelionato e correntes de pânico em grupos de bairro.
- **Desenvolvedores, cooperativas e organizações cívicas:** equipes que precisam integrar indicadores oficiais do ISP-RJ via API REST documentada (OpenAPI/Swagger) sem reimplementar pipelines de limpeza de CSV.

---

## 4. Como funciona a solução técnica e qual é o diferencial competitivo?

Diferente de ferramentas focadas exclusivamente em tiroteios em tempo real ou no bloqueio pós-roubo de celulares, o **Sentinela RJ** atua de forma **preventiva e explicável** sobre todo o espectro patrimonial e informacional, em dois contextos bem delimitados:

- **Backend ASP.NET Core (.NET 10 LTS) com DDD e SOLID:**
  - `SentinelaRj.Domain`: núcleo puro sem dependências externas, implementando *Strategy Pattern* (`IRiskWeightStrategy` — princípio OCP) para os 4 perfis operacionais, `AnomalyDetector` (cálculo de Z-score), `RiskScoringService` (60% percentil estadual + 25% tendência recente + 15% anomalia Z-score), `PiiScrubber` (higienização LGPD) e motor de regras `IEnumerable<IAlertRule>` (OCP) no `AlertVerificationService`.
  - `SentinelaRj.Application`: casos de uso com `Result<T>` tipado, cruzamento automático entre o verificador de comunicados e os indicadores do ISP-RJ para cidades mencionadas.
  - `SentinelaRj.Infrastructure`: SQLite local com importação automática e idempotente dos 14.260 registros oficiais do ISP-RJ (`ISO-8859-1`, delimitador `;`) e catálogo de canais oficiais verificados (Delegacia Online PCERJ [B4], Disque Denúncia RJ [B5], PMERJ 190, ISP-RJ [B1], Defesa Civil RJ e Banco Central MED [B6]).
  - `SentinelaRj.Api`: Minimal APIs, OpenAPI/Swagger em `/swagger`, CORS configurável e tratamento explícito de erros com RFC 7807 `ProblemDetails` [B7] (`400`, `404`, `503` nunca mascarados como "zero ocorrências").
- **Frontend Estático Leve (`web/`):** HTML5 + CSS3 + JavaScript ES6 puro, pronto para upload direto na HostGator (Plano P), com cenários prontos da Baixada Fluminense e exemplos prontos no verificador de comunicados.

---

## 5. Como o projeto protege a privacidade e atende à LGPD?

- **Zero dados pessoais na base de dados:** o SQLite armazena exclusivamente estatísticas públicas agregadas por município e mês do ISP-RJ [B1].
- **Higienização automática antes do processamento (`PiiScrubber`):** todo texto submetido a `POST /api/v1/comunicados/verificar` tem CPF, telefone brasileiro, e-mail e placa veicular (antiga e Mercosul) substituídos por marcadores (`[CPF_REMOVIDO]`, `[TELEFONE_REMOVIDO]`, `[EMAIL_REMOVIDO]`, `[PLACA_REMOVIDA]`) antes de qualquer regra ou retorno [B3].
- **Stateless e sem logs de conteúdo pessoal:** mensagens enviadas para verificação nunca são gravadas em disco, banco de dados ou logs da aplicação.

---

## 6. Como o projeto escala para além do Hackathon?

- **API-first:** cooperativas de entregadores, aplicativos de rotas, sistemas de despacho logístico e portais municipais podem consumir os endpoints `/api/v1/risco/*` e `/api/v1/comunicados/verificar` diretamente.
- **Extensibilidade arquitetural (OCP/DIP):**
  - Novos perfis operacionais (ex.: `transporte_escolar`, `turista`) exigem apenas uma nova classe `IRiskWeightStrategy`.
  - Novas heurísticas de golpes (ex.: domínios falsos bancários ou novos padrões de engenharia social) exigem apenas uma nova classe `IAlertRule`.
  - A troca do adaptador de ingestão permite expandir facilmente da base municipal para delegacias/CISPs (`BaseDPEvolucaoMensalCisp.csv` do ISP-RJ) e para outros estados brasileiros via dados abertos do SINESP/MJSP.

---

## 7. Como verificar o impacto social gerado?

Propomos 3 indicadores objetivos de acompanhamento (todos agregados, sem rastreamento pessoal):
1. **Consultas de planejamento preventivo:** volume mensal de avaliações de corredores realizadas nos municípios da Baixada Fluminense e Região Metropolitana.
2. **Prevenção de golpes e boatos:** percentual de textos verificados classificados como `ALTO_RISCO_GOLPE_PHISHING` ou `INDICIO_DE_BOATO_PANICO` antes do compartilhamento em grupos.
3. **Direcionamento a canais oficiais:** taxa de acesso aos links oficiais exibidos nos resultados (Delegacia Online PCERJ [B4], Disque Denúncia [B5] e orientações do MED do Banco Central [B6]).

---

## 8. Limitações declaradas e próximos passos

- **Recorte municipal no MVP:** a versão 1 utiliza a série municipal oficial do ISP-RJ (`BaseMunicipioMensal.csv`); o próximo passo é incorporar a base por CISP/delegacia para granularidade por bairro.
- **Sem mapa colaborativo anônimo em tempo real:** decisão deliberada para evitar exposição de dados sensíveis e necessidade de moderação humana no MVP.
- **Análise determinística de comunicados:** o motor v1 prioriza transparência, explicabilidade e previsibilidade (regras auditáveis); versões futuras podem integrar listas dinâmicas oficiais de alertas da Defesa Civil e PCERJ.

---

## 9. Bibliografia

- **[B1]** Instituto de Segurança Pública do Estado do Rio de Janeiro (ISP-RJ). *ISPDados — Base de Dados Estatísticos de Segurança Pública por Município (`BaseMunicipioMensal.csv`, 2014–2026)*. Disponível em: https://www.ispdados.rj.gov.br/
- **[B2]** Instituto de Segurança Pública do Estado do Rio de Janeiro (ISP-RJ). *Séries Históricas e Balanços Mensais de Indicadores Criminais do Estado do Rio de Janeiro (Estelionato, Roubos e Furtos, 2026)*. Disponível em: https://www.ispdados.rj.gov.br/
- **[B3]** Brasil. *Lei nº 13.709, de 14 de agosto de 2018 — Lei Geral de Proteção de Dados Pessoais (LGPD)*. Disponível em: https://www.planalto.gov.br/ccivil_03/_ato2015-2018/2018/lei/l13709.htm
- **[B4]** Polícia Civil do Estado do Rio de Janeiro (PCERJ). *Delegacia Online — Registro Eletrônico de Ocorrências*. Disponível em: https://dedic.pcivil.rj.gov.br/
- **[B5]** Disque Denúncia Rio de Janeiro. *Canal Oficial de Denúncia Anônima (21) 2253-1177*. Disponível em: https://www.disquedenuncia.org.br/
- **[B6]** Banco Central do Brasil. *Mecanismo Especial de Devolução (MED) — Orientações em casos de fraude/golpe via Pix*. Disponível em: https://www.bcb.gov.br/meubc/faqs/p/o-que-e-e-como-funciona-o-mecanismo-especial-de-devolucao-med
- **[B7]** IETF — Nottingham, M.; Wilde, E. *RFC 7807 / RFC 9457: Problem Details for HTTP APIs*. Disponível em: https://datatracker.ietf.org/doc/html/rfc7807
