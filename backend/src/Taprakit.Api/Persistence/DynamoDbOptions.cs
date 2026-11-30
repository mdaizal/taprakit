namespace Taprakit.Api.Persistence;

internal sealed class DynamoDbOptions
{
    public const string Section = "DynamoDb";

    /// <summary>The single table that holds the profile, links and click counters.</summary>
    public string TableName { get; set; } = "taprakit";

    /// <summary>Set for DynamoDB Local (http://localhost:8000). Leave empty on AWS to use the default endpoint and credentials.</summary>
    public Uri? ServiceUrl { get; set; }

    /// <summary>Creates the table at startup when it is missing. Local development and tests only.</summary>
    public bool CreateTableOnStartup { get; set; }
}
