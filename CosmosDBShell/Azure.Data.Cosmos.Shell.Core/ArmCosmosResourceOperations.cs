// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

namespace Azure.Data.Cosmos.Shell.Core;

using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using Azure.Data.Cosmos.Shell.Util;
using global::Azure;
using global::Azure.ResourceManager.CosmosDB.Models;
using Newtonsoft.Json.Linq;

internal sealed class ArmCosmosResourceOperations(ArmCosmosContext context) : ICosmosResourceOperations
{
    public async IAsyncEnumerable<string> GetDatabaseNamesAsync([EnumeratorCancellation] CancellationToken token)
    {
        await foreach (var database in CosmosArmResourceProvider.GetDatabasesAsync(context, token))
        {
            token.ThrowIfCancellationRequested();
            yield return database.Data.Resource.DatabaseName;
        }
    }

    public async IAsyncEnumerable<string> GetContainerNamesAsync(string databaseName, [EnumeratorCancellation] CancellationToken token)
    {
        await foreach (var container in CosmosArmResourceProvider.GetContainersAsync(context, databaseName, token))
        {
            token.ThrowIfCancellationRequested();
            yield return container.Data.Resource.ContainerName;
        }
    }

    public async Task<bool> DatabaseExistsAsync(string databaseName, CancellationToken token)
    {
        try
        {
            await CosmosArmResourceProvider.GetDatabaseAsync(context, databaseName, token);
            return true;
        }
        catch (RequestFailedException ex) when (ex.Status == (int)HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public async Task<bool> ContainerExistsAsync(string databaseName, string containerName, CancellationToken token)
    {
        try
        {
            await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName, token);
            return true;
        }
        catch (RequestFailedException ex) when (ex.Status == (int)HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public async Task<ResourceCreationResult> CreateDatabaseAsync(string databaseName, string? scale, int? maxRu, CancellationToken token)
    {
        var resource = await CosmosArmResourceProvider.CreateDatabaseAsync(context, databaseName, scale, maxRu, token);
        return new ResourceCreationResult(resource.Data.Resource.DatabaseName, ResourceCreationOutcome.CreatedOrUpdated);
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
        Microsoft.Azure.Cosmos.FullTextPolicy? fullTextPolicy = null)
    {
        if (fullTextPolicy is not null)
        {
            throw new NotSupportedException(MessageService.GetString("command-mkcon-error-full-text-policy-arm"));
        }

        CosmosDBIndexingPolicy? parsedIndex = null;
        if (!string.IsNullOrWhiteSpace(indexPolicyJson))
        {
            try
            {
                parsedIndex = CosmosArmResourceProvider.ReadArmModel<CosmosDBIndexingPolicy>(indexPolicyJson);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw new InvalidIndexingPolicyJsonException(ex);
            }
        }

        var resource = await CosmosArmResourceProvider.CreateContainerAsync(context, databaseName, containerName, partitionKeyPaths, uniqueKeys, parsedIndex, scale, maxRu, token);
        return new ResourceCreationResult(resource.Data.Resource.ContainerName, ResourceCreationOutcome.CreatedOrUpdated);
    }

    public Task DeleteDatabaseAsync(string databaseName, CancellationToken token)
    {
        return CosmosArmResourceProvider.DeleteDatabaseAsync(context, databaseName, token);
    }

    public Task DeleteContainerAsync(string databaseName, string containerName, CancellationToken token)
    {
        return CosmosArmResourceProvider.DeleteContainerAsync(context, databaseName, containerName, token);
    }

    public async Task<IReadOnlyList<string>> GetPartitionKeyPathsAsync(string databaseName, string containerName, CancellationToken token)
    {
        var resource = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName, token);
        return CosmosArmResourceProvider.GetPartitionKeyPaths(resource);
    }

    public async Task<ContainerSettingsView> GetContainerSettingsAsync(string databaseName, string containerName, CancellationToken token)
    {
        var resource = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName, token);
        int? min = null;
        int? max = null;
        ThroughputAvailability throughputAvailability = ThroughputAvailability.Available;
        string? throughputError = null;
        try
        {
            var throughputResponse = await resource.GetCosmosDBSqlContainerThroughputSetting().GetAsync(token);
            var throughput = throughputResponse.Value.Data.Resource;
            min = int.TryParse(throughput.MinimumThroughput, out var parsedMin) ? parsedMin : null;
            max = throughput.AutoscaleSettings?.MaxThroughput ?? throughput.Throughput ?? min;
        }
        catch (RequestFailedException ex) when (ex.Status == (int)HttpStatusCode.NotFound)
        {
            throughputAvailability = ThroughputAvailability.NotConfigured;
        }
        catch (RequestFailedException ex) when (ex.Status == (int)HttpStatusCode.BadRequest && ThroughputErrors.IsServerlessThroughputError(ex.Message))
        {
            throughputAvailability = ThroughputAvailability.Serverless;
        }
        catch (Exception ex)
        {
            throughputAvailability = ThroughputAvailability.Unavailable;
            throughputError = ex.Message;
        }

        var armResource = resource.Data.Resource;
        ContainerFullTextPolicyView? fullTextView = null;
        if (armResource.FullTextPolicy is { } fullTextPolicy)
        {
            fullTextView = new ContainerFullTextPolicyView(
                fullTextPolicy.DefaultLanguage,
                fullTextPolicy.FullTextPaths.Select(p => new ContainerFullTextPathView(p.Path, p.Language)).ToArray());
        }

        ContainerIndexingPolicyView? indexingView = null;
        if (armResource.IndexingPolicy is { } indexingPolicy)
        {
            indexingView = new ContainerIndexingPolicyView(
                indexingPolicy.IndexingMode?.ToString() ?? string.Empty,
                indexingPolicy.IsAutomatic ?? false,
                indexingPolicy.IncludedPaths?.Count ?? 0,
                indexingPolicy.ExcludedPaths?.Count ?? 0,
                indexingPolicy.CompositeIndexes?.Count ?? 0,
                indexingPolicy.SpatialIndexes?.Count ?? 0,
                indexingPolicy.VectorIndexes?.Count ?? 0);
        }

        return new ContainerSettingsView(
            armResource.ContainerName,
            armResource.PartitionKey?.Paths?.ToArray() ?? [],
            armResource.AnalyticalStorageTtl,
            min,
            max,
            throughputAvailability,
            throughputError,
            GeospatialType: null,
            FullTextPolicy: fullTextView,
            IndexingPolicy: indexingView,
            UniqueKeyPolicy: ContainerUniqueKeyPolicyView.FromResource(JObject.Parse(CosmosArmResourceProvider.WriteArmModel(armResource))));
    }

    public async Task<string> GetIndexingPolicyJsonAsync(string databaseName, string containerName, CancellationToken token)
    {
        var resource = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName, token);
        var indexingPolicy = resource.Data.Resource.IndexingPolicy
            ?? throw new IndexPolicyMissingException();
        return CosmosResourceJson.IndentJson(CosmosArmResourceProvider.WriteArmModel(indexingPolicy));
    }

    public async Task<string> ReplaceIndexingPolicyAsync(string databaseName, string containerName, string indexPolicyJson, CancellationToken token)
    {
        var resource = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName, token);
        CosmosDBIndexingPolicy indexingPolicy;
        try
        {
            indexingPolicy = CosmosArmResourceProvider.ReadArmModel<CosmosDBIndexingPolicy>(indexPolicyJson);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new InvalidIndexingPolicyJsonException(ex);
        }

        var data = resource.Data.Resource;
        data.IndexingPolicy = indexingPolicy;
        var content = new CosmosDBSqlContainerCreateOrUpdateContent(resource.Data.Location, data);
        var response = await resource.UpdateAsync(WaitUntil.Completed, content, token);
        var updated = response.Value.Data.Resource.IndexingPolicy;
        return CosmosResourceJson.IndentJson(CosmosArmResourceProvider.WriteArmModel(updated));
    }

    public async Task<ContainerTtlView> GetTimeToLiveAsync(string databaseName, string containerName, CancellationToken token)
    {
        var resource = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName, token);
        return new ContainerTtlView(resource.Data.Resource.DefaultTtl);
    }

    public async Task<ContainerTtlView> ReplaceTimeToLiveAsync(string databaseName, string containerName, int? defaultTimeToLive, CancellationToken token)
    {
        var resource = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName, token);
        var data = resource.Data.Resource;
        data.DefaultTtl = defaultTimeToLive;
        var content = new CosmosDBSqlContainerCreateOrUpdateContent(resource.Data.Location, data);
        var response = await resource.UpdateAsync(WaitUntil.Completed, content, token);
        return new ContainerTtlView(response.Value.Data.Resource.DefaultTtl);
    }

    public async Task<ContainerAnalyticalTtlView> GetAnalyticalTimeToLiveAsync(string databaseName, string containerName, CancellationToken token)
    {
        var resource = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName, token);
        return new ContainerAnalyticalTtlView(resource.Data.Resource.AnalyticalStorageTtl);
    }

    public async Task<ContainerAnalyticalTtlView> ReplaceAnalyticalTimeToLiveAsync(string databaseName, string containerName, int? analyticalTimeToLive, CancellationToken token)
    {
        var resource = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName, token);
        var data = resource.Data.Resource;
        data.AnalyticalStorageTtl = analyticalTimeToLive;
        var content = new CosmosDBSqlContainerCreateOrUpdateContent(resource.Data.Location, data);
        var response = await resource.UpdateAsync(WaitUntil.Completed, content, token);
        return new ContainerAnalyticalTtlView(response.Value.Data.Resource.AnalyticalStorageTtl);
    }

    public async Task<ConflictResolutionView> GetConflictResolutionPolicyAsync(string databaseName, string containerName, CancellationToken token)
    {
        var resource = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName, token);
        return ToConflictResolutionView(resource.Data.Resource.ConflictResolutionPolicy);
    }

    public async Task<ConflictResolutionView> ReplaceConflictResolutionPolicyAsync(string databaseName, string containerName, ConflictResolutionUpdate update, CancellationToken token)
    {
        var resource = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName, token);
        var data = resource.Data.Resource;
        data.ConflictResolutionPolicy = BuildConflictResolutionPolicy(update);
        var content = new CosmosDBSqlContainerCreateOrUpdateContent(resource.Data.Location, data);
        var response = await resource.UpdateAsync(WaitUntil.Completed, content, token);
        return ToConflictResolutionView(response.Value.Data.Resource.ConflictResolutionPolicy);
    }

    public async Task<ThroughputView> GetThroughputAsync(string databaseName, string? containerName, CancellationToken token)
    {
        bool isContainer = !string.IsNullOrEmpty(containerName);
        string scope = isContainer ? "container" : "database";
        string resourceName = isContainer ? containerName! : databaseName;
        try
        {
            ThroughputSettingsResourceInfo info;
            if (!isContainer)
            {
                var database = await CosmosArmResourceProvider.GetDatabaseAsync(context, databaseName, token);
                var response = await database.GetCosmosDBSqlDatabaseThroughputSetting().GetAsync(token);
                info = response.Value.Data.Resource;
            }
            else
            {
                var container = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName!, token);
                var response = await container.GetCosmosDBSqlContainerThroughputSetting().GetAsync(token);
                info = response.Value.Data.Resource;
            }

            return BuildThroughputView(scope, resourceName, info);
        }
        catch (RequestFailedException ex) when (ex.Status == (int)HttpStatusCode.NotFound)
        {
            return new ThroughputView(scope, resourceName, false, null, null, null, ThroughputAvailability.NotConfigured, null);
        }
    }

    public async Task<ThroughputView> ReplaceThroughputAsync(string databaseName, string? containerName, ThroughputUpdate update, CancellationToken token)
    {
        bool isContainer = !string.IsNullOrEmpty(containerName);
        string scope = isContainer ? "container" : "database";
        string resourceName = isContainer ? containerName! : databaseName;
        var resourceInfo = update.IsAutoscale
            ? new ThroughputSettingsResourceInfo { AutoscaleSettings = new AutoscaleSettingsResourceInfo(update.Throughput) }
            : new ThroughputSettingsResourceInfo { Throughput = update.Throughput };
        var data = new ThroughputSettingsUpdateData(context.Account.Data.Location, resourceInfo);
        try
        {
            ThroughputSettingsResourceInfo info;
            if (!isContainer)
            {
                var database = await CosmosArmResourceProvider.GetDatabaseAsync(context, databaseName, token);
                var setting = database.GetCosmosDBSqlDatabaseThroughputSetting();
                var current = await setting.GetAsync(token);
                if (IsAutoscale(current.Value.Data.Resource) != update.IsAutoscale)
                {
                    if (update.IsAutoscale)
                    {
                        await setting.MigrateSqlDatabaseToAutoscaleAsync(WaitUntil.Completed, token);
                    }
                    else
                    {
                        await setting.MigrateSqlDatabaseToManualThroughputAsync(WaitUntil.Completed, token);
                    }
                }

                var operation = await setting.CreateOrUpdateAsync(WaitUntil.Completed, data, token);
                info = operation.Value.Data.Resource;
            }
            else
            {
                var container = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName!, token);
                var setting = container.GetCosmosDBSqlContainerThroughputSetting();
                var current = await setting.GetAsync(token);
                if (IsAutoscale(current.Value.Data.Resource) != update.IsAutoscale)
                {
                    if (update.IsAutoscale)
                    {
                        await setting.MigrateSqlContainerToAutoscaleAsync(WaitUntil.Completed, token);
                    }
                    else
                    {
                        await setting.MigrateSqlContainerToManualThroughputAsync(WaitUntil.Completed, token);
                    }
                }

                var operation = await setting.CreateOrUpdateAsync(WaitUntil.Completed, data, token);
                info = operation.Value.Data.Resource;
            }

            return BuildThroughputView(scope, resourceName, info);
        }
        catch (RequestFailedException ex) when (ex.Status is (int)HttpStatusCode.NotFound or (int)HttpStatusCode.BadRequest)
        {
            throw new ThroughputNotConfiguredException(resourceName, ex);
        }
    }

    public async Task<ThroughputBucketsView> GetThroughputBucketsAsync(string databaseName, string containerName, CancellationToken token)
    {
        var container = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName, token);
        try
        {
            var response = await container.GetCosmosDBSqlContainerThroughputSetting().GetAsync(token);
            return BuildBucketsView(containerName, response.Value.Data.Resource);
        }
        catch (RequestFailedException ex) when (ex.Status is (int)HttpStatusCode.NotFound or (int)HttpStatusCode.BadRequest)
        {
            throw new ThroughputNotConfiguredException(containerName, ex);
        }
    }

    public Task<ThroughputBucketsView> SetThroughputBucketAsync(string databaseName, string containerName, int bucketId, int maxThroughputPercentage, CancellationToken token) =>
        this.UpdateBucketsAsync(databaseName, containerName, bucketId, maxThroughputPercentage, token);

    public Task<ThroughputBucketsView> ClearThroughputBucketAsync(string databaseName, string containerName, int bucketId, CancellationToken token) =>
        this.UpdateBucketsAsync(databaseName, containerName, bucketId, null, token);

    private static bool IsAutoscale(ThroughputSettingsResourceInfo info) => info.AutoscaleSettings?.MaxThroughput != null;

    private static ThroughputBucketsView BuildBucketsView(string resourceName, ThroughputSettingsResourceInfo info)
    {
        int? autoscaleMax = info.AutoscaleSettings?.MaxThroughput;
        var buckets = info.ThroughputBuckets
            .Select(bucket => new ThroughputBucketView(bucket.Id, bucket.MaxThroughputPercentage))
            .OrderBy(bucket => bucket.Id)
            .ToList();
        return new ThroughputBucketsView(resourceName, autoscaleMax.HasValue, info.Throughput, autoscaleMax, buckets);
    }

    private static ConflictResolutionView ToConflictResolutionView(ConflictResolutionPolicy? policy)
    {
        if (policy is null)
        {
            return new ConflictResolutionView(ConflictResolutionMode.LastWriterWins.ToString(), "/_ts", null);
        }

        bool isCustom = policy.Mode == ConflictResolutionMode.Custom;
        return new ConflictResolutionView(
            (policy.Mode ?? ConflictResolutionMode.LastWriterWins).ToString(),
            isCustom ? null : (NullIfEmpty(policy.ConflictResolutionPath) ?? "/_ts"),
            isCustom ? NullIfEmpty(policy.ConflictResolutionProcedure) : null);
    }

    private static ConflictResolutionPolicy BuildConflictResolutionPolicy(ConflictResolutionUpdate update)
    {
        if (string.Equals(update.Mode, "custom", StringComparison.OrdinalIgnoreCase))
        {
            return new ConflictResolutionPolicy
            {
                Mode = ConflictResolutionMode.Custom,
                ConflictResolutionProcedure = update.ResolutionProcedure ?? string.Empty,
            };
        }

        return new ConflictResolutionPolicy
        {
            Mode = ConflictResolutionMode.LastWriterWins,
            ConflictResolutionPath = update.ResolutionPath ?? string.Empty,
        };
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    private static ThroughputView BuildThroughputView(string scope, string resourceName, ThroughputSettingsResourceInfo info)
    {
        int? min = int.TryParse(info.MinimumThroughput, out var parsedMin) ? parsedMin : null;
        int? autoscaleMax = info.AutoscaleSettings?.MaxThroughput;
        bool isAutoscale = autoscaleMax.HasValue;
        return new ThroughputView(
            scope,
            resourceName,
            isAutoscale,
            info.Throughput,
            autoscaleMax,
            min,
            ThroughputAvailability.Available,
            null,
            bool.TryParse(info.OfferReplacePending, out var pending) ? pending : null);
    }

    private async Task<ThroughputBucketsView> UpdateBucketsAsync(string databaseName, string containerName, int bucketId, int? maxThroughputPercentage, CancellationToken token)
    {
        var container = await CosmosArmResourceProvider.GetContainerAsync(context, databaseName, containerName, token);
        var setting = container.GetCosmosDBSqlContainerThroughputSetting();

        ThroughputSettingsResourceInfo current;
        try
        {
            var response = await setting.GetAsync(token);
            current = response.Value.Data.Resource;
        }
        catch (RequestFailedException ex) when (ex.Status is (int)HttpStatusCode.NotFound or (int)HttpStatusCode.BadRequest)
        {
            throw new ThroughputNotConfiguredException(containerName, ex);
        }

        // Buckets ride along with the throughput resource, so the update payload must carry
        // the current provisioning (manual RU/s or autoscale max) or the service would
        // reject it. Rebuild the bucket list, replacing or removing only the target id.
        var resourceInfo = IsAutoscale(current)
            ? new ThroughputSettingsResourceInfo { AutoscaleSettings = new AutoscaleSettingsResourceInfo(current.AutoscaleSettings!.MaxThroughput) }
            : new ThroughputSettingsResourceInfo { Throughput = current.Throughput };

        foreach (var existing in current.ThroughputBuckets.Where(existing => existing.Id != bucketId))
        {
            resourceInfo.ThroughputBuckets.Add(new CosmosDBThroughputBucket(existing.Id, existing.MaxThroughputPercentage));
        }

        if (maxThroughputPercentage.HasValue)
        {
            resourceInfo.ThroughputBuckets.Add(new CosmosDBThroughputBucket(bucketId, maxThroughputPercentage.Value));
        }

        var data = new ThroughputSettingsUpdateData(context.Account.Data.Location, resourceInfo);
        try
        {
            var operation = await setting.CreateOrUpdateAsync(WaitUntil.Completed, data, token);
            return BuildBucketsView(containerName, operation.Value.Data.Resource);
        }
        catch (RequestFailedException ex) when (ex.Status is (int)HttpStatusCode.NotFound or (int)HttpStatusCode.BadRequest)
        {
            throw new ThroughputNotConfiguredException(containerName, ex);
        }
    }
}