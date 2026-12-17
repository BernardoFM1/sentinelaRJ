namespace SentinelaRj.Application.RiskIntelligence.DTOs;

public sealed record OfficialChannelDto(
    string Nome,
    string Tipo,
    string? Url,
    string? Contato,
    string? Descricao = null);

public sealed record MunicipalityDto(
    int Codigo,
    string Nome,
    string Regiao);

public sealed record ListMunicipalitiesResponse(
    int Total,
    IReadOnlyList<MunicipalityDto> Municipios);

public sealed record RiskComponentsDto(
    double PercentilEstadual,
    double TendenciaPercentual,
    double ZScoreUltimoMes);

public sealed record MainIndicatorsDto(
    int RouboVeiculo,
    int RouboCelular,
    int RouboTranseunte,
    int RouboEmColetivo,
    int RouboCarga,
    int RouboComercio,
    int FurtoCelular,
    int Estelionato,
    int SequestroRelampago);

public sealed record MunicipalityRiskResponse(
    string Municipio,
    string Regiao,
    string Perfil,
    string PerfilDescricao,
    int JanelaMeses,
    string PeriodoAnalisado,
    int Score,
    string Nivel,
    bool SemRegistros,
    RiskComponentsDto Componentes,
    MainIndicatorsDto PrincipaisIndicadores,
    IReadOnlyList<string> Fatores,
    IReadOnlyList<string> OrientacoesPreventivas,
    IReadOnlyList<OfficialChannelDto> CanaisOficiais,
    string FonteDados);

public sealed record EvaluateCorridorRequest(
    IReadOnlyList<string>? Municipios,
    string? Perfil,
    int? Meses = 6);

public sealed record CorridorRiskResponse(
    string Perfil,
    int JanelaMeses,
    int ScoreCorredor,
    string NivelCorredor,
    string TrechoMaisCritico,
    IReadOnlyList<MunicipalityRiskResponse> Trechos,
    IReadOnlyList<string> Recomendacoes,
    IReadOnlyList<OfficialChannelDto> CanaisOficiais,
    string FonteDados);

public sealed record IndicatorTrendPointDto(
    int Ano,
    int Mes,
    string Periodo,
    int Valor,
    double ZScore,
    bool Anomalia);

public sealed record IndicatorTrendResponse(
    string Municipio,
    string Regiao,
    string Indicador,
    string IndicadorDescricao,
    int JanelaMeses,
    int TotalNoPeriodo,
    int MesesComAnomalia,
    IReadOnlyList<IndicatorTrendPointDto> Serie,
    string FonteDados);

public sealed record HealthStatusResponse(
    string Status,
    string Servico,
    string Versao,
    int TotalRegistrosIsp,
    int TotalMunicipios,
    string? PeriodoInicial,
    string? PeriodoFinal,
    string FonteDados);
