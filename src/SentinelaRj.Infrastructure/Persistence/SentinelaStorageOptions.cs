namespace SentinelaRj.Infrastructure.Persistence;

public sealed class SentinelaStorageOptions
{
    public const string SectionName = "SentinelaStorage";

    public string DatabasePath { get; set; } = "data/sentinela.db";

    public string CsvPath { get; set; } = "data/BaseMunicipioMensal.csv";
}
