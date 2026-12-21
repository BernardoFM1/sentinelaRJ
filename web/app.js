// ============================================================================
// Configuração da API do Sentinela RJ
// Para produção na HostGator, altere DEFAULT_API_BASE_URL para a URL HTTPS da API .NET
// (ex.: "https://sentinela-rj-api.onrender.com" ou seu domínio MonsterASP.NET/Azure)
// ============================================================================
const DEFAULT_API_BASE_URL = "https://sentinelarj.onrender.com";
const STORAGE_KEY_API = "sentinela_rj_api_base_url";

let apiBaseUrl = (localStorage.getItem(STORAGE_KEY_API) || DEFAULT_API_BASE_URL).replace(/\/+$/, "");

const state = {
  municipalities: [],
  selectedCities: ["Nova Iguaçu", "Duque de Caxias", "Rio de Janeiro"],
  activeTrendCity: null
};

const RISK_PRESETS = {
  "entrega-baixada-capital": {
    perfil: "entregador_moto",
    meses: "6",
    cities: ["Nova Iguaçu", "Duque de Caxias", "Rio de Janeiro"]
  },
  "corredor-baixada": {
    perfil: "entregador_moto",
    meses: "6",
    cities: ["Belford Roxo", "São João de Meriti", "Nilópolis"]
  },
  "comercio-caxias": {
    perfil: "carga_comercio",
    meses: "6",
    cities: ["Duque de Caxias"]
  },
  "metropolitano-niteroi": {
    perfil: "motorista_app",
    meses: "6",
    cities: ["São Gonçalo", "Niterói", "Rio de Janeiro"]
  }
};

const ALERT_EXAMPLES = {
  oficial:
    "Nota oficial do ISP-RJ publicada em 16/12/2026: séries históricas municipais de segurança pública de Duque de Caxias e Nova Iguaçu atualizadas para consulta aberta em https://www.ispdados.rj.gov.br/",
  boato:
    "URGENTE REPASSEM!! Um amigo da polícia confirmou no grupo que vai ter toque de recolher e arrastão geral agora em Nova Iguaçu e Belford Roxo!! Não saiam de casa, avisem a família!!",
  golpe:
    "ALERTA URGENTE!! Arrastão agora em Duque de Caxias! Veja os bloqueios ao vivo em http://bit.ly/alerta-rj e faça um Pix da taxa de cadastro informando seu CPF 123.456.789-01 ou telefone (21) 99876-5432."
};

const WA_EXAMPLES = {
  ajuda: "ajuda",
  risco: "risco Duque de Caxias moto",
  golpe:
    "URGENTE REPASSEM!! Arrastão agora em Duque de Caxias, veja em http://bit.ly/alerta-rj e informe seu CPF 123.456.789-01 via Pix para liberar o acesso."
};

// Elements
const els = {
  statusPill: document.getElementById("api-status-pill"),
  statusText: document.getElementById("api-status-text"),
  swaggerLink: document.getElementById("swagger-link"),
  toggleApiConfig: document.getElementById("toggle-api-config"),
  apiConfigBar: document.getElementById("api-config-bar"),
  apiUrlInput: document.getElementById("api-url-input"),
  saveApiUrl: document.getElementById("save-api-url"),
  resetApiUrl: document.getElementById("reset-api-url"),
  metaPeriod: document.getElementById("meta-period"),
  metaRecords: document.getElementById("meta-records"),

  tabs: document.querySelectorAll(".tab-btn"),
  panelRisco: document.getElementById("panel-risco"),
  panelComunicados: document.getElementById("panel-comunicados"),
  panelWhatsapp: document.getElementById("panel-whatsapp"),

  profileSelect: document.getElementById("profile-select"),
  windowSelect: document.getElementById("window-select"),
  municipalitySearch: document.getElementById("municipality-search"),
  municipalityDatalist: document.getElementById("municipality-datalist"),
  addMunicipalityBtn: document.getElementById("add-municipality-btn"),
  selectedCities: document.getElementById("selected-cities"),
  evaluateRiskBtn: document.getElementById("evaluate-risk-btn"),
  riskError: document.getElementById("risk-error"),
  riskEmpty: document.getElementById("risk-empty"),
  riskLoading: document.getElementById("risk-loading"),
  riskLoadingText: document.getElementById("risk-loading-text"),
  riskOutput: document.getElementById("risk-output"),

  trendSection: document.getElementById("trend-section"),
  trendSubtitle: document.getElementById("trend-subtitle"),
  trendIndicatorSelect: document.getElementById("trend-indicator-select"),
  trendChart: document.getElementById("trend-chart"),
  trendFootnote: document.getElementById("trend-footnote"),

  alertTextarea: document.getElementById("alert-textarea"),
  charCounter: document.getElementById("char-counter"),
  clearAlertBtn: document.getElementById("clear-alert-btn"),
  verifyAlertBtn: document.getElementById("verify-alert-btn"),
  alertError: document.getElementById("alert-error"),
  alertEmpty: document.getElementById("alert-empty"),
  alertLoading: document.getElementById("alert-loading"),
  alertLoadingText: document.getElementById("alert-loading-text"),
  alertOutput: document.getElementById("alert-output"),

  waMessageInput: document.getElementById("wa-message-input"),
  waSendBtn: document.getElementById("wa-send-btn"),
  waClearBtn: document.getElementById("wa-clear-btn"),
  waError: document.getElementById("wa-error"),
  waChatMessages: document.getElementById("wa-chat-messages"),
  waChatEmpty: document.getElementById("wa-chat-empty"),
  waLoading: document.getElementById("wa-loading")
};

function escapeHtml(value) {
  return String(value ?? "")
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&#39;");
}

function formatNumber(n) {
  return new Intl.NumberFormat("pt-BR").format(n ?? 0);
}

function updateApiLinks() {
  els.swaggerLink.href = `${apiBaseUrl}/swagger`;
  els.apiUrlInput.value = apiBaseUrl;
}

const RETRY_DELAYS_MS = [2500, 4500, 7000];
const REQUEST_TIMEOUT_MS = 18000;
const PROVISIONAL_MONTHS = ["2026-10", "2026-11"];

function sleep(ms) {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

function includesProvisionalPeriod(periodText) {
  if (!periodText) return false;
  return PROVISIONAL_MONTHS.some((m) => String(periodText).includes(m));
}

function renderProvisionalNotice(periodText) {
  if (!includesProvisionalPeriod(periodText)) return "";
  return `
    <div class="provisional-notice" role="note">
      <strong>Nota de consolidação (ISP-RJ fase 2):</strong> os meses de <strong>out/2026</strong> e <strong>nov/2026</strong>
      constam na base oficial como dados provisórios (consolidado sem errata) e ainda podem sofrer atualização pelo ISP-RJ.
    </div>
  `;
}

async function apiFetch(path, options = {}, { onRetry } = {}) {
  const url = `${apiBaseUrl}${path}`;
  const maxAttempts = RETRY_DELAYS_MS.length + 1;
  let lastError = null;

  for (let attempt = 1; attempt <= maxAttempts; attempt++) {
    const controller = new AbortController();
    const timeoutId = setTimeout(() => controller.abort(), REQUEST_TIMEOUT_MS);
    let response;

    try {
      response = await fetch(url, {
        ...options,
        signal: controller.signal,
        headers: {
          "Content-Type": "application/json",
          ...(options.headers || {})
        }
      });
    } catch {
      clearTimeout(timeoutId);
      lastError = {
        isNetworkError: true,
        title: "API indisponível no momento",
        detail:
          `Não foi possível conectar a ${apiBaseUrl}. Verifique se a API .NET está em execução ou ajuste o endereço em "Configurar API". Esta indisponibilidade não indica ausência de ocorrências.`
      };

      if (attempt < maxAttempts) {
        if (typeof onRetry === "function") {
          onRetry(attempt + 1, maxAttempts);
        }
        await sleep(RETRY_DELAYS_MS[attempt - 1]);
        continue;
      }

      throw lastError;
    }

    clearTimeout(timeoutId);

    const isTransientGateway = response.status === 502 || response.status === 503 || response.status === 504;
    if (isTransientGateway && attempt < maxAttempts) {
      if (typeof onRetry === "function") {
        onRetry(attempt + 1, maxAttempts);
      }
      await sleep(RETRY_DELAYS_MS[attempt - 1]);
      continue;
    }

    let data = null;
    try {
      data = await response.json();
    } catch {
      data = null;
    }

    if (!response.ok) {
      throw {
        status: response.status,
        title: data?.title || `Erro HTTP ${response.status}`,
        detail:
          data?.detail ||
          "A API retornou um erro ao processar a requisição. Este erro não significa ausência de ocorrências."
      };
    }

    return data;
  }

  throw lastError;
}

async function checkHealthAndLoadMunicipalities() {
  els.statusPill.className = "status-pill status-loading";
  els.statusText.textContent = "Verificando API...";

  try {
    const health = await apiFetch(
      "/api/v1/health",
      { method: "GET" },
      {
        onRetry: (nextAttempt, maxAttempts) => {
          els.statusText.textContent = `Acordando servidor... (${nextAttempt}/${maxAttempts})`;
        }
      }
    );
    els.statusPill.className = "status-pill status-ok";
    els.statusText.textContent = `API online (${health.totalMunicipios} municípios)`;
    els.metaPeriod.textContent =
      health.periodoInicial && health.periodoFinal
        ? `${health.periodoInicial} a ${health.periodoFinal}${includesProvisionalPeriod(health.periodoFinal) ? " (out-nov/26 fase 2)" : ""}`
        : "Base carregada";
    els.metaRecords.textContent = formatNumber(health.totalRegistrosIsp);

    const munis = await apiFetch("/api/v1/municipios", { method: "GET" });
    state.municipalities = munis.municipios || [];
    els.municipalityDatalist.innerHTML = state.municipalities
      .map((m) => `<option value="${escapeHtml(m.nome)}">${escapeHtml(m.regiao)}</option>`)
      .join("");
  } catch (err) {
    els.statusPill.className = "status-pill status-error";
    els.statusText.textContent = "API indisponível";
    els.metaPeriod.textContent = "Indisponível";
    els.metaRecords.textContent = "—";
    showError(els.riskError, err);
  }
}

function showError(container, err) {
  container.hidden = false;
  container.innerHTML = `
    <strong>${escapeHtml(err.title || "Erro ao consultar a API")}</strong>
    <div>${escapeHtml(err.detail || "Falha inesperada de comunicação.")}</div>
  `;
}

function clearError(container) {
  container.hidden = true;
  container.innerHTML = "";
}

function renderSelectedCities() {
  if (state.selectedCities.length === 0) {
    els.selectedCities.innerHTML = `<span class="field-hint">Nenhum município selecionado.</span>`;
    return;
  }

  els.selectedCities.innerHTML = state.selectedCities
    .map(
      (city, idx) => `
      <span class="city-chip">
        <span>${idx + 1}. ${escapeHtml(city)}</span>
        <button type="button" data-remove-city="${idx}" aria-label="Remover ${escapeHtml(city)}">&times;</button>
      </span>
    `
    )
    .join("");
}

function addCityFromInput() {
  const raw = els.municipalitySearch.value.trim();
  if (!raw) return;

  if (state.selectedCities.length >= 8) {
    showError(els.riskError, {
      title: "Limite de corredor atingido",
      detail: "O corredor suporta no máximo 8 municípios por consulta."
    });
    return;
  }

  clearError(els.riskError);
  state.selectedCities.push(raw);
  els.municipalitySearch.value = "";
  renderSelectedCities();
}

function renderChannels(channels) {
  if (!channels || channels.length === 0) return "";
  return `
    <div class="channels-grid">
      ${channels
        .map(
          (ch) => `
        <div class="channel-item">
          <strong>${escapeHtml(ch.nome)}</strong>
          <span class="channel-meta">${escapeHtml(ch.tipo)}${ch.contato ? ` — ${escapeHtml(ch.contato)}` : ""}</span>
          ${ch.descricao ? `<span class="channel-desc">${escapeHtml(ch.descricao)}</span>` : ""}
          ${
            ch.url
              ? `<a href="${escapeHtml(ch.url)}" target="_blank" rel="noopener noreferrer">${escapeHtml(ch.url)}</a>`
              : ""
          }
        </div>
      `
        )
        .join("")}
    </div>
  `;
}

function renderSingleMunicipality(data) {
  const trendSign = data.componentes.tendenciaPercentual > 0 ? "+" : "";
  els.riskOutput.innerHTML = `
    <article class="result-card">
      <div class="score-header">
        <div class="score-title">
          <h2>${escapeHtml(data.municipio)}</h2>
          <p class="score-meta">${escapeHtml(data.regiao)} | Perfil: ${escapeHtml(data.perfilDescricao)} | Período: ${escapeHtml(data.periodoAnalisado)}</p>
        </div>
        <div class="score-readout">
          <span class="score-number">${escapeHtml(data.score)}<span class="score-max">/100</span></span>
          <span class="badge level-${escapeHtml(data.nivel)}">${escapeHtml(data.nivel)}</span>
        </div>
      </div>

      <div class="score-bar-track" aria-hidden="true">
        <div class="score-bar-fill fill-${escapeHtml(data.nivel)}" style="width: ${Math.min(100, Math.max(0, data.score))}%"></div>
      </div>

      <div class="metrics-grid">
        <div class="metric-box">
          <span class="metric-label">Percentil estadual (60%)</span>
          <span class="metric-value">${escapeHtml(data.componentes.percentilEstadual)}%</span>
        </div>
        <div class="metric-box">
          <span class="metric-label">Tendência recente (25%)</span>
          <span class="metric-value">${trendSign}${escapeHtml(data.componentes.tendenciaPercentual)}%</span>
        </div>
        <div class="metric-box">
          <span class="metric-label">Anomalia Z-score (15%)</span>
          <span class="metric-value">${escapeHtml(data.componentes.zScoreUltimoMes)}</span>
        </div>
        <div class="metric-box">
          <span class="metric-label">Estelionato (${data.janelaMeses}m)</span>
          <span class="metric-value">${formatNumber(data.principaisIndicadores.estelionato)}</span>
        </div>
        <div class="metric-box">
          <span class="metric-label">Roubo de celular (${data.janelaMeses}m)</span>
          <span class="metric-value">${formatNumber(data.principaisIndicadores.rouboCelular)}</span>
        </div>
        <div class="metric-box">
          <span class="metric-label">Roubo de veículo (${data.janelaMeses}m)</span>
          <span class="metric-value">${formatNumber(data.principaisIndicadores.rouboVeiculo)}</span>
        </div>
      </div>

      <div class="section-block">
        <h3>Por que este score foi calculado assim</h3>
        <ul class="plain-list">
          ${(data.fatores || []).map((f) => `<li>${escapeHtml(f)}</li>`).join("")}
        </ul>
      </div>

      <div class="section-block">
        <h3>Orientações preventivas para o perfil</h3>
        <ul class="plain-list">
          ${(data.orientacoesPreventivas || []).map((o) => `<li>${escapeHtml(o)}</li>`).join("")}
        </ul>
      </div>

      <div class="section-block">
        <h3>Canais oficiais no RJ</h3>
        ${renderChannels(data.canaisOficiais)}
      </div>

      ${renderProvisionalNotice(data.periodoAnalisado)}
      <p class="field-hint">${escapeHtml(data.fonteDados)}</p>
    </article>
  `;

  state.activeTrendCity = data.municipio;
  loadTrend(data.municipio, els.trendIndicatorSelect.value);
}

function renderCorridor(data) {
  els.riskOutput.innerHTML = `
    <article class="result-card">
      <div class="score-header">
        <div class="score-title">
          <h2>Corredor avaliado (${data.trechos.length} municípios)</h2>
          <p class="score-meta">Trecho mais crítico: <strong>${escapeHtml(data.trechoMaisCritico)}</strong> | Janela: ${data.janelaMeses} meses</p>
        </div>
        <div class="score-readout">
          <span class="score-number">${escapeHtml(data.scoreCorredor)}<span class="score-max">/100</span></span>
          <span class="badge level-${escapeHtml(data.nivelCorredor)}">${escapeHtml(data.nivelCorredor)}</span>
        </div>
      </div>

      <div class="score-bar-track" aria-hidden="true">
        <div class="score-bar-fill fill-${escapeHtml(data.nivelCorredor)}" style="width: ${Math.min(100, Math.max(0, data.scoreCorredor))}%"></div>
      </div>

      <div class="corridor-strip">
        ${data.trechos
          .map((t, idx) => {
            const isCrit = t.municipio === data.trechoMaisCritico;
            return `
            <div class="segment-row ${isCrit ? "is-critical" : ""}">
              <div>
                <span class="segment-name">${idx + 1}. ${escapeHtml(t.municipio)} ${isCrit ? "(Trecho mais crítico)" : ""}</span>
                <span class="segment-region">
                  ${escapeHtml(t.regiao)} | Percentil ${t.componentes.percentilEstadual}% | Roubo celular: ${formatNumber(t.principaisIndicadores.rouboCelular)} | Roubo veículo: ${formatNumber(t.principaisIndicadores.rouboVeiculo)} | Estelionato: ${formatNumber(t.principaisIndicadores.estelionato)}
                </span>
              </div>
              <span class="segment-score">${t.score}</span>
              <span class="badge level-${escapeHtml(t.nivel)}">${escapeHtml(t.nivel)}</span>
            </div>
          `;
          })
          .join("")}
      </div>

      <div class="section-block">
        <h3>Recomendações operacionais do corredor</h3>
        <ul class="plain-list">
          ${(data.recomendacoes || []).map((r) => `<li>${escapeHtml(r)}</li>`).join("")}
        </ul>
      </div>

      <div class="section-block">
        <h3>Canais oficiais no RJ</h3>
        ${renderChannels(data.canaisOficiais)}
      </div>

      ${renderProvisionalNotice(data.trechos?.[0]?.periodoAnalisado)}
      <p class="field-hint">${escapeHtml(data.fonteDados)}</p>
    </article>
  `;

  state.activeTrendCity = data.trechoMaisCritico;
  loadTrend(data.trechoMaisCritico, els.trendIndicatorSelect.value);
}

async function loadTrend(city, indicator) {
  if (!city) return;
  try {
    const data = await apiFetch(
      `/api/v1/indicadores/tendencia?municipio=${encodeURIComponent(city)}&indicador=${encodeURIComponent(indicator)}&meses=12`,
      { method: "GET" }
    );

    const maxVal = Math.max(1, ...data.serie.map((s) => s.valor));
    els.trendSection.hidden = false;
    els.trendSubtitle.textContent = `${data.municipio} — ${data.indicadorDescricao} (últimos ${data.janelaMeses} meses | Total: ${formatNumber(data.totalNoPeriodo)})`;
    els.trendChart.innerHTML = data.serie
      .map((point) => {
        const pct = Math.max(6, Math.round((point.valor / maxVal) * 100));
        return `
          <div class="trend-col" title="${escapeHtml(point.periodo)}: ${point.valor} ocorrências (Z-score ${point.zScore})">
            <span class="trend-val">${formatNumber(point.valor)}</span>
            <div class="trend-bar-wrap">
              <div class="trend-bar ${point.anomalia ? "is-anomaly" : ""}" style="height: ${pct}%"></div>
            </div>
            <span class="trend-label">${escapeHtml(point.periodo.slice(2))}</span>
          </div>
        `;
      })
      .join("");

    els.trendFootnote.textContent =
      data.mesesComAnomalia > 0
        ? `Barras em vermelho indicam anomalia estatística (Z-score >= 1,5). ${data.mesesComAnomalia} mês(es) anômalo(s) detectado(s).`
        : "Nenhuma anomalia estatística (Z-score >= 1,5) detectada nos últimos 12 meses para este indicador.";
  } catch {
    els.trendSection.hidden = true;
  }
}

async function evaluateRisk() {
  clearError(els.riskError);

  if (state.selectedCities.length === 0) {
    showError(els.riskError, {
      title: "Informe ao menos um município",
      detail: "Adicione 1 município para avaliação individual ou de 2 a 8 municípios para avaliar um corredor."
    });
    return;
  }

  const perfil = els.profileSelect.value;
  const meses = Number(els.windowSelect.value);

  els.riskEmpty.hidden = true;
  els.riskOutput.hidden = true;
  els.trendSection.hidden = true;
  els.riskLoadingText.textContent = "Consultando estatísticas oficiais do ISP-RJ...";
  els.riskLoading.hidden = false;
  els.evaluateRiskBtn.disabled = true;

  const retryNotice = {
    onRetry: (nextAttempt, maxAttempts) => {
      els.riskLoadingText.textContent =
        `Acordando servidor na nuvem... tentativa ${nextAttempt}/${maxAttempts} (pode levar alguns segundos na primeira consulta).`;
    }
  };

  try {
    if (state.selectedCities.length === 1) {
      const city = state.selectedCities[0];
      const data = await apiFetch(
        `/api/v1/risco/municipio?municipio=${encodeURIComponent(city)}&perfil=${encodeURIComponent(perfil)}&meses=${meses}`,
        { method: "GET" },
        retryNotice
      );
      renderSingleMunicipality(data);
    } else {
      const data = await apiFetch("/api/v1/risco/corredor", {
        method: "POST",
        body: JSON.stringify({
          municipios: state.selectedCities,
          perfil,
          meses
        })
      }, retryNotice);
      renderCorridor(data);
    }

    els.riskOutput.hidden = false;
  } catch (err) {
    showError(els.riskError, err);
    els.riskEmpty.hidden = false;
  } finally {
    els.riskLoading.hidden = true;
    els.evaluateRiskBtn.disabled = false;
  }
}

function getVerdictLabel(code) {
  const labels = {
    FONTE_OFICIAL_IDENTIFICADA: "Fonte oficial identificada",
    INDICIO_DE_BOATO_PANICO: "Indício de boato / pânico",
    ALTO_RISCO_GOLPE_PHISHING: "Alto risco de golpe / phishing",
    NAO_VERIFICADO_CONFIRMAR_OFICIAL: "Não verificado — confirmar em canal oficial"
  };
  return labels[code] || code;
}

function renderAlertResult(data) {
  const piiBanner = data.piiRemovido
    ? `<div class="pii-notice"><strong>Proteção LGPD acionada:</strong> dados pessoais detectados (${escapeHtml((data.tiposPiiRemovidos || []).join(", "))}) foram mascarados automaticamente antes da análise e não são armazenados.</div>`
    : `<div class="pii-notice"><strong>Privacidade garantida:</strong> nenhum dado pessoal identificável foi detectado; o texto é analisado em memória e não é salvo.</div>`;

  const signalsHtml =
    data.sinais && data.sinais.length > 0
      ? `<div class="signals-list">
          ${data.sinais
            .map(
              (s) => `
            <div class="signal-item sev-${escapeHtml(s.severidade)}">
              <div class="signal-head">
                <span>${escapeHtml(s.codigo)}</span>
                <span>Severidade: ${escapeHtml(s.severidade)}</span>
              </div>
              <div>${escapeHtml(s.descricao)}</div>
            </div>
          `
            )
            .join("")}
        </div>`
      : `<p class="muted-text">Nenhum sinal forte de golpe, pânico ou fonte oficial foi detectado. Confirme sempre nos órgãos oficiais abaixo.</p>`;

  const regionalHtml = data.contextoRegionalIsp
    ? `
      <div class="section-block">
        <h3>Contexto oficial ISP-RJ para município citado</h3>
        <div class="metrics-grid">
          <div class="metric-box">
            <span class="metric-label">Município citado</span>
            <span class="metric-value">${escapeHtml(data.contextoRegionalIsp.municipio)}</span>
          </div>
          <div class="metric-box">
            <span class="metric-label">Nível geral (${escapeHtml(data.contextoRegionalIsp.periodo)})</span>
            <span class="metric-value">${escapeHtml(data.contextoRegionalIsp.nivelGeral)} (${data.contextoRegionalIsp.score}/100)</span>
          </div>
          <div class="metric-box">
            <span class="metric-label">Estelionato (6 meses)</span>
            <span class="metric-value">${formatNumber(data.contextoRegionalIsp.estelionatoNoPeriodo)}</span>
          </div>
          <div class="metric-box">
            <span class="metric-label">Roubo celular (6 meses)</span>
            <span class="metric-value">${formatNumber(data.contextoRegionalIsp.rouboCelularNoPeriodo)}</span>
          </div>
        </div>
      </div>
    `
    : "";

  els.alertOutput.innerHTML = `
    <article class="result-card">
      <div class="score-header">
        <div class="score-title">
          <h2>${escapeHtml(getVerdictLabel(data.veredito))}</h2>
          <p class="score-meta">Código do veredito: ${escapeHtml(data.veredito)}</p>
        </div>
        <div class="score-readout">
          <span class="score-number">${escapeHtml(data.confiabilidade)}<span class="score-max">/100</span></span>
          <span class="badge verdict-${escapeHtml(data.veredito)}">Confiabilidade</span>
        </div>
      </div>

      <div class="score-bar-track" aria-hidden="true">
        <div class="score-bar-fill fill-${escapeHtml(data.veredito)}" style="width: ${Math.min(100, Math.max(0, data.confiabilidade))}%"></div>
      </div>

      ${piiBanner}

      <div class="section-block">
        <h3>Texto higienizado analisado</h3>
        <div class="sanitized-box">${escapeHtml(data.textoHigienizado)}</div>
      </div>

      <div class="section-block">
        <h3>Sinais determinísticos detectados</h3>
        ${signalsHtml}
      </div>

      ${regionalHtml}

      <div class="section-block">
        <h3>Canais oficiais para confirmação</h3>
        ${renderChannels(data.canaisOficiaisConfirmacao)}
      </div>
    </article>
  `;
}

async function verifyAlert() {
  clearError(els.alertError);
  const texto = els.alertTextarea.value.trim();

  if (!texto) {
    showError(els.alertError, {
      title: "Texto obrigatório",
      detail: "Cole o comunicado que deseja auditar ou clique em um dos 3 exemplos prontos."
    });
    return;
  }

  els.alertEmpty.hidden = true;
  els.alertOutput.hidden = true;
  els.alertLoadingText.textContent = "Higienizando dados pessoais e avaliando sinais determinísticos...";
  els.alertLoading.hidden = false;
  els.verifyAlertBtn.disabled = true;

  try {
    const data = await apiFetch(
      "/api/v1/comunicados/verificar",
      {
        method: "POST",
        body: JSON.stringify({ texto })
      },
      {
        onRetry: (nextAttempt, maxAttempts) => {
          els.alertLoadingText.textContent =
            `Acordando servidor na nuvem... tentativa ${nextAttempt}/${maxAttempts} (pode levar alguns segundos na primeira consulta).`;
        }
      }
    );
    renderAlertResult(data);
    els.alertOutput.hidden = false;
  } catch (err) {
    showError(els.alertError, err);
    els.alertEmpty.hidden = false;
  } finally {
    els.alertLoading.hidden = true;
    els.verifyAlertBtn.disabled = false;
  }
}

// WhatsApp Evolution API v2 Simulator (dryRun=true)
function formatWhatsAppText(raw) {
  const safe = escapeHtml(raw ?? "");
  return safe
    .replace(/\*([^*\n]+)\*/g, "<strong>$1</strong>")
    .replace(/_([^_\n]+)_/g, "<em>$1</em>")
    .replace(/\n/g, "<br>");
}

function appendWaBubble({ sender, text, piiRemoved, piiTypes, command, mode }) {
  if (els.waChatEmpty) {
    els.waChatEmpty.hidden = true;
  }

  const wrapper = document.createElement("div");
  wrapper.className = `wa-bubble wa-bubble-${sender}`;

  const badges = [];
  if (sender === "bot" && command) {
    badges.push(`<span class="wa-meta-tag">comando: ${escapeHtml(command)}</span>`);
  }
  if (sender === "bot" && mode) {
    badges.push(`<span class="wa-meta-tag">entrega: ${escapeHtml(mode)}</span>`);
  }
  if (piiRemoved) {
    const typesText = (piiTypes || []).length > 0 ? piiTypes.join(", ") : "PII";
    badges.push(`<span class="wa-pii-badge">LGPD: PII removido (${escapeHtml(typesText)})</span>`);
  }

  const badgesHtml = badges.length > 0 ? `<div class="wa-bubble-badges">${badges.join("")}</div>` : "";
  const bodyHtml = sender === "bot" ? formatWhatsAppText(text) : escapeHtml(text).replace(/\n/g, "<br>");

  wrapper.innerHTML = `
    <div class="wa-bubble-body">${bodyHtml}</div>
    ${badgesHtml}
  `;

  els.waChatMessages.appendChild(wrapper);
  els.waChatMessages.scrollTop = els.waChatMessages.scrollHeight;
}

async function sendWhatsAppSimulated(overrideText = null) {
  clearError(els.waError);
  const messageText = (overrideText !== null ? overrideText : els.waMessageInput.value).trim();

  if (!messageText) {
    showError(els.waError, {
      title: "Mensagem obrigatória",
      detail: "Digite um comando (ex.: ajuda, risco Duque de Caxias moto) ou clique em um dos 3 atalhos rápidos."
    });
    return;
  }

  els.waMessageInput.value = "";
  els.waSendBtn.disabled = true;
  els.waLoading.hidden = false;

  const payload = {
    event: "messages.upsert",
    instance: "sentinela",
    data: {
      key: {
        remoteJid: "5521999990000@s.whatsapp.net",
        fromMe: false,
        id: `WEB-SIM-${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
      },
      message: {
        conversation: messageText
      }
    }
  };

  try {
    const data = await apiFetch("/api/v1/whatsapp/webhook?dryRun=true", {
      method: "POST",
      body: JSON.stringify(payload)
    });

    const displayedUserText = data.textoHigienizado || messageText;
    appendWaBubble({
      sender: "user",
      text: displayedUserText,
      piiRemoved: data.piiRemovido,
      piiTypes: data.tiposPiiRemovidos
    });

    appendWaBubble({
      sender: "bot",
      text: data.respostaFormatada || data.motivo || "Mensagem processada.",
      piiRemoved: data.piiRemovido,
      piiTypes: data.tiposPiiRemovidos,
      command: data.comando,
      mode: data.modoEntrega
    });
  } catch (err) {
    showError(els.waError, err);
  } finally {
    els.waLoading.hidden = true;
    els.waSendBtn.disabled = false;
  }
}

// Event bindings
els.tabs.forEach((tab) => {
  tab.addEventListener("click", () => {
    els.tabs.forEach((t) => {
      const active = t === tab;
      t.classList.toggle("is-active", active);
      t.setAttribute("aria-selected", String(active));
    });
    els.panelRisco.hidden = tab.id !== "tab-risco";
    els.panelComunicados.hidden = tab.id !== "tab-comunicados";
    if (els.panelWhatsapp) {
      els.panelWhatsapp.hidden = tab.id !== "tab-whatsapp";
    }
  });
});

els.toggleApiConfig.addEventListener("click", () => {
  const expanded = els.toggleApiConfig.getAttribute("aria-expanded") === "true";
  els.toggleApiConfig.setAttribute("aria-expanded", String(!expanded));
  els.apiConfigBar.hidden = expanded;
});

els.saveApiUrl.addEventListener("click", () => {
  const nextUrl = els.apiUrlInput.value.trim().replace(/\/+$/, "");
  if (!nextUrl) return;
  apiBaseUrl = nextUrl;
  localStorage.setItem(STORAGE_KEY_API, apiBaseUrl);
  updateApiLinks();
  clearError(els.riskError);
  clearError(els.alertError);
  if (els.waError) clearError(els.waError);
  checkHealthAndLoadMunicipalities();
});

els.resetApiUrl.addEventListener("click", () => {
  localStorage.removeItem(STORAGE_KEY_API);
  apiBaseUrl = DEFAULT_API_BASE_URL;
  updateApiLinks();
  clearError(els.riskError);
  clearError(els.alertError);
  if (els.waError) clearError(els.waError);
  checkHealthAndLoadMunicipalities();
});

els.addMunicipalityBtn.addEventListener("click", addCityFromInput);
els.municipalitySearch.addEventListener("keydown", (e) => {
  if (e.key === "Enter") {
    e.preventDefault();
    addCityFromInput();
  }
});

els.selectedCities.addEventListener("click", (e) => {
  const btn = e.target.closest("button[data-remove-city]");
  if (!btn) return;
  const idx = Number(btn.getAttribute("data-remove-city"));
  state.selectedCities.splice(idx, 1);
  renderSelectedCities();
});

document.querySelectorAll("[data-preset]").forEach((btn) => {
  btn.addEventListener("click", () => {
    const preset = RISK_PRESETS[btn.getAttribute("data-preset")];
    if (!preset) return;
    els.profileSelect.value = preset.perfil;
    els.windowSelect.value = preset.meses;
    state.selectedCities = [...preset.cities];
    renderSelectedCities();
    evaluateRisk();
  });
});

els.evaluateRiskBtn.addEventListener("click", evaluateRisk);

els.trendIndicatorSelect.addEventListener("change", () => {
  if (state.activeTrendCity) {
    loadTrend(state.activeTrendCity, els.trendIndicatorSelect.value);
  }
});

document.querySelectorAll("[data-alert-example]").forEach((btn) => {
  btn.addEventListener("click", () => {
    const key = btn.getAttribute("data-alert-example");
    els.alertTextarea.value = ALERT_EXAMPLES[key] || "";
    els.charCounter.textContent = `${els.alertTextarea.value.length} / 4000 caracteres`;
    verifyAlert();
  });
});

els.alertTextarea.addEventListener("input", () => {
  els.charCounter.textContent = `${els.alertTextarea.value.length} / 4000 caracteres`;
});

els.clearAlertBtn.addEventListener("click", () => {
  els.alertTextarea.value = "";
  els.charCounter.textContent = "0 / 4000 caracteres";
  clearError(els.alertError);
});

els.verifyAlertBtn.addEventListener("click", verifyAlert);

document.querySelectorAll("[data-wa-example]").forEach((btn) => {
  btn.addEventListener("click", () => {
    const key = btn.getAttribute("data-wa-example");
    const text = WA_EXAMPLES[key];
    if (text) {
      sendWhatsAppSimulated(text);
    }
  });
});

els.waSendBtn?.addEventListener("click", () => sendWhatsAppSimulated());
els.waMessageInput?.addEventListener("keydown", (e) => {
  if (e.key === "Enter" && !e.shiftKey) {
    e.preventDefault();
    sendWhatsAppSimulated();
  }
});

els.waClearBtn?.addEventListener("click", () => {
  clearError(els.waError);
  els.waChatMessages.innerHTML = "";
  if (els.waChatEmpty) {
    els.waChatEmpty.hidden = false;
    els.waChatMessages.appendChild(els.waChatEmpty);
  }
});

// Boot
updateApiLinks();
renderSelectedCities();
checkHealthAndLoadMunicipalities();
