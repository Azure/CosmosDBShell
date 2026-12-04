// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

namespace Azure.Data.Cosmos.Shell.Core;

using System.Net;
using System.Runtime.CompilerServices;
using Azure.Data.Cosmos.Shell.Util;
using Microsoft.Azure.Cosmos;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

internal sealed class DataPlaneCosmosResourceOperations(CosmosClient client) : ICosmosResourceOperations
{
    public async IAsyncEnumerable<string> GetDatabaseNamesAsync([EnumeratorCancellation] CancellationToken token)
    {
        using var iterator = client.GetDatabaseQueryIterator<DatabaseProperties>();
        while (iterator.HasMoreResults)
        {
            var page = await iterator.ReadNextAsync(token);
            RequestChargeContext.Record(page.RequestCharge);
            foreach (var database in page)
            {
                yield return database.Id;
            }
        }
    }

    public async IAsyncEnumerable<string> GetContainerNamesAsync(string databaseName, [EnumeratorCancellation] CancellationToken token)
    {
        var database = client.GetDatabase(databaseName);
        using var iterator = database.GetContainerQueryIterator<ContainerProperties>();
        while (iterator.HasMoreResults)
        {
            var page = await iterator.ReadNextAsync(token);
            RequestChargeContext.Record(page.RequestCharge);
            foreach (var container in page)
            {
                yield return container.Id;
            }
        }
    }

    public async Task<bool> DatabaseExistsAsync(string databaseName, CancellationToken token)
    {
        try
        {
            var response = await client.GetDatabase(databaseName).ReadAsync(cancellationToken: token);
            RequestChargeContext.Record(response.RequestCharge);
            return response.StatusCode == HttpStatusCode.OK;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            RequestChargeContext.Record(ex.RequestCharge);
            return false;
        }
    }

    public async Task<bool> ContainerExistsAsync(string databaseName, string containerName, CancellationToken token)
    {
        try
        {
            var response = await client.GetDatabase(databaseName).GetContainer(containerName).ReadContainerAsync(cancellationToken: token);
            RequestChargeContext.Record(response.RequestCharge);
            return response.StatusCode == HttpStatusCode.OK;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            RequestChargeContext.Record(ex.RequestCharge);
            return false;
        }
    }

    public async Task<ResourceCreationResult> CreateDatabaseAsync(string databaseName, string? scale, int? maxRu, CancellationToken token)
    {
        var response = CreationThroughput.IsSpecified(scale, maxRu)
            ? await CreateWithServerlessFallbackAsync(
                scale,
                maxRu,
                throughput => client.CreateDatabaseIfNotExistsAsync(databaseName, throughput, cancellationToken: token))
            : await client.CreateDatabaseIfNotExistsAsync(databaseName, (ThroughputProperties?)null, cancellationToken: token);
        RequestChargeContext.Record(response.RequestCharge);
        if (response.StatusCode == HttpStatusCode.OK && CreationThroughput.IsSpecified(scale, maxRu))
        {
            await ValidateExistingResourceThroughputAsync(
                () => response.Database.ReadThroughputAsync(new RequestOptions(), token));
        }

        return new ResourceCreationResult(response.Database.Id, ToCreationOutcome(response.StatusCode));
    }

    public async Task<ResourceCreationResult> CreateContainerAsync(
        string databaseName,
        string containerName,
        IReadOnlyList<string> partitionKeyPaths,
        IReadOnlyList<IReadOnlyList<string>>? uniqueKeys,
        string? indexPolicyJson,
        string? scale,
        int? maxRu,
        CancellationToken token,
        FullTextPolicy? fullTextPolicy = null)
    {
        var props = BuildContainerProperties(containerName, partitionKeyPaths, uniqueKeys);

        if (!string.IsNullOrWhiteSpace(indexPolicyJson))
        {
            props.IndexingPolicy = ParseIndexingPolicy(indexPolicyJson);
        }

        if (fullTextPolicy is not null)
        {
            props.FullTextPolicy = fullTextPolicy;
        }

        var database = client.GetDatabase(databaseName);
        var response = await CreateWithServerlessFallbackAsync(
            scale,
            maxRu,
            throughput => database.CreateContainerIfNotExistsAsync(props, throughput, cancellationToken: token));
        RequestChargeContext.Record(response.RequestCharge);
        if (response.StatusCode == HttpStatusCode.OK && uniqueKeys is { Count: > 0 })
        {
            throw new ExistingContainerUniqueKeyPolicyException();
        }

        if (response.StatusCode == HttpStatusCode.OK && CreationThroughput.IsSpecified(scale, maxRu))
        {
            await ValidateExistingResourceThroughputAsync(
                () => response.Container.ReadThroughputAsync(new RequestOptions(), token));
        }

        return new ResourceCreationResult(response.Container.Id, ToCreationOutcome(response.StatusCode));
    }

    internal static ContainerProperties BuildContainerProperties(
        string containerName,
        IReadOnlyList<string> partitionKeyPaths,
        IReadOnlyList<IReadOnlyList<string>>? uniqueKeys)
    {
        var properties = partitionKeyPaths.Count > 1
            ? new ContainerProperties(containerName, partitionKeyPaths.ToList())
            : new ContainerProperties(containerName, partitionKeyPaths[0]);

        foreach (var constraint in uniqueKeys ?? [])
        {
            var key = new UniqueKey();
            foreach (var path in constraint)
            {
                key.Paths.Add(path);
            }

            properties.UniqueKeyPolicy.UniqueKeys.Add(key);
        }

        return properties;
    }

    public async Task DeleteDatabaseAsync(string databaseName, CancellationToken token)
    {
        var response = await client.GetDatabase(databaseName).DeleteAsync(cancellationToken: token);
        RequestChargeContext.Record(response.RequestCharge);
    }

    public async Task DeleteContainerAsync(string databaseName, string containerName, CancellationToken token)
    {
        var response = await client.GetDatabase(databaseName).GetContainer(containerName).DeleteContainerAsync(cancellationToken: token);
        RequestChargeContext.Record(response.RequestCharge);
    }

    public async Task<IReadOnlyList<string>> GetPartitionKeyPathsAsync(string databaseName, string containerName, CancellationToken token)
    {
        var response = await client.GetDatabase(databaseName).GetContainer(containerName).ReadContainerAsync(cancellationToken: token);
        RequestChargeContext.Record(response.RequestCharge);
        var properties = response.Resource;
        if (properties == null)
        {
            return [];
        }

        if (properties.PartitionKeyPaths is { Count: > 0 } paths)
        {
            return [.. paths];
        }

        return string.IsNullOrEmpty(properties.PartitionKeyPath) ? [] : [properties.PartitionKeyPath];
    }

    public async Task<ContainerSettingsView> GetContainerSettingsAsync(string databaseName, string containerName, CancellationToken token)
    {
        var container = client.GetDatabase(databaseName).GetContainer(containerName);
        using var dpResponse = await container.ReadContainerStreamAsync(cancellationToken: token);
        dpResponse.EnsureSuccessStatusCode();
        RequestChargeContext.Record(dpResponse.Headers.RequestCharge);
        if (dpResponse.Content is null)
        {
            throw new ShellException(MessageService.GetString("error-unable_to_read_container"));
        }

        using var streamReader = new StreamReader(dpResponse.Content);
        using var jsonReader = new JsonTextReader(streamReader) { DateParseHandling = DateParseHandling.None };
        var resource = await JObject.LoadAsync(jsonReader, token);
        var properties = resource.ToObject<ContainerProperties>()
            ?? throw new ShellException(MessageService.GetString("error-unable_to_read_container"));
        int? dpMin = null;
        int? dpMax = null;
        ThroughputAvailability dpAvailability = ThroughputAvailability.Available;
        string? dpError = null;
        try
        {
            var throughputResponse = await container.ReadThroughputAsync(new RequestOptions(), token);
            RequestChargeContext.Record(throughputResponse.RequestCharge);
            dpMin = throughputResponse.MinThroughput;
            dpMax = throughputResponse.Resource?.AutoscaleMaxThroughput ?? throughputResponse.Resource?.Throughput ?? dpMin;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            RequestChargeContext.Record(ex.RequestCharge);
            dpAvailability = ThroughputAvailability.NotConfigured;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.BadRequest && ThroughputErrors.IsServerlessThroughputError(ex.Message))
        {
            RequestChargeContext.Record(ex.RequestCharge);
            dpAvailability = ThroughputAvailability.Serverless;
        }
        catch (Exception ex)
        {
            RequestChargeContext.Record(RequestChargeContext.GetCosmosExceptionCharge(ex));
            dpAvailability = ThroughputAvailability.Unavailable;
            dpError = ex.Message;
        }

        string? geospatialType = properties.GeospatialConfig?.GeospatialType switch
        {
            GeospatialType.Geography => "Geography",
            GeospatialType.Geometry => "Geometry",
            _ => null,
        };

        ContainerFullTextPolicyView? fullTextView = null;
        if (properties.FullTextPolicy is { } fullTextPolicy)
        {
            var paths = fullTextPolicy.FullTextPaths is null
                ? Array.Empty<ContainerFullTextPathView>()
                : fullTextPolicy.FullTextPaths.Select(p => new ContainerFullTextPathView(p.Path, p.Language)).ToArray();
            fullTextView = new ContainerFullTextPolicyView(fullTextPolicy.DefaultLanguage, paths);
        }

        ContainerIndexingPolicyView? indexingView = null;
        if (properties.IndexingPolicy is { } indexingPolicy)
        {
            indexingView = new ContainerIndexingPolicyView(
                indexingPolicy.IndexingMode.ToString(),
                indexingPolicy.Automatic,
                indexingPolicy.IncludedPaths?.Count ?? 0,
                indexingPolicy.ExcludedPaths?.Count ?? 0,
                indexingPolicy.CompositeIndexes?.Count ?? 0,
                indexingPolicy.SpatialIndexes?.Count ?? 0,
                indexingPolicy.VectorIndexes?.Count ?? 0);
        }

        // The SDK getter creates an empty policy if the service omitted it.
        var uniqueKeyPolicy = ContainerUniqueKeyPolicyView.FromResource(resource);
        return new ContainerSettingsView(
            properties.Id,
            properties.PartitionKeyPaths?.ToArray() ?? (properties.PartitionKeyPath != null ? [properties.PartitionKeyPath] : []),
            properties.AnalyticalStoreTimeToLiveInSeconds,
            dpMin,
            dpMax,
            dpAvailability,
            dpError,
            geospatialType,
            fullTextView,
            indexingView,
            uniqueKeyPolicy);
    }

    public async Task<string> GetIndexingPolicyJsonAsync(string databaseName, string containerName, CancellationToken token)
    {
        var response = await client.GetDatabase(databaseName).GetContainer(containerName).ReadContainerAsync(cancellationToken: token);
        RequestChargeContext.Record(response.RequestCharge);
        var properties = GetContainerPropertiesOrThrow(response);
        var policy = properties.IndexingPolicy
            ?? throw new IndexPolicyMissingException();
        return SerializeIndexingPolicy(policy);
    }

    public async Task<string> ReplaceIndexingPolicyAsync(string databaseName, string containerName, string indexPolicyJson, CancellationToken token)
    {
        var container = client.GetDatabase(databaseName).GetContainer(containerName);
        var current = await container.ReadContainerAsync(cancellationToken: token);
        RequestChargeContext.Record(current.RequestCharge);
        var props = GetContainerPropertiesOrThrow(current);
        var policy = ParseIndexingPolicy(indexPolicyJson);
        props.IndexingPolicy = policy;
        var replaced = await container.ReplaceContainerAsync(props, cancellationToken: token);
        RequestChargeContext.Record(replaced.RequestCharge);
        return SerializeIndexingPolicy(replaced.Resource?.IndexingPolicy ?? policy);
    }

    public async Task<ContainerTtlView> GetTimeToLiveAsync(string databaseName, string containerName, CancellationToken token)
    {
        var response = await client.GetDatabase(databaseName).GetContainer(containerName).ReadContainerAsync(cancellationToken: token);
        RequestChargeContext.Record(response.RequestCharge);
        var props = GetContainerPropertiesOrThrow(response);
        return new ContainerTtlView(props.DefaultTimeToLive);
    }

    public async Task<ContainerTtlView> ReplaceTimeToLiveAsync(string databaseName, string containerName, int? defaultTimeToLive, CancellationToken token)
    {
        var container = client.GetDatabase(databaseName).GetContainer(containerName);
        var current = await container.ReadContainerAsync(cancellationToken: token);
        RequestChargeContext.Record(current.RequestCharge);
        var props = GetContainerPropertiesOrThrow(current);
        props.DefaultTimeToLive = defaultTimeToLive;
        var replaced = await container.ReplaceContainerAsync(props, cancellationToken: token);
        RequestChargeContext.Record(replaced.RequestCharge);
        var updated = GetContainerPropertiesOrThrow(replaced);
        return new ContainerTtlView(updated.DefaultTimeToLive);
    }

    public async Task<ContainerAnalyticalTtlView> GetAnalyticalTimeToLiveAsync(string databaseName, string containerName, CancellationToken token)
    {
        var response = await client.GetDatabase(databaseName).GetContainer(containerName).ReadContainerAsync(cancellationToken: token);
        RequestChargeContext.Record(response.RequestCharge);
        var props = GetContainerPropertiesOrThrow(response);
        return new ContainerAnalyticalTtlView(props.AnalyticalStoreTimeToLiveInSeconds);
    }

    public async Task<ContainerAnalyticalTtlView> ReplaceAnalyticalTimeToLiveAsync(string databaseName, string containerName, int? analyticalTimeToLive, CancellationToken token)
    {
        var container = client.GetDatabase(databaseName).GetContainer(containerName);
        var current = await container.ReadContainerAsync(cancellationToken: token);
        RequestChargeContext.Record(current.RequestCharge);
        var props = GetContainerPropertiesOrThrow(current);
        props.AnalyticalStoreTimeToLiveInSeconds = analyticalTimeToLive;
        var replaced = await container.ReplaceContainerAsync(props, cancellationToken: token);
        RequestChargeContext.Record(replaced.RequestCharge);
        var updated = GetContainerPropertiesOrThrow(replaced);
        return new ContainerAnalyticalTtlView(updated.AnalyticalStoreTimeToLiveInSeconds);
    }

    public async Task<ConflictResolutionView> GetConflictResolutionPolicyAsync(string databaseName, string containerName, CancellationToken token)
    {
        var response = await client.GetDatabase(databaseName).GetContainer(containerName).ReadContainerAsync(cancellationToken: token);
        RequestChargeContext.Record(response.RequestCharge);
        var props = GetContainerPropertiesOrThrow(response);
        return ToConflictResolutionView(props.ConflictResolutionPolicy);
    }

    public async Task<ConflictResolutionView> ReplaceConflictResolutionPolicyAsync(string databaseName, string containerName, ConflictResolutionUpdate update, CancellationToken token)
    {
        var container = client.GetDatabase(databaseName).GetContainer(containerName);
        var current = await container.ReadContainerAsync(cancellationToken: token);
        RequestChargeContext.Record(current.RequestCharge);
        var props = GetContainerPropertiesOrThrow(current);
        props.ConflictResolutionPolicy = BuildConflictResolutionPolicy(update);
        var replaced = await container.ReplaceContainerAsync(props, cancellationToken: token);
        RequestChargeContext.Record(replaced.RequestCharge);
        var updated = GetContainerPropertiesOrThrow(replaced);
        return ToConflictResolutionView(updated.ConflictResolutionPolicy);
    }

    public async Task<ThroughputView> GetThroughputAsync(string databaseName, string? containerName, CancellationToken token)
    {
        bool isContainer = !string.IsNullOrEmpty(containerName);
        string scope = isContainer ? "container" : "database";
        string resourceName = isContainer ? containerName! : databaseName;
        try
        {
            var throughputResponse = !isContainer
                ? await client.GetDatabase(databaseName).ReadThroughputAsync(new RequestOptions(), token)
                : await client.GetDatabase(databaseName).GetContainer(containerName).ReadThroughputAsync(new RequestOptions(), token);
            RequestChargeContext.Record(throughputResponse.RequestCharge);
            return BuildThroughputView(scope, resourceName, throughputResponse);
        }
        catch (CosmosException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            RequestChargeContext.Record(ex.RequestCharge);
            return new ThroughputView(scope, resourceName, false, null, null, null, ThroughputAvailability.NotConfigured, null);
        }
    }

    public async Task<ThroughputView> ReplaceThroughputAsync(string databaseName, string? containerName, ThroughputUpdate update, CancellationToken token)
    {
        bool isContainer = !string.IsNullOrEmpty(containerName);
        string scope = isContainer ? "container" : "database";
        string resourceName = isContainer ? containerName! : databaseName;

        ThroughputResponse currentResponse;
        try
        {
            currentResponse = !isContainer
                ? await client.GetDatabase(databaseName).ReadThroughputAsync(new RequestOptions(), token)
                : await client.GetDatabase(databaseName).GetContainer(containerName).ReadThroughputAsync(new RequestOptions(), token);
            RequestChargeContext.Record(currentResponse.RequestCharge);
        }
        catch (CosmosException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            throw new ThroughputNotConfiguredException(resourceName, ex);
        }

        // The data-plane SDK can only change the value within the current mode; it
        // cannot migrate between manual and autoscale. Detect that up front and fail
        // with a clear error instead of silently leaving the mode unchanged.
        bool currentIsAutoscale = currentResponse.Resource?.AutoscaleMaxThroughput is not null;
        if (currentIsAutoscale != update.IsAutoscale)
        {
            throw new ThroughputModeSwitchNotSupportedException(resourceName, update.IsAutoscale);
        }

        var properties = update.IsAutoscale
            ? ThroughputProperties.CreateAutoscaleThroughput(update.Throughput)
            : ThroughputProperties.CreateManualThroughput(update.Throughput);
        try
        {
            var throughputResponse = !isContainer
                ? await client.GetDatabase(databaseName).ReplaceThroughputAsync(properties, cancellationToken: token)
                : await client.GetDatabase(databaseName).GetContainer(containerName).ReplaceThroughputAsync(properties, cancellationToken: token);
            RequestChargeContext.Record(throughputResponse.RequestCharge);
            return BuildThroughputView(scope, resourceName, throughputResponse);
        }
        catch (CosmosException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            throw new ThroughputNotConfiguredException(resourceName, ex);
        }
    }

    public Task<ThroughputBucketsView> GetThroughputBucketsAsync(string databaseName, string containerName, CancellationToken token) =>
        throw new ThroughputBucketsNotSupportedException();

    public Task<ThroughputBucketsView> SetThroughputBucketAsync(string databaseName, string containerName, int bucketId, int maxThroughputPercentage, CancellationToken token) =>
        throw new ThroughputBucketsNotSupportedException();

    public Task<ThroughputBucketsView> ClearThroughputBucketAsync(string databaseName, string containerName, int bucketId, CancellationToken token) =>
        throw new ThroughputBucketsNotSupportedException();

    private static ThroughputView BuildThroughputView(string scope, string resourceName, ThroughputResponse response)
    {
        var resource = response.Resource;
        int? autoscaleMax = resource?.AutoscaleMaxThroughput;
        bool isAutoscale = autoscaleMax.HasValue;

        // The SDK's IsReplacePending getter throws on unrecognized header values.
        bool? isReplacePending = bool.TryParse(response.Headers?["x-ms-offer-replace-pending"], out var pending) ? pending : null;
        return new ThroughputView(
            scope,
            resourceName,
            isAutoscale,
            resource?.Throughput,
            autoscaleMax,
            response.MinThroughput,
            ThroughputAvailability.Available,
            null,
            isReplacePending);
    }

    private static ContainerProperties GetContainerPropertiesOrThrow(ContainerResponse response)
    {
        return response.Resource ?? throw new ShellException(MessageService.GetString("error-unable_to_read_container"));
    }

    private static ResourceCreationOutcome ToCreationOutcome(HttpStatusCode status) =>
        status == HttpStatusCode.Created ? ResourceCreationOutcome.Created : ResourceCreationOutcome.Existing;

    internal static IndexingPolicy ParseIndexingPolicy(string indexPolicyJson)
    {
        try
        {
            return JsonConvert.DeserializeObject<IndexingPolicy>(indexPolicyJson)
                ?? throw new InvalidIndexingPolicyJsonException();
        }
        catch (Newtonsoft.Json.JsonException ex)
        {
            throw new InvalidIndexingPolicyJsonException(ex);
        }
    }

    internal static string SerializeIndexingPolicy(IndexingPolicy policy) =>
        JsonConvert.SerializeObject(policy, Formatting.Indented);

    private static ConflictResolutionView ToConflictResolutionView(ConflictResolutionPolicy? policy)
    {
        if (policy is null)
        {
            return new ConflictResolutionView(ConflictResolutionMode.LastWriterWins.ToString(), "/_ts", null);
        }

        bool isCustom = policy.Mode == ConflictResolutionMode.Custom;
        return new ConflictResolutionView(
            policy.Mode.ToString(),
            isCustom ? null : (NullIfEmpty(policy.ResolutionPath) ?? "/_ts"),
            isCustom ? NullIfEmpty(policy.ResolutionProcedure) : null);
    }

    private static ConflictResolutionPolicy BuildConflictResolutionPolicy(ConflictResolutionUpdate update)
    {
        if (string.Equals(update.Mode, "custom", StringComparison.OrdinalIgnoreCase))
        {
            return new ConflictResolutionPolicy
            {
                Mode = ConflictResolutionMode.Custom,
                ResolutionProcedure = update.ResolutionProcedure ?? string.Empty,
            };
        }

        return new ConflictResolutionPolicy
        {
            Mode = ConflictResolutionMode.LastWriterWins,
            ResolutionPath = update.ResolutionPath ?? string.Empty,
        };
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    private static async Task ValidateExistingResourceThroughputAsync(Func<Task<ThroughputResponse>> readThroughput)
    {
        try
        {
            var response = await readThroughput();
            RequestChargeContext.Record(response.RequestCharge);
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.BadRequest && ThroughputErrors.IsServerlessThroughputError(ex.Message))
        {
            throw new ServerlessThroughputNotSupportedException(ex);
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            // Provisioned resources without dedicated throughput have no offer to read.
            RequestChargeContext.Record(ex.RequestCharge);
        }
    }

    // The data plane cannot read the capacity mode, so serverless is detected from the service's rejection.
    internal static async Task<T> CreateWithServerlessFallbackAsync<T>(string? scale, int? maxRu, Func<ThroughputProperties?, Task<T>> create)
    {
        try
        {
            return await create(CreationThroughput.CreateProperties(scale, maxRu));
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.BadRequest && ThroughputErrors.IsServerlessCreationThroughputError(ex.Message))
        {
            if (CreationThroughput.IsSpecified(scale, maxRu))
            {
                throw new ServerlessThroughputNotSupportedException(ex);
            }

            RequestChargeContext.Record(ex.RequestCharge);
            return await create(null);
        }
    }
}