using System.Globalization;
using System.Text;
using SentinelaRj.Application.AlertSentinel.DTOs;
using SentinelaRj.Application.RiskIntelligence.DTOs;
using SentinelaRj.Domain.Common;

namespace SentinelaRj.Application.WhatsApp.Services;

public sealed class WhatsAppReplyFormatter
{
    public const int MaxReplyLength = 1200;
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public string FormatHelp()
    {
        var sb = new StringBuilder();
        sb.AppendLine("*Sentinela RJ — Bot de Segurança Pública (ISP-RJ)*");
        sb.AppendLine("Consulte risco por cidade/corredor ou encaminhe qualquer mensagem suspeita para checagem anti-boato e anti-golpe.");
        sb.AppendLine();
        sb.AppendLine("*Comandos disponíveis:*");
        sb.AppendLine("• *risco <município> [perfil]*");
        sb.AppendLine("  Ex.: _risco Duque de Caxias moto_");
        sb.AppendLine("  Perfis: moto, app, carga, pedestre");
        sb.AppendLine("• *corredor <c1>, <c2>... [| perfil]*");
        sb.AppendLine("  Ex.: _corredor Nova Iguaçu, Duque de Caxias, Rio de Janeiro | moto_");
        sb.AppendLine("• *verificar <texto>* (ou envie/encaminhe a mensagem direto)");
        sb.AppendLine("• *ajuda* — exibe este menu");
        sb.AppendLine();
        sb.Append("_Privacidade (LGPD): dados pessoais (CPF, telefone, e-mail, placa) são mascarados automaticamente e nunca armazenados._");
        return TruncateIfNeeded(sb.ToString());
    }

    public string FormatMunicipalityRisk(MunicipalityRiskResponse data)
    {
        var sb = new StringBuilder();
        var trendSign = data.Componentes.TendenciaPercentual > 0 ? "+" : "";

        sb.AppendLine($"*Risco ISP-RJ — {data.Municipio}* ({data.Regiao})");
        sb.AppendLine($"*Score:* {data.Score}/100 (*{data.Nivel}*)");
        sb.AppendLine($"*Perfil:* {data.PerfilDescricao} | *Período:* {data.PeriodoAnalisado}");
        sb.AppendLine($"*Indicadores ({data.JanelaMeses}m):* Roubo veículo {FormatInt(data.PrincipaisIndicadores.RouboVeiculo)} | Roubo celular {FormatInt(data.PrincipaisIndicadores.RouboCelular)} | Estelionato {FormatInt(data.PrincipaisIndicadores.Estelionato)} | Transeunte {FormatInt(data.PrincipaisIndicadores.RouboTranseunte)}");
        sb.AppendLine($"*Tendência:* {trendSign}{data.Componentes.TendenciaPercentual.ToString("0.#", PtBr)}% | *Percentil RJ:* {data.Componentes.PercentilEstadual.ToString("0.#", PtBr)}%");

        if (data.OrientacoesPreventivas.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("*Orientações:*");
            foreach (var tip in data.OrientacoesPreventivas.Take(2))
            {
                sb.AppendLine($"• {tip}");
            }
        }

        AppendOfficialChannels(sb, data.CanaisOficiais, maxCount: 2);
        sb.AppendLine("_Fonte: ISP-RJ (dados públicos agregados)._");

        return TruncateIfNeeded(sb.ToString());
    }

    public string FormatCorridorRisk(CorridorRiskResponse data)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"*Risco de Corredor ISP-RJ* ({data.Trechos.Count} municípios)");
        sb.AppendLine($"*Score do corredor:* {data.ScoreCorredor}/100 (*{data.NivelCorredor}*)");
        sb.AppendLine($"*Trecho mais crítico:* {data.TrechoMaisCritico}");
        sb.AppendLine();
        sb.AppendLine("*Trechos avaliados:*");

        foreach (var segment in data.Trechos.Take(5))
        {
            var marker = string.Equals(segment.Municipio, data.TrechoMaisCritico, StringComparison.OrdinalIgnoreCase)
                ? " [CRÍTICO]"
                : "";
            sb.AppendLine($"• {segment.Municipio}: *{segment.Score}/100* ({segment.Nivel}){marker}");
        }

        if (data.Trechos.Count > 5)
            sb.AppendLine($"• _(+{data.Trechos.Count - 5} município(s) no corredor)_");

        if (data.Recomendacoes.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("*Recomendação:*");
            sb.AppendLine($"• {data.Recomendacoes[0]}");
        }

        AppendOfficialChannels(sb, data.CanaisOficiais, maxCount: 2);
        sb.AppendLine("_Fonte: ISP-RJ (dados públicos agregados)._");

        return TruncateIfNeeded(sb.ToString());
    }

    public string FormatVerifyAlert(VerifyAlertResponse data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("*Sentinela de Comunicados — Verificação*");
        sb.AppendLine($"*Veredito:* {FormatVerdictLabel(data.Veredito)}");
        sb.AppendLine($"*Confiabilidade:* {data.Confiabilidade}/100");

        if (data.PiiRemovido)
        {
            var types = data.TiposPiiRemovidos.Count > 0
                ? string.Join(", ", data.TiposPiiRemovidos)
                : "dados pessoais";
            sb.AppendLine($"*LGPD:* removemos automaticamente ({types}) antes da análise.");
        }

        if (data.Sinais.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("*Sinais identificados:*");
            foreach (var signal in data.Sinais.Take(3))
            {
                sb.AppendLine($"• [{signal.Severidade}] {signal.Descricao}");
            }
        }
        else
        {
            sb.AppendLine("Nenhum sinal conclusivo detectado. Confirme sempre em fontes oficiais antes de compartilhar.");
        }

        if (data.ContextoRegionalIsp is not null)
        {
            var ctx = data.ContextoRegionalIsp;
            sb.AppendLine();
            sb.AppendLine($"*Contexto ISP-RJ ({ctx.Municipio}, {ctx.Periodo}):* nível *{ctx.NivelGeral}* ({ctx.Score}/100) | Estelionato: {FormatInt(ctx.EstelionatoNoPeriodo)} | Roubo celular: {FormatInt(ctx.RouboCelularNoPeriodo)}.");
        }

        AppendOfficialChannels(sb, data.CanaisOficiaisConfirmacao, maxCount: 2);
        return TruncateIfNeeded(sb.ToString());
    }

    public string FormatUnsupportedMedia()
    {
        return "*Sentinela RJ*\n"
             + "Ainda não analisamos áudio, figurinha ou mídia sem texto.\n"
             + "Envie o texto da mensagem (ou reenvie a imagem/vídeo com legenda) ou digite *ajuda* para ver os comandos.";
    }

    public string FormatError(DomainError error)
    {
        if (error.Type == DomainErrorType.NotFound || error.Code == "MUNICIPIO_NAO_ENCONTRADO")
        {
            return $"*Município não encontrado na base oficial do ISP-RJ*\n"
                 + $"{error.Message}\n"
                 + "Verifique a grafia de um dos 92 municípios do Estado do Rio de Janeiro (ex.: *risco Duque de Caxias moto*) ou digite *ajuda*.";
        }

        return $"*Não foi possível processar o comando*\n"
             + $"{error.Message}\n"
             + "Digite *ajuda* para ver exemplos de uso.";
    }

    private static void AppendOfficialChannels(
        StringBuilder sb,
        IReadOnlyList<OfficialChannelDto> channels,
        int maxCount)
    {
        if (channels.Count == 0)
            return;

        sb.AppendLine();
        sb.AppendLine("*Canais oficiais RJ:*");
        foreach (var channel in channels.Take(maxCount))
        {
            var detail = !string.IsNullOrWhiteSpace(channel.Url)
                ? channel.Url
                : channel.Contato;
            sb.AppendLine(string.IsNullOrWhiteSpace(detail)
                ? $"• {channel.Nome}"
                : $"• {channel.Nome}: {detail}");
        }
    }

    private static string FormatVerdictLabel(string verdictCode) => verdictCode switch
    {
        "FONTE_OFICIAL_IDENTIFICADA" => "Fonte oficial identificada",
        "INDICIO_DE_BOATO_PANICO" => "Indício de boato / pânico",
        "ALTO_RISCO_GOLPE_PHISHING" => "Alto risco de golpe / phishing",
        "NAO_VERIFICADO_CONFIRMAR_OFICIAL" => "Não verificado — confirmar em canal oficial",
        _ => verdictCode
    };

    private static string FormatInt(int value) => value.ToString("N0", PtBr);

    private static string TruncateIfNeeded(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.Length <= MaxReplyLength)
            return trimmed;

        return string.Concat(trimmed.AsSpan(0, MaxReplyLength - 3).TrimEnd(), "...");
    }
}
