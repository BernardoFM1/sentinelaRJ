namespace SentinelaRj.Domain.AlertSentinel.ValueObjects;

public enum AlertVerdict
{
    FonteOficialIdentificada,
    IndicioDeBoatoPanico,
    AltoRiscoGolpePhishing,
    NaoVerificadoConfirmarOficial
}

public static class AlertVerdictExtensions
{
    public static string ToApiString(this AlertVerdict verdict) => verdict switch
    {
        AlertVerdict.FonteOficialIdentificada => "FONTE_OFICIAL_IDENTIFICADA",
        AlertVerdict.IndicioDeBoatoPanico => "INDICIO_DE_BOATO_PANICO",
        AlertVerdict.AltoRiscoGolpePhishing => "ALTO_RISCO_GOLPE_PHISHING",
        AlertVerdict.NaoVerificadoConfirmarOficial => "NAO_VERIFICADO_CONFIRMAR_OFICIAL",
        _ => "NAO_VERIFICADO_CONFIRMAR_OFICIAL"
    };
}
