using SentinelaRj.Domain.Common;

namespace SentinelaRj.Domain.RiskIntelligence.Entities;

public sealed record Municipality(
    int Code,
    string Name,
    string NormalizedName,
    string Region)
{
    public static Municipality Create(int code, string name, string region) =>
        new(code, name.Trim(), TextNormalizer.Normalize(name), region.Trim());
}
