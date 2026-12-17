namespace SentinelaRj.Infrastructure.Persistence;

public sealed class SqliteSchemaInitializer
{
    private readonly ISqliteConnectionFactory _connectionFactory;

    public SqliteSchemaInitializer(ISqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText = """
            CREATE TABLE IF NOT EXISTS crime_records (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                municipality_code INTEGER NOT NULL,
                municipality_name TEXT NOT NULL,
                municipality_normalized TEXT NOT NULL,
                region TEXT NOT NULL,
                year INTEGER NOT NULL,
                month INTEGER NOT NULL,
                roubo_transeunte INTEGER NOT NULL DEFAULT 0,
                roubo_celular INTEGER NOT NULL DEFAULT 0,
                roubo_em_coletivo INTEGER NOT NULL DEFAULT 0,
                roubo_rua INTEGER NOT NULL DEFAULT 0,
                roubo_veiculo INTEGER NOT NULL DEFAULT 0,
                roubo_carga INTEGER NOT NULL DEFAULT 0,
                roubo_comercio INTEGER NOT NULL DEFAULT 0,
                total_roubos INTEGER NOT NULL DEFAULT 0,
                furto_veiculos INTEGER NOT NULL DEFAULT 0,
                furto_celular INTEGER NOT NULL DEFAULT 0,
                total_furtos INTEGER NOT NULL DEFAULT 0,
                estelionato INTEGER NOT NULL DEFAULT 0,
                extorsao INTEGER NOT NULL DEFAULT 0,
                sequestro_relampago INTEGER NOT NULL DEFAULT 0,
                letalidade_violenta INTEGER NOT NULL DEFAULT 0,
                recuperacao_veiculos INTEGER NOT NULL DEFAULT 0,
                registro_ocorrencias INTEGER NOT NULL DEFAULT 0,
                UNIQUE(municipality_code, year, month)
            );

            CREATE INDEX IF NOT EXISTS idx_crime_muni_ym
                ON crime_records(municipality_normalized, year, month);

            CREATE INDEX IF NOT EXISTS idx_crime_code_ym
                ON crime_records(municipality_code, year, month);

            CREATE INDEX IF NOT EXISTS idx_crime_region
                ON crime_records(region);
            """;

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
