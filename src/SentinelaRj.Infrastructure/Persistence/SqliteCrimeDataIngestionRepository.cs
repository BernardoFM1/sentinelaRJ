using Microsoft.Data.Sqlite;
using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.Repositories;

namespace SentinelaRj.Infrastructure.Persistence;

public sealed class SqliteCrimeDataIngestionRepository : ICrimeDataIngestionRepository
{
    private readonly ISqliteConnectionFactory _connectionFactory;

    public SqliteCrimeDataIngestionRepository(ISqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    public async Task<int> CountRecordsAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM crime_records;";
        var result = await cmd.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }

    public async Task<int> BulkInsertAsync(
        IEnumerable<MonthlyCrimeRecord> records,
        bool clearExisting = false,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            if (clearExisting)
            {
                await using var deleteCmd = connection.CreateCommand();
                deleteCmd.Transaction = transaction;
                deleteCmd.CommandText = "DELETE FROM crime_records;";
                await deleteCmd.ExecuteNonQueryAsync(cancellationToken);
            }

            await using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = """
                INSERT OR REPLACE INTO crime_records (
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
                ) VALUES (
                    $municipality_code,
                    $municipality_name,
                    $municipality_normalized,
                    $region,
                    $year,
                    $month,
                    $roubo_transeunte,
                    $roubo_celular,
                    $roubo_em_coletivo,
                    $roubo_rua,
                    $roubo_veiculo,
                    $roubo_carga,
                    $roubo_comercio,
                    $total_roubos,
                    $furto_veiculos,
                    $furto_celular,
                    $total_furtos,
                    $estelionato,
                    $extorsao,
                    $sequestro_relampago,
                    $letalidade_violenta,
                    $recuperacao_veiculos,
                    $registro_ocorrencias
                );
                """;

            var pCode = cmd.Parameters.Add("$municipality_code", SqliteType.Integer);
            var pName = cmd.Parameters.Add("$municipality_name", SqliteType.Text);
            var pNorm = cmd.Parameters.Add("$municipality_normalized", SqliteType.Text);
            var pRegion = cmd.Parameters.Add("$region", SqliteType.Text);
            var pYear = cmd.Parameters.Add("$year", SqliteType.Integer);
            var pMonth = cmd.Parameters.Add("$month", SqliteType.Integer);
            var pRouboTranseunte = cmd.Parameters.Add("$roubo_transeunte", SqliteType.Integer);
            var pRouboCelular = cmd.Parameters.Add("$roubo_celular", SqliteType.Integer);
            var pRouboEmColetivo = cmd.Parameters.Add("$roubo_em_coletivo", SqliteType.Integer);
            var pRouboRua = cmd.Parameters.Add("$roubo_rua", SqliteType.Integer);
            var pRouboVeiculo = cmd.Parameters.Add("$roubo_veiculo", SqliteType.Integer);
            var pRouboCarga = cmd.Parameters.Add("$roubo_carga", SqliteType.Integer);
            var pRouboComercio = cmd.Parameters.Add("$roubo_comercio", SqliteType.Integer);
            var pTotalRoubos = cmd.Parameters.Add("$total_roubos", SqliteType.Integer);
            var pFurtoVeiculos = cmd.Parameters.Add("$furto_veiculos", SqliteType.Integer);
            var pFurtoCelular = cmd.Parameters.Add("$furto_celular", SqliteType.Integer);
            var pTotalFurtos = cmd.Parameters.Add("$total_furtos", SqliteType.Integer);
            var pEstelionato = cmd.Parameters.Add("$estelionato", SqliteType.Integer);
            var pExtorsao = cmd.Parameters.Add("$extorsao", SqliteType.Integer);
            var pSequestroRelampago = cmd.Parameters.Add("$sequestro_relampago", SqliteType.Integer);
            var pLetalidadeViolenta = cmd.Parameters.Add("$letalidade_violenta", SqliteType.Integer);
            var pRecuperacaoVeiculos = cmd.Parameters.Add("$recuperacao_veiculos", SqliteType.Integer);
            var pRegistroOcorrencias = cmd.Parameters.Add("$registro_ocorrencias", SqliteType.Integer);

            cmd.Prepare();

            var inserted = 0;
            foreach (var r in records)
            {
                cancellationToken.ThrowIfCancellationRequested();

                pCode.Value = r.MunicipalityCode;
                pName.Value = r.MunicipalityName;
                pNorm.Value = r.MunicipalityNormalized;
                pRegion.Value = r.Region;
                pYear.Value = r.Year;
                pMonth.Value = r.Month;
                pRouboTranseunte.Value = r.RouboTranseunte;
                pRouboCelular.Value = r.RouboCelular;
                pRouboEmColetivo.Value = r.RouboEmColetivo;
                pRouboRua.Value = r.RouboRua;
                pRouboVeiculo.Value = r.RouboVeiculo;
                pRouboCarga.Value = r.RouboCarga;
                pRouboComercio.Value = r.RouboComercio;
                pTotalRoubos.Value = r.TotalRoubos;
                pFurtoVeiculos.Value = r.FurtoVeiculos;
                pFurtoCelular.Value = r.FurtoCelular;
                pTotalFurtos.Value = r.TotalFurtos;
                pEstelionato.Value = r.Estelionato;
                pExtorsao.Value = r.Extorsao;
                pSequestroRelampago.Value = r.SequestroRelampago;
                pLetalidadeViolenta.Value = r.LetalidadeViolenta;
                pRecuperacaoVeiculos.Value = r.RecuperacaoVeiculos;
                pRegistroOcorrencias.Value = r.RegistroOcorrencias;

                await cmd.ExecuteNonQueryAsync(cancellationToken);
                inserted++;
            }

            await transaction.CommitAsync(cancellationToken);
            return inserted;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
