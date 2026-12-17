using System.Text;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.Repositories;
using SentinelaRj.Infrastructure.Persistence;

namespace SentinelaRj.Infrastructure.Ingestion;

public sealed record ImportSummary(bool Imported, int RecordCount, string SourcePath);

public sealed class IspRjCsvImporter
{
    private readonly ICrimeDataIngestionRepository _ingestionRepository;
    private readonly SentinelaStorageOptions _options;

    public IspRjCsvImporter(
        ICrimeDataIngestionRepository ingestionRepository,
        SentinelaStorageOptions options)
    {
        _ingestionRepository = ingestionRepository ?? throw new ArgumentNullException(nameof(ingestionRepository));
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task<ImportSummary> ImportIfEmptyAsync(
        bool forceReimport = false,
        CancellationToken cancellationToken = default)
    {
        var csvPath = ResolveCsvPath(_options.CsvPath);

        if (!forceReimport)
        {
            var existingCount = await _ingestionRepository.CountRecordsAsync(cancellationToken);
            if (existingCount > 0)
            {
                return new ImportSummary(Imported: false, existingCount, csvPath);
            }
        }

        if (!File.Exists(csvPath))
        {
            throw new FileNotFoundException(
                $"Arquivo oficial ISP-RJ não encontrado em '{csvPath}'.",
                csvPath);
        }

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var latin1 = Encoding.GetEncoding("ISO-8859-1");

        var records = await ParseCsvAsync(csvPath, latin1, cancellationToken);
        var inserted = await _ingestionRepository.BulkInsertAsync(records, forceReimport, cancellationToken);

        return new ImportSummary(Imported: true, inserted, csvPath);
    }

    private static async Task<List<MonthlyCrimeRecord>> ParseCsvAsync(
        string csvPath,
        Encoding encoding,
        CancellationToken cancellationToken)
    {
        var records = new List<MonthlyCrimeRecord>(15000);

        using var stream = File.OpenRead(csvPath);
        using var reader = new StreamReader(stream, encoding);

        var headerLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(headerLine))
            return records;

        var headers = SplitCsvLine(headerLine);
        var columnIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headers.Length; i++)
        {
            columnIndex[headers[i].Trim().Trim('"')] = i;
        }

        int GetIdx(string name) =>
            columnIndex.TryGetValue(name, out var idx)
                ? idx
                : throw new InvalidOperationException($"Coluna obrigatória '{name}' não encontrada no CSV ISP-RJ.");

        var idxCode = GetIdx("fmun_cod");
        var idxName = GetIdx("fmun");
        var idxYear = GetIdx("ano");
        var idxMonth = GetIdx("mes");
        var idxRegion = GetIdx("regiao");
        var idxRouboTranseunte = GetIdx("roubo_transeunte");
        var idxRouboCelular = GetIdx("roubo_celular");
        var idxRouboEmColetivo = GetIdx("roubo_em_coletivo");
        var idxRouboRua = GetIdx("roubo_rua");
        var idxRouboVeiculo = GetIdx("roubo_veiculo");
        var idxRouboCarga = GetIdx("roubo_carga");
        var idxRouboComercio = GetIdx("roubo_comercio");
        var idxTotalRoubos = GetIdx("total_roubos");
        var idxFurtoVeiculos = GetIdx("furto_veiculos");
        var idxFurtoCelular = GetIdx("furto_celular");
        var idxTotalFurtos = GetIdx("total_furtos");
        var idxEstelionato = GetIdx("estelionato");
        var idxExtorsao = GetIdx("extorsao");
        var idxSequestroRelampago = GetIdx("sequestro_relampago");
        var idxLetalidadeViolenta = GetIdx("letalidade_violenta");
        var idxRecuperacaoVeiculos = GetIdx("recuperacao_veiculos");
        var idxRegistroOcorrencias = GetIdx("registro_ocorrencias");

        while (true)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null)
                break;

            if (string.IsNullOrWhiteSpace(line))
                continue;

            var parts = SplitCsvLine(line);
            if (parts.Length <= idxRegion)
                continue;

            var code = ParseInt(parts, idxCode);
            var year = ParseInt(parts, idxYear);
            var month = ParseInt(parts, idxMonth);
            var name = ParseString(parts, idxName);
            var region = ParseString(parts, idxRegion);

            if (code <= 0 || year <= 0 || month is < 1 or > 12 || string.IsNullOrWhiteSpace(name))
                continue;

            records.Add(new MonthlyCrimeRecord(
                MunicipalityCode: code,
                MunicipalityName: name,
                MunicipalityNormalized: TextNormalizer.Normalize(name),
                Region: region,
                Year: year,
                Month: month,
                RouboTranseunte: ParseInt(parts, idxRouboTranseunte),
                RouboCelular: ParseInt(parts, idxRouboCelular),
                RouboEmColetivo: ParseInt(parts, idxRouboEmColetivo),
                RouboRua: ParseInt(parts, idxRouboRua),
                RouboVeiculo: ParseInt(parts, idxRouboVeiculo),
                RouboCarga: ParseInt(parts, idxRouboCarga),
                RouboComercio: ParseInt(parts, idxRouboComercio),
                TotalRoubos: ParseInt(parts, idxTotalRoubos),
                FurtoVeiculos: ParseInt(parts, idxFurtoVeiculos),
                FurtoCelular: ParseInt(parts, idxFurtoCelular),
                TotalFurtos: ParseInt(parts, idxTotalFurtos),
                Estelionato: ParseInt(parts, idxEstelionato),
                Extorsao: ParseInt(parts, idxExtorsao),
                SequestroRelampago: ParseInt(parts, idxSequestroRelampago),
                LetalidadeViolenta: ParseInt(parts, idxLetalidadeViolenta),
                RecuperacaoVeiculos: ParseInt(parts, idxRecuperacaoVeiculos),
                RegistroOcorrencias: ParseInt(parts, idxRegistroOcorrencias)));
        }

        return records;
    }

    private static string[] SplitCsvLine(string line) => line.Split(';');

    private static string ParseString(string[] parts, int index) =>
        index < parts.Length ? parts[index].Trim().Trim('"').Trim() : string.Empty;

    private static int ParseInt(string[] parts, int index)
    {
        if (index >= parts.Length)
            return 0;

        var raw = parts[index].Trim().Trim('"');
        return int.TryParse(raw, out var value) ? value : 0;
    }

    private static string ResolveCsvPath(string configuredPath)
    {
        if (Path.IsPathRooted(configuredPath))
            return configuredPath;

        var direct = Path.GetFullPath(configuredPath);
        if (File.Exists(direct))
            return direct;

        // Walk upward to locate repo root data/BaseMunicipioMensal.csv when running from src/SentinelaRj.Api
        var current = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, configuredPath);
            if (File.Exists(candidate))
                return candidate;

            current = current.Parent;
        }

        return Path.Combine(AppContext.BaseDirectory, configuredPath);
    }
}
