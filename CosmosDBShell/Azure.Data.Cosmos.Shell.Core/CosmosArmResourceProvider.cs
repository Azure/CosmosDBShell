// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

namespace Azure.Data.Cosmos.Shell.Core;

using System.ClientModel.Primitives;
using System.Net;
using Azure.Data.Cosmos.Shell.Util;
using global::Azure;
using global::Azure.Core;
using global::Azure.ResourceManager;
using global::Azure.ResourceManager.CosmosDB;
using global::Azure.ResourceManager.CosmosDB.Models;

internal static class CosmosArmResourceProvider
{
    private static readonly KnownArmCloud[] KnownArmClouds =
    [
        new(
            ArmEnvironment.AzurePublicCloud,
            ["login.microsoftonline.com"],
            [".documents.azure.com"]),
        new(
            ArmEnvironment.AzureChina,
            ["login.chinacloudapi.cn", "login.partner.microsoftonline.cn"],
            [".documents.azure.cn"]),
        new(
            ArmEnvironment.AzureGovernment,
            ["login.microsoftonline.us"],
            [".documents.azure.us"]),
        new(
            ArmEnvironment.AzureGermany,
            ["login.microsoftonline.de"],
            [".documents.microsoftazure.de"]),
    ];

    // Known limitation: when the connection has no token credential (account key,
    // COSMOSDB_SHELL_TOKEN, emulator), no ARM context is attached and the resource
    // facade falls back to the data plane. For a real Azure Cosmos DB account that
    // is configured with strict native data-plane RBAC, that fallback path will fail
    // for control-plane operations (mkdb/mkcon/rmdb/rmcon/indexpolicy) regardless of
    // the static credential supplied. Resolving this would require either prompting
    // the user to associate the account with an Azure subscription or extending the
    // connection-string flow to capture (subscription, resource group, account) so
    // an ARM context can be built without a token credential. See vscode-cosmosdb
    // PR #3016 for the analogous gap in the VS Code extension.
    public static async Task<ArmCosmosContext?> TryCreateContextAsync(
        TokenCredential? credential,
        Uri dataPlaneEndpoint,
        string? subscriptionId,
        string? resourceGroupName,
        Uri? authorityHost,
        CancellationToken token)
    {
        if (credential == null)
        {
            return null;
        }

        var armOptions = new ArmClientOptions
        {
            Environment = ResolveArmEnvironment(authorityHost, dataPlaneEndpoint),
        };
        var armClient = new ArmClient(credential, defaultSubscriptionId: null, options: armOptions);

        var hasSubscription = !string.IsNullOrWhiteSpace(subscriptionId);
        var hasResourceGroup = !string.IsNullOrWhiteSpace(resourceGroupName);

        if (hasSubscription || hasResourceGroup)
        {
            if (!hasSubscription || !hasResourceGroup)
            {
                throw new ShellException(MessageService.GetString("error-arm-context-incomplete"));
            }

            var resolvedAccountName = GetAccountNameFromEndpoint(dataPlaneEndpoint);
            return await CreateExplicitContextAsync(armClient, dataPlaneEndpoint, subscriptionId!, resourceGroupName!, resolvedAccountName, token);
        }

        return await DiscoverContextAsync(armClient, dataPlaneEndpoint, token);
    }

    /// <summary>
    /// Maps a credential authority host (or, when absent, the data-plane Cosmos
    /// endpoint suffix) to the matching <see cref="ArmEnvironment"/>.
    /// <para>
    /// Resolution order:
    /// </para>
    /// <list type="number">
    ///   <item><description>Exact match against the <see cref="KnownArmClouds"/> table by authority host.</description></item>
    ///   <item><description>Exact match against the <see cref="KnownArmClouds"/> table by Cosmos endpoint suffix.</description></item>
    ///   <item><description>Heuristic fallback: when <paramref name="authorityHost"/> starts with <c>login.</c>,
    ///     construct an <see cref="ArmEnvironment"/> by substituting <c>login.</c> with <c>management.</c>.
    ///     This covers additional sovereign or regional clouds that are not in the SDK's static
    ///     <see cref="ArmEnvironment"/> set (for example new national clouds) and works because the
    ///     <c>resourceManager</c> entries in the ARM metadata document for such clouds follow that
    ///     convention. Note: it does not hold for Azure Public, US Gov, or Germany, but those are
    ///     already handled by the explicit table above.</description></item>
    ///   <item><description>Final fallback: <see cref="ArmEnvironment.AzurePublicCloud"/>.</description></item>
    /// </list>
    /// </summary>
    internal static ArmEnvironment ResolveArmEnvironment(Uri? authorityHost, Uri dataPlaneEndpoint)
    {
        var host = authorityHost?.Host;
        if (!string.IsNullOrEmpty(host))
        {
            foreach (var cloud in KnownArmClouds)
            {
                if (cloud.AuthorityHosts.Any(authorityHost => host.EndsWith(authorityHost, StringComparison.OrdinalIgnoreCase)))
                {
                    return cloud.Environment;
                }
            }
        }

        // Fall back to inspecting the Cosmos endpoint suffix when the user did not
        // pass --authority-host (sovereign-cloud users typically still use the
        // default authority on a sovereign endpoint).
        var endpointHost = dataPlaneEndpoint.Host;
        foreach (var cloud in KnownArmClouds)
        {
            if (cloud.CosmosEndpointSuffixes.Any(suffix => endpointHost.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)))
            {
                return cloud.Environment;
            }
        }

        // Heuristic fallback for unknown / future sovereign clouds: when the user
        // supplied an --authority-host of the form `login.<rest>` and it did not
        // match any known cloud, derive `management.<rest>` as the ARM endpoint.
        // This matches the convention used by the ARM metadata document for
        // sovereign clouds (e.g. login.chinacloudapi.cn -> management.chinacloudapi.cn).
        // The known clouds above (Public / US Gov / Germany) deliberately do not
        // follow this substitution, which is why the explicit table is consulted first.
        if (TryInferArmEnvironmentFromAuthority(host, out var inferred))
        {
            return inferred;
        }

        return ArmEnvironment.AzurePublicCloud;
    }

    private static bool TryInferArmEnvironmentFromAuthority(string? authorityHost, out ArmEnvironment environment)
    {
        const string LoginPrefix = "login.";
        if (!string.IsNullOrEmpty(authorityHost)
            && authorityHost.StartsWith(LoginPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var managementHost = "management." + authorityHost[LoginPrefix.Length..];
            var url = $"https://{managementHost}";
            environment = new ArmEnvironment(new Uri(url), url + "/");
            return true;
        }

        environment = default;
        return false;
    }

    internal static string GetAccountNameFromEndpoint(Uri dataPlaneEndpoint)
    {
        var host = dataPlaneEndpoint.Host;
        var firstDot = host.IndexOf('.', StringComparison.Ordinal);
        return firstDot > 0 ? host[..firstDot] : host;
    }

    public static ArmCosmosContext RequireContext(ArmCosmosContext? context, string commandName)
    {
        if (context == null)
        {
            throw new CommandException(
                commandName,
                MessageService.GetString("error-arm-context-required"));
        }

        return context;
    }

    public static async Task<CosmosDBSqlDatabaseResource> GetDatabaseAsync(ArmCosmosContext context, string databaseName, CancellationToken token)
    {
        var response = await context.Account.GetCosmosDBSqlDatabases().GetIfExistsAsync(databaseName, token);
        if (!response.HasValue || response.Value is null)
        {
            throw new RequestFailedException((int)HttpStatusCode.NotFound, $"Database '{databaseName}' was not found.");
        }

        return response.Value;
    }

    public static async Task<CosmosDBSqlContainerResource> GetContainerAsync(ArmCosmosContext context, string databaseName, string containerName, CancellationToken token)
    {
        var database = await GetDatabaseAsync(context, databaseName, token);
        var response = await database.GetCosmosDBSqlContainers().GetIfExistsAsync(containerName, token);
        if (!response.HasValue || response.Value is null)
        {
            throw new RequestFailedException((int)HttpStatusCode.NotFound, $"Container '{containerName}' was not found in database '{databaseName}'.");
        }

        return response.Value;
    }

    public static async IAsyncEnumerable<CosmosDBSqlDatabaseResource> GetDatabasesAsync(ArmCosmosContext context, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken token = default)
    {
        await foreach (var database in context.Account.GetCosmosDBSqlDatabases().GetAllAsync(token))
        {
            yield return database;
        }
    }

    public static async IAsyncEnumerable<CosmosDBSqlContainerResource> GetContainersAsync(ArmCosmosContext context, string databaseName, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken token = default)
    {
        var database = await GetDatabaseAsync(context, databaseName, token);
        await foreach (var container in database.GetCosmosDBSqlContainers().GetAllAsync(cancellationToken: token))
        {
            yield return container;
        }
    }

    public static async Task<CosmosDBSqlDatabaseResource> CreateDatabaseAsync(ArmCosmosContext context, string databaseName, string? scale, int? maxRu, CancellationToken token)
    {
        var content = new CosmosDBSqlDatabaseCreateOrUpdateContent(
            context.Account.Data.Location,
            new CosmosDBSqlDatabaseResourceInfo(databaseName))
        {
            Options = CreationThroughput.IsSpecified(scale, maxRu)
                ? CreateUpdateConfig(context.Account.Data, scale, maxRu)
                : null,
        };

        var operation = await context.Account.GetCosmosDBSqlDatabases().CreateOrUpdateAsync(WaitUntil.Completed, databaseName, content, token);
        return operation.Value;
    }

    public static async Task<CosmosDBSqlContainerResource> CreateContainerAsync(
        ArmCosmosContext context,
        string databaseName,
        string containerName,
        IReadOnlyList<string> partitionKeyPaths,
        IReadOnlyList<IReadOnlyList<string>>? uniqueKeys,
        CosmosDBIndexingPolicy? indexingPolicy,
        string? scale,
        int? maxRu,
        CancellationToken token)
    {
        var database = await GetDatabaseAsync(context, databaseName, token);
        var resource = new CosmosDBSqlContainerResourceInfo(containerName)
        {
            PartitionKey = new CosmosDBContainerPartitionKey
            {
                Kind = partitionKeyPaths.Count > 1 ? CosmosDBPartitionKind.MultiHash : CosmosDBPartitionKind.Hash,
                Version = partitionKeyPaths.Count > 1 ? 2 : 1,
            },
        };

        foreach (var path in partitionKeyPaths)
        {
            resource.PartitionKey.Paths.Add(path);
        }

        foreach (var constraint in uniqueKeys ?? [])
        {
            var armUniqueKey = new CosmosDBUniqueKey();
            foreach (var path in constraint)
            {
                armUniqueKey.Paths.Add(path);
            }

            resource.UniqueKeys.Add(armUniqueKey);
        }

        if (indexingPolicy is not null)
        {
            resource.IndexingPolicy = indexingPolicy;
        }

        var content = new CosmosDBSqlContainerCreateOrUpdateContent(context.Account.Data.Location, resource)
        {
            Options = CreateUpdateConfig(context.Account.Data, scale, maxRu),
        };

        var containers = database.GetCosmosDBSqlContainers();

        // ARM exposes only create-or-update. This preflight cannot exclude concurrent creators.
        if (uniqueKeys is { Count: > 0 } && (await containers.GetIfExistsAsync(containerName, token)).HasValue)
        {
            throw new ExistingContainerUniqueKeyPolicyException();
        }

        var operation = await containers.CreateOrUpdateAsync(WaitUntil.Completed, containerName, content, token);
        return operation.Value;
    }

    public static async Task DeleteDatabaseAsync(ArmCosmosContext context, string databaseName, CancellationToken token)
    {
        var database = await GetDatabaseAsync(context, databaseName, token);
        await database.DeleteAsync(WaitUntil.Completed, token);
    }

    public static async Task DeleteContainerAsync(ArmCosmosContext context, string databaseName, string containerName, CancellationToken token)
    {
        var container = await GetContainerAsync(context, databaseName, containerName, token);
        await container.DeleteAsync(WaitUntil.Completed, token);
    }

    public static IReadOnlyList<string> GetPartitionKeyPaths(CosmosDBSqlContainerResource container)
    {
        return container.Data.Resource.PartitionKey?.Paths?.ToArray() ?? [];
    }

    public static CosmosDBCreateUpdateConfig? CreateUpdateConfig(CosmosDBAccountData account, string? scale, int? maxRu)
    {
        if (IsServerless(account))
        {
            return CreationThroughput.IsSpecified(scale, maxRu)
                ? throw new ServerlessThroughputNotSupportedException()
                : null;
        }

        var ru = maxRu ?? CreationThroughput.DefaultMaxRu;
        if (CreationThroughput.IsManual(scale))
        {
            return new CosmosDBCreateUpdateConfig
            {
                Throughput = ru,
            };
        }

        return new CosmosDBCreateUpdateConfig
        {
            AutoscaleMaxThroughput = ru,
        };
    }

    internal static bool IsServerless(CosmosDBAccountData account)
    {
        return account.CapacityMode == CapacityMode.Serverless
            || account.Capabilities.Any(capability => string.Equals(capability.Name, "EnableServerless", StringComparison.OrdinalIgnoreCase));
    }

    public static string WriteArmModel<T>(T model)
        where T : IPersistableModel<T>
    {
        return ModelReaderWriter.Write(model, ModelReaderWriterOptions.Json).ToString();
    }

    public static T ReadArmModel<T>(string json)
        where T : IPersistableModel<T>
    {
        var model = ModelReaderWriter.Read<T>(BinaryData.FromString(json), ModelReaderWriterOptions.Json);
        if (model is null)
        {
            throw new InvalidOperationException("Unable to read ARM model JSON.");
        }

        return model;
    }

    private static async Task<ArmCosmosContext> CreateExplicitContextAsync(
        ArmClient armClient,
        Uri dataPlaneEndpoint,
        string subscriptionId,
        string resourceGroupName,
        string accountName,
        CancellationToken token)
    {
        var accountResourceId = CosmosDBAccountResource.CreateResourceIdentifier(subscriptionId, resourceGroupName, accountName);
        var account = armClient.GetCosmosDBAccountResource(accountResourceId);
        var response = await account.GetAsync(token);
        var endpoint = new Uri(response.Value.Data.DocumentEndpoint);
        ValidateEndpoint(dataPlaneEndpoint, endpoint);

        return new ArmCosmosContext(armClient, accountResourceId, subscriptionId, resourceGroupName, accountName, endpoint, response.Value);
    }

    private static async Task<ArmCosmosContext?> DiscoverContextAsync(ArmClient armClient, Uri dataPlaneEndpoint, CancellationToken token)
    {
        await foreach (var subscription in armClient.GetSubscriptions().GetAllAsync(token))
        {
            await foreach (var account in subscription.GetCosmosDBAccountsAsync(token))
            {
                if (!EndpointEquals(dataPlaneEndpoint, new Uri(account.Data.DocumentEndpoint)))
                {
                    continue;
                }

                var id = account.Id;
                return new ArmCosmosContext(
                    armClient,
                    id,
                    id.SubscriptionId ?? string.Empty,
                    id.ResourceGroupName ?? string.Empty,
                    account.Data.Name,
                    new Uri(account.Data.DocumentEndpoint),
                    account);
            }
        }

        return null;
    }

    private static void ValidateEndpoint(Uri dataPlaneEndpoint, Uri armEndpoint)
    {
        if (!EndpointEquals(dataPlaneEndpoint, armEndpoint))
        {
            throw new ShellException(MessageService.GetArgsString(
                "error-arm-context-endpoint-mismatch",
                "armEndpoint",
                armEndpoint.ToString(),
                "dataPlaneEndpoint",
                dataPlaneEndpoint.ToString()));
        }
    }

    private static bool EndpointEquals(Uri left, Uri right)
    {
        return Uri.Compare(left, right, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0;
    }

    private sealed record KnownArmCloud(
        ArmEnvironment Environment,
        IReadOnlyList<string> AuthorityHosts,
        IReadOnlyList<string> CosmosEndpointSuffixes);
}
