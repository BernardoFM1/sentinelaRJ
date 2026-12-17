using Microsoft.Extensions.Configuration;

namespace SentinelaRj.Infrastructure.WhatsApp;

public sealed class EvolutionApiOptions
{
    public const string SectionName = "EvolutionApi";

    public bool Enabled { get; init; } = false;
    public string BaseUrl { get; init; } = "http://localhost:8081";
    public string? ApiKey { get; init; }
    public string Instance { get; init; } = "sentinela";
    public string? WebhookSecret { get; init; }
    public bool AllowGroups { get; init; } = false;

    public static EvolutionApiOptions FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);

        return new EvolutionApiOptions
        {
            Enabled = ReadBool("EVOLUTION_ENABLED", section["Enabled"], defaultValue: false),
            BaseUrl = ReadString("EVOLUTION_BASE_URL", section["BaseUrl"], "http://localhost:8081"),
            ApiKey = ReadNullableString("EVOLUTION_API_KEY", section["ApiKey"]),
            Instance = ReadString("EVOLUTION_INSTANCE", section["Instance"], "sentinela"),
            WebhookSecret = ReadNullableString("EVOLUTION_WEBHOOK_SECRET", section["WebhookSecret"]),
            AllowGroups = ReadBool("EVOLUTION_ALLOW_GROUPS", section["AllowGroups"], defaultValue: false)
        };
    }

    private static bool ReadBool(string envVar, string? configValue, bool defaultValue)
    {
        var env = Environment.GetEnvironmentVariable(envVar);
        if (!string.IsNullOrWhiteSpace(env) && bool.TryParse(env.Trim(), out var parsedEnv))
            return parsedEnv;

        if (!string.IsNullOrWhiteSpace(configValue) && bool.TryParse(configValue.Trim(), out var parsedConfig))
            return parsedConfig;

        return defaultValue;
    }

    private static string ReadString(string envVar, string? configValue, string defaultValue)
    {
        var env = Environment.GetEnvironmentVariable(envVar);
        if (!string.IsNullOrWhiteSpace(env))
            return env.Trim();

        if (!string.IsNullOrWhiteSpace(configValue))
            return configValue.Trim();

        return defaultValue;
    }

    private static string? ReadNullableString(string envVar, string? configValue)
    {
        var env = Environment.GetEnvironmentVariable(envVar);
        if (!string.IsNullOrWhiteSpace(env))
            return env.Trim();

        if (!string.IsNullOrWhiteSpace(configValue))
            return configValue.Trim();

        return null;
    }
}
