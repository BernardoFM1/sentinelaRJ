using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Domain.RiskIntelligence.Services;

public interface IRiskScoringService
{
    Result<MunicipalityRiskAssessment> EvaluateMunicipality(
        Municipality municipality,
        OperationalProfile profile,
        int windowMonths,
        IReadOnlyList<MonthlyCrimeRecord> municipalityHistory,
        IReadOnlyList<MonthlyCrimeRecord> statewideWindowRecords);

    Result<CorridorRiskAssessment> EvaluateCorridor(
        IReadOnlyList<MunicipalityRiskAssessment> segments);
}
