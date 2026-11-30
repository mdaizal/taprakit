using Amazon.Runtime;

namespace Taprakit.Api.Persistence;

internal static class DynamoDbSetup
{
    public static IServiceCollection AddDynamoDb(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DynamoDbOptions>().Bind(configuration.GetSection(DynamoDbOptions.Section));

        services.AddSingleton<IAmazonDynamoDB>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<DynamoDbOptions>>().Value;
            if (options.ServiceUrl is null)
                return new AmazonDynamoDBClient(); // AWS: Region and credentials from the environment.

            // DynamoDB Local ignores credentials but the SDK still signs requests.
            return new AmazonDynamoDBClient(
                new BasicAWSCredentials("local", "local"),
                new AmazonDynamoDBConfig { ServiceURL = options.ServiceUrl.ToString(), AuthenticationRegion = "local" });
        });

        services.AddSingleton<LinkStore>();
        services.AddSingleton<ProfileStore>();
        services.AddSingleton<StatsStore>();
        services.AddHostedService<TableBootstrapper>();
        return services;
    }
}

/// <summary>Creates the table on startup for local development and tests. On AWS the table comes from infrastructure code.</summary>
internal sealed partial class TableBootstrapper(
    IAmazonDynamoDB dynamo, IOptions<DynamoDbOptions> options, ILogger<TableBootstrapper> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var table = options.Value.TableName;
        if (!options.Value.CreateTableOnStartup)
            return;

        try
        {
            await dynamo.DescribeTableAsync(table, cancellationToken);
            return;
        }
        catch (ResourceNotFoundException)
        {
            // Fall through and create it.
        }

        await dynamo.CreateTableAsync(new CreateTableRequest
        {
            TableName = table,
            BillingMode = BillingMode.PAY_PER_REQUEST,
            AttributeDefinitions =
            [
                new AttributeDefinition(Keys.Pk, ScalarAttributeType.S),
                new AttributeDefinition(Keys.Sk, ScalarAttributeType.S),
            ],
            KeySchema =
            [
                new KeySchemaElement(Keys.Pk, KeyType.HASH),
                new KeySchemaElement(Keys.Sk, KeyType.RANGE),
            ],
        }, cancellationToken);

        LogCreated(logger, table);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information, Message = "Created DynamoDB table {Table}")]
    private static partial void LogCreated(ILogger logger, string table);
}
