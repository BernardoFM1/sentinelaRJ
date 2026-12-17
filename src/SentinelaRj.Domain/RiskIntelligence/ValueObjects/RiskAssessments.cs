namespace SentinelaRj.Domain.RiskIntelligence.ValueObjects;

public sealed record DatasetMetadata(
    int TotalRecords,
    int TotalMunicipalities,
    string? EarliestPeriod,
    string? LatestPeriod);

public sealed record IndicatorTrendPoint(
    int Year,
    int Month,
    int Value,
    double ZScore,
    bool IsAnomaly);

public sealed record IndicatorTotals(
    int RouboVeiculo,
    int RouboCelular,
    int RouboTranseunte,
    int RouboEmColetivo,
    int RouboCarga,
    int RouboComercio,
    int FurtoCelular,
    int Estelionato,
    int SequestroRelampago,
    int TotalRoubos,
    int TotalFurtos);

public sealed record MunicipalityRiskAssessment(
    Entities.Municipality Municipality,
    OperationalProfile Profile,
    int WindowMonths,
    string AnalyzedPeriod,
    RiskScore Score,
    RiskComponents Components,
    IndicatorTotals Indicators,
    IReadOnlyList<RiskFactor> Factors,
    IReadOnlyList<string> PreventiveGuidance,
    bool HasRecords);

public sealed record CorridorRiskAssessment(
    RiskScore CorridorScore,
    MunicipalityRiskAssessment MostCriticalSegment,
    IReadOnlyList<MunicipalityRiskAssessment> Segments,
    IReadOnlyList<string> Recommendations);
