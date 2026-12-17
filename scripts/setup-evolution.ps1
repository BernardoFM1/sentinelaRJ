param(
    [string]$EvolutionUrl = "http://localhost:8081",
    [string]$ApiKey = "sentinela-dev-key-local",
    [string]$InstanceName = "sentinela"
)

$ErrorActionPreference = "Stop"
$EvolutionUrl = $EvolutionUrl.TrimEnd('/')

Write-Host "=== Setup Evolution API v2 — Sentinela RJ ===" -ForegroundColor Cyan
Write-Host "Endpoint: $EvolutionUrl | Instância: $InstanceName"

$payload = @{
    instanceName = $InstanceName
    integration  = "WHATSAPP-BAILEYS"
    qrcode       = $true
} | ConvertTo-Json -Depth 4

$headers = @{
    "apikey"       = $ApiKey
    "Content-Type" = "application/json"
}

try {
    $response = Invoke-RestMethod `
        -Uri "$EvolutionUrl/instance/create" `
        -Method Post `
        -Headers $headers `
        -Body ([System.Text.Encoding]::UTF8.GetBytes($payload))

    Write-Host "[OK] Instância '$InstanceName' criada com sucesso na Evolution API." -ForegroundColor Green
    if ($response.instance -and $response.instance.status) {
        Write-Host "Status inicial: $($response.instance.status)" -ForegroundColor Gray
    }
} catch {
    $statusCode = 0
    if ($_.Exception.Response) {
        $statusCode = [int]$_.Exception.Response.StatusCode
    }

    if ($statusCode -eq 403 -or $statusCode -eq 409) {
        Write-Host "[AVISO] A instância '$InstanceName' provavelmente já existe (HTTP $statusCode). Seguindo para o QR Code." -ForegroundColor Yellow
    } else {
        Write-Host "[ERRO] Falha ao criar instância na Evolution API ($EvolutionUrl/instance/create)." -ForegroundColor Red
        Write-Host "Verifique se o stack Docker está ativo: docker compose -f docker-compose.yml -f docker-compose.whatsapp.yml up -d" -ForegroundColor Yellow
        throw
    }
}

Write-Host ""
Write-Host "Próximos passos para conectar o WhatsApp local:" -ForegroundColor Cyan
Write-Host "1. Abra o Manager da Evolution API no navegador: $EvolutionUrl/manager"
Write-Host "2. Informe a API Key configurada (padrão local: $ApiKey) e abra a instância '$InstanceName'."
Write-Host "3. Escaneie o QR Code no WhatsApp (Aparelhos conectados -> Conectar um aparelho)."
Write-Host "4. Envie uma mensagem privada para o número conectado:"
Write-Host "   - ajuda"
Write-Host "   - risco Duque de Caxias moto"
Write-Host "   - corredor Nova Iguaçu, Duque de Caxias, Rio de Janeiro"
Write-Host "   - ou encaminhe qualquer corrente/link suspeito para verificação anti-boato."
Write-Host ""
Write-Host "Proteção ativa: mensagens próprias (fromMe), status@broadcast e grupos (@g.us) são ignorados por padrão." -ForegroundColor Gray
