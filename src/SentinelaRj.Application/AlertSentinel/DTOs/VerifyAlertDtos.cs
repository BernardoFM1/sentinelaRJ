using SentinelaRj.Application.RiskIntelligence.DTOs;

namespace SentinelaRj.Application.AlertSentinel.DTOs;

public sealed record VerifyAlertRequest(string? Texto);

public sealed record VerificationSignalDto(
    string Codigo,
    string Severidade,
    string Descricao);

public sealed record RegionalIspContextDto(
    string Municipio,
    string Regiao,
    string NivelGeral,
    int Score,
    string Periodo,
    int EstelionatoNoPeriodo,
    int RouboCelularNoPeriodo);

public sealed record VerifyAlertResponse(
    string Veredito,
    int Confiabilidade,
    bool PiiRemovido,
    IReadOnlyList<string> TiposPiiRemovidos,
    string TextoHigienizado,
    IReadOnlyList<VerificationSignalDto> Sinais,
    IReadOnlyList<string> MunicipiosMencionados,
    RegionalIspContextDto? ContextoRegionalIsp,
    IReadOnlyList<RegionalIspContextDto> ContextosRegionaisIsp,
    IReadOnlyList<OfficialChannelDto> CanaisOficiaisConfirmacao);
