param(
    [string]$BaseUrl = "http://localhost:5080"
)

$ErrorActionPreference = "Stop"
$BaseUrl = $BaseUrl.TrimEnd('/')
$passed = 0

function Assert-Condition {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) {
        throw "FALHA: $Message"
    }
    $script:passed++
    Write-Host "[OK] $Message" -ForegroundColor Green
}

Write-Host "=== Smoke Test E2E — Sentinela RJ ($BaseUrl) ===" -ForegroundColor Cyan

# 1. GET /api/v1/health
$health = Invoke-RestMethod -Uri "$BaseUrl/api/v1/health" -Method Get
Assert-Condition ($health.totalRegistrosIsp -eq 14260) "GET /api/v1/health retornou 14.260 registros ISP-RJ"
Assert-Condition ($health.totalMunicipios -eq 92) "GET /api/v1/health retornou 92 municípios"
Assert-Condition ($health.periodoInicial -eq "2014-01" -and $health.periodoFinal -eq "2026-11") "GET /api/v1/health confirmou período 2014-01 a 2026-11"

# 2. GET /api/v1/municipios
$munis = Invoke-RestMethod -Uri "$BaseUrl/api/v1/municipios?regiao=Baixada&busca=caxias" -Method Get
Assert-Condition ($munis.total -ge 1 -and ($munis.municipios | Where-Object { $_.nome -eq "Duque de Caxias" })) "GET /api/v1/municipios filtrou Duque de Caxias na Baixada"

# 3. GET /api/v1/risco/municipio
$risk = Invoke-RestMethod -Uri "$BaseUrl/api/v1/risco/municipio?municipio=Duque+de+Caxias&perfil=entregador_moto&meses=6" -Method Get
Assert-Condition ($risk.score -ge 0 -and $risk.score -le 100) "GET /api/v1/risco/municipio retornou score válido ($($risk.score)/100 - $($risk.nivel))"
$riskUrls = ($risk.canaisOficiais | ForEach-Object { $_.url }) -join " "
Assert-Condition ($riskUrls -match "delegaciaonline\.pcivil\.rj\.gov\.br" -and $riskUrls -match "portal\.pmerj\.rj\.gov\.br") "Canais de risco trazem URLs atualizadas PCERJ e PMERJ"
Assert-Condition ($riskUrls -notmatch "dedic\.pcivil|sepm\.rj\.gov\.br") "Nenhum link quebrado antigo nos canais de risco"

# 4. POST /api/v1/risco/corredor
$corridorBody = '{"municipios":["Nova Iguaçu","Duque de Caxias","Rio de Janeiro"],"perfil":"entregador_moto","meses":6}'
$corridorBytes = [System.Text.Encoding]::UTF8.GetBytes($corridorBody)
$corridor = Invoke-RestMethod -Uri "$BaseUrl/api/v1/risco/corredor" -Method Post -ContentType "application/json; charset=utf-8" -Body $corridorBytes
Assert-Condition ($corridor.trechos.Count -eq 3 -and -not [string]::IsNullOrWhiteSpace($corridor.trechoMaisCritico)) "POST /api/v1/risco/corredor avaliou 3 trechos (crítico: $($corridor.trechoMaisCritico), score $($corridor.scoreCorredor))"

# 5. GET /api/v1/indicadores/tendencia
$trend = Invoke-RestMethod -Uri "$BaseUrl/api/v1/indicadores/tendencia?municipio=Nova+Igua%C3%A7u&indicador=estelionato&meses=12" -Method Get
Assert-Condition ($trend.serie.Count -eq 12 -and $trend.totalNoPeriodo -gt 0) "GET /api/v1/indicadores/tendencia retornou 12 meses de estelionato em Nova Iguaçu (total: $($trend.totalNoPeriodo))"

# 6a. POST /api/v1/comunicados/verificar (golpe fictício com PII)
$scamBody = '{"texto":"URGENTE REPASSEM!! Arrastão em Duque de Caxias, veja em http://bit.ly/alerta-rj e confirme CPF 123.456.789-01 ou telefone (21) 99876-5432 via Pix"}'
$scam = Invoke-RestMethod -Uri "$BaseUrl/api/v1/comunicados/verificar" -Method Post -ContentType "application/json; charset=utf-8" -Body ([System.Text.Encoding]::UTF8.GetBytes($scamBody))
Assert-Condition ($scam.piiRemovido -eq $true -and $scam.textoHigienizado -match "\[CPF_REMOVIDO\]" -and $scam.textoHigienizado -match "\[TELEFONE_REMOVIDO\]") "POST /api/v1/comunicados/verificar mascarou CPF e telefone fictícios"
Assert-Condition ($scam.veredito -eq "ALTO_RISCO_GOLPE_PHISHING") "Veredito de golpe classificado como ALTO_RISCO_GOLPE_PHISHING"
$alertUrls = ($scam.canaisOficiaisConfirmacao | ForEach-Object { $_.url }) -join " "
Assert-Condition ($alertUrls -match "policiacivil\.rj\.gov\.br" -and $alertUrls -match "portal\.pmerj\.rj\.gov\.br") "Canais de confirmação trazem URLs ativas PCERJ e PMERJ"

# 6b. POST /api/v1/comunicados/verificar (sem falso positivo em 2014-2026 / nov 2026)
$cleanBody = '{"texto":"Nota oficial ISP-RJ da série 2014-2026 atualizada em nov 2026 em https://www.ispdados.rj.gov.br/"}'
$clean = Invoke-RestMethod -Uri "$BaseUrl/api/v1/comunicados/verificar" -Method Post -ContentType "application/json; charset=utf-8" -Body ([System.Text.Encoding]::UTF8.GetBytes($cleanBody))
Assert-Condition ($clean.piiRemovido -eq $false -and $clean.textoHigienizado -match "2014-2026" -and $clean.textoHigienizado -match "nov 2026") "Zero falso positivo no PiiScrubber para 2014-2026 e nov 2026"

# 7. 404 ProblemDetails
$status404 = 0
try {
    Invoke-WebRequest -Uri "$BaseUrl/api/v1/risco/municipio?municipio=Atlantis&perfil=entregador_moto" -UseBasicParsing | Out-Null
} catch {
    $status404 = [int]$_.Exception.Response.StatusCode
}
Assert-Condition ($status404 -eq 404) "GET município inexistente retornou HTTP 404 explícito"

# 8. 400 ProblemDetails
$status400 = 0
try {
    Invoke-WebRequest -Uri "$BaseUrl/api/v1/risco/municipio?municipio=Duque+de+Caxias&perfil=invalido" -UseBasicParsing | Out-Null
} catch {
    $status400 = [int]$_.Exception.Response.StatusCode
}
Assert-Condition ($status400 -eq 400) "GET perfil inválido retornou HTTP 400 explícito"

# 9. GET /api/v1/whatsapp/status
$waStatus = Invoke-RestMethod -Uri "$BaseUrl/api/v1/whatsapp/status" -Method Get
Assert-Condition ($waStatus.endpointWebhook -eq "/api/v1/whatsapp/webhook" -and $waStatus.comandosSuportados.Count -ge 4) "GET /api/v1/whatsapp/status retornou status seguro (modo: $($waStatus.modoAtual), instância: $($waStatus.instanciaConfigurada))"

# 10a. POST /api/v1/whatsapp/webhook?dryRun=true (comando risco)
$runId = [Guid]::NewGuid().ToString("N").Substring(0, 8)
$waRiskBody = "{`"event`":`"messages.upsert`",`"instance`":`"sentinela`",`"data`":{`"key`":{`"remoteJid`":`"5521999990000@s.whatsapp.net`",`"fromMe`":false,`"id`":`"SMOKE-RISCO-$runId`"},`"pushName`":`"UsuarioFicticio`",`"message`":{`"conversation`":`"risco Duque de Caxias moto`"}}}"
$waRiskResp = Invoke-WebRequest -Uri "$BaseUrl/api/v1/whatsapp/webhook?dryRun=true" -Method Post -ContentType "application/json; charset=utf-8" -Body ([System.Text.Encoding]::UTF8.GetBytes($waRiskBody)) -UseBasicParsing
$waRiskJson = $waRiskResp.Content
$waRisk = $waRiskJson | ConvertFrom-Json
Assert-Condition ($waRisk.processado -eq $true -and $waRisk.modoEntrega -eq "simulated" -and $waRisk.comando -eq "risco" -and $waRisk.respostaFormatada -match "Duque de Caxias") "POST /api/v1/whatsapp/webhook?dryRun=true processou comando risco Duque de Caxias moto"
Assert-Condition ($waRiskJson -notmatch "5521999990000|remoteJid|pushName|UsuarioFicticio") "Resposta do webhook WhatsApp não vazou remoteJid, telefone nem pushName (LGPD)"

# 10b. POST /api/v1/whatsapp/webhook?dryRun=true (boato/golpe com CPF fictício)
$waScamBody = "{`"event`":`"messages.upsert`",`"instance`":`"sentinela`",`"data`":{`"key`":{`"remoteJid`":`"5521999990000@s.whatsapp.net`",`"fromMe`":false,`"id`":`"SMOKE-GOLPE-$runId`"},`"pushName`":`"UsuarioFicticio`",`"message`":{`"conversation`":`"URGENTE REPASSEM!! Arrastão em Duque de Caxias, veja http://bit.ly/alerta-rj e confirme CPF 123.456.789-01 via Pix`"}}}"
$waScamResp = Invoke-WebRequest -Uri "$BaseUrl/api/v1/whatsapp/webhook?dryRun=true" -Method Post -ContentType "application/json; charset=utf-8" -Body ([System.Text.Encoding]::UTF8.GetBytes($waScamBody)) -UseBasicParsing
$waScamJson = $waScamResp.Content
$waScam = $waScamJson | ConvertFrom-Json
Assert-Condition ($waScam.processado -eq $true -and $waScam.piiRemovido -eq $true -and $waScam.textoHigienizado -match "\[CPF_REMOVIDO\]" -and $waScamJson -notmatch "123\.456\.789-01|5521999990000|remoteJid|pushName") "POST /api/v1/whatsapp/webhook?dryRun=true removeu CPF fictício e manteve zero PII na resposta"

Write-Host "=== SUCESSO: $passed/$passed validações E2E aprovadas ===" -ForegroundColor Cyan
