namespace SentinelaRj.Domain.RiskIntelligence.Entities;

public sealed record MonthlyCrimeRecord(
    int MunicipalityCode,
    string MunicipalityName,
    string MunicipalityNormalized,
    string Region,
    int Year,
    int Month,
    int RouboTranseunte,
    int RouboCelular,
    int RouboEmColetivo,
    int RouboRua,
    int RouboVeiculo,
    int RouboCarga,
    int RouboComercio,
    int TotalRoubos,
    int FurtoVeiculos,
    int FurtoCelular,
    int TotalFurtos,
    int Estelionato,
    int Extorsao,
    int SequestroRelampago,
    int LetalidadeViolenta,
    int RecuperacaoVeiculos,
    int RegistroOcorrencias)
{
    public int YearMonthKey => Year * 100 + Month;
    public string PeriodLabel => $"{Year:D4}-{Month:D2}";
}
