using Microsoft.Data.Sqlite;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.Repositories;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Infrastructure.Persistence;

public sealed class SqliteCrimeStatisticsRepository : ICrimeStatisticsRepository
{
    private const string RecordColumns = """
        municipality_code,
        municipality_name,
        municipality_normalized,
        region,
        year,
        month,
        roubo_transeunte,
        roubo_celular,
        roubo_em_coletivo,
        roubo_rua,
        roubo_veiculo,
        roubo_carga,
        roubo_comercio,
        total_roubos,
        furto_veiculos,
        furto_celular,
        total_furtos,
        estelionato,
        extorsao,
        sequestro_relampago,
        letalidade_violenta,
        recuperacao_veiculos,
        registro_ocorrencias
        """;

    private readonly ISqliteConnectionFactory _connectionFactory;

    public SqliteCrimeStatisticsRepository(ISqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    public async Task<IReadOnlyList<Municipality>> ListMunicipalitiesAsync(
        string? region = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT DISTINCT municipality_code, municipality_name, municipality_normalized, region
            FROM crime_records
            ORDER BY municipality_name ASC;
            """;

        var list = new List<Municipality>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(new Municipality(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3)));
        }

        var normalizedRegion = TextNormalizer.Normalize(region);
        var normalizedSearch = TextNormalizer.Normalize(search);

        IEnumerable<Municipality> filtered = list;

        if (!string.IsNullOrEmpty(normalizedRegion))
        {
            filtered = filtered.Where(m =>
                TextNormalizer.Normalize(m.Region).Contains(normalizedRegion, StringComparison.Ordinal));
        }

        if (!string.IsNullOrEmpty(normalizedSearch))
        {
            filtered = filtered.Where(m =>
                m.NormalizedName.Contains(normalizedSearch, StringComparison.Ordinal));
        }

        return filtered.ToList();
    }

    public async Task<Municipality?> FindMunicipalityByNameAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        var normalized = TextNormalizer.Normalize(name);
        if (string.IsNullOrEmpty(normalized))
            return null;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT municipality_code, municipality_name, municipality_normalized, region
            FROM crime_records
            WHERE municipality_normalized = $normalized
            LIMIT 1;
            """;
        cmd.Parameters.AddWithValue("$normalized", normalized);

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new Municipality(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3));
    }

    public async Task<IReadOnlyList<MonthlyCrimeRecord>> GetMunicipalityRecordsAsync(
        int municipalityCode,
        int limitRecentMonths,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"""
            SELECT {RecordColumns}
            FROM crime_records
            WHERE municipality_code = $code
            ORDER BY year DESC, month DESC
            LIMIT $limit;
            """;
        cmd.Parameters.AddWithValue("$code", municipalityCode);
        cmd.Parameters.AddWithValue("$limit", limitRecentMonths);

        var records = new List<MonthlyCrimeRecord>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            records.Add(ReadRecord(reader));
        }

        records.Reverse();
        return records;
    }

    public async Task<IReadOnlyList<MonthlyCrimeRecord>> GetAllRecordsInLatestWindowAsync(
        int windowMonths,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"""
            SELECT {RecordColumns}
            FROM crime_records
            WHERE (year * 100 + month) IN (
                SELECT DISTINCT (year * 100 + month) AS ym
                FROM crime_records
                ORDER BY ym DESC
                LIMIT $windowMonths
            )
            ORDER BY municipality_code ASC, year ASC, month ASC;
            """;
        cmd.Parameters.AddWithValue("$windowMonths", windowMonths);

        var records = new List<MonthlyCrimeRecord>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            records.Add(ReadRecord(reader));
        }

        return records;
    }

    public async Task<DatasetMetadata> GetDatasetMetadataAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT
                COUNT(*) AS total_records,
                COUNT(DISTINCT municipality_code) AS total_municipalities,
                MIN(year * 100 + month) AS min_ym,
                MAX(year * 100 + month) AS max_ym
            FROM crime_records;
            """;

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return new DatasetMetadata(0, 0, null, null);

        var totalRecords = reader.GetInt32(0);
        var totalMunicipalities = reader.GetInt32(1);
        var minYm = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2);
        var maxYm = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3);

        return new DatasetMetadata(
            totalRecords,
            totalMunicipalities,
            FormatYearMonth(minYm),
            FormatYearMonth(maxYm));
    }

    private static string? FormatYearMonth(int? ym)
    {
        if (!ym.HasValue)
            return null;

        var year = ym.Value / 100;
        var month = ym.Value % 100;
        return $"{year:D4}-{month:D2}";
    }

    private static MonthlyCrimeRecord ReadRecord(SqliteDataReader reader) =>
        new(
            MunicipalityCode: reader.GetInt32(0),
            MunicipalityName: reader.GetString(1),
            MunicipalityNormalized: reader.GetString(2),
            Region: reader.GetString(3),
            Year: reader.GetInt32(4),
            Month: reader.GetInt32(5),
            RouboTranseunte: reader.GetInt32(6),
            RouboCelular: reader.GetInt32(7),
            RouboEmColetivo: reader.GetInt32(8),
            RouboRua: reader.GetInt32(9),
            RouboVeiculo: reader.GetInt32(10),
            RouboCarga: reader.GetInt32(11),
            RouboComercio: reader.GetInt32(12),
            TotalRoubos: reader.GetInt32(13),
            FurtoVeiculos: reader.GetInt32(14),
            FurtoCelular: reader.GetInt32(15),
            TotalFurtos: reader.GetInt32(16),
            Estelionato: reader.GetInt32(17),
            Extorsao: reader.GetInt32(18),
            SequestroRelampago: reader.GetInt32(19),
            LetalidadeViolenta: reader.GetInt32(20),
            RecuperacaoVeiculos: reader.GetInt32(21),
            RegistroOcorrencias: reader.GetInt32(22));
}
