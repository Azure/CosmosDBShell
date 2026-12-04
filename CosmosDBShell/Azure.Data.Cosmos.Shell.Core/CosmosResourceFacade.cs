// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

namespace Azure.Data.Cosmos.Shell.Core;

using Azure.Data.Cosmos.Shell.States;
using Microsoft.Azure.Cosmos;

/// <summary>
/// Resource access facade for database and container operations. Commands use this
/// API without caring whether the current connection is backed by Azure Resource
/// Manager or the Cosmos DB data plane.
/// </summary>
internal static class CosmosResourceFacade
{
    public static IAsyncEnumerable<string> GetDatabaseNamesAsync(ConnectedState state, CancellationToken token)
    {
        return For(state).GetDatabaseNamesAsync(token);
    }

    public static IAsyncEnumerable<string> GetContainerNamesAsync(ConnectedState state, string databaseName, CancellationToken token)
    {
        return For(state).GetContainerNamesAsync(databaseName, token);
    }

    public static Task<bool> DatabaseExistsAsync(ConnectedState state, string databaseName, CancellationToken token)
    {
        return For(state).DatabaseExistsAsync(databaseName, token);
    }

    public static Task<bool> ContainerExistsAsync(ConnectedState state, string databaseName, string containerName, CancellationToken token)
    {
        return For(state).ContainerExistsAsync(databaseName, containerName, token);
    }

    public static Task<ResourceCreationResult> CreateDatabaseAsync(ConnectedState state, string databaseName, string? scale, int? maxRu, CancellationToken token)
    {
        return For(state).CreateDatabaseAsync(databaseName, scale, maxRu, token);
    }

    public static Task<ResourceCreationResult> CreateContainerAsync(
        ConnectedState state,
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
        return For(state).CreateContainerAsync(databaseName, containerName, partitionKeyPaths, uniqueKeys, indexPolicyJson, scale, maxRu, token, fullTextPolicy);
    }

    public static Task DeleteDatabaseAsync(ConnectedState state, string databaseName, CancellationToken token)
    {
        return For(state).DeleteDatabaseAsync(databaseName, token);
    }

    public static Task DeleteContainerAsync(ConnectedState state, string databaseName, string containerName, CancellationToken token)
    {
        return For(state).DeleteContainerAsync(databaseName, containerName, token);
    }

    public static Task<IReadOnlyList<string>> GetPartitionKeyPathsAsync(ConnectedState state, string databaseName, string containerName, CancellationToken token)
    {
        return For(state).GetPartitionKeyPathsAsync(databaseName, containerName, token);
    }

    public static Task<ContainerSettingsView> GetContainerSettingsAsync(ConnectedState state, string databaseName, string containerName, CancellationToken token)
    {
        return For(state).GetContainerSettingsAsync(databaseName, containerName, token);
    }

    public static Task<string> GetIndexingPolicyJsonAsync(ConnectedState state, string databaseName, string containerName, CancellationToken token)
    {
        return For(state).GetIndexingPolicyJsonAsync(databaseName, containerName, token);
    }

    public static Task<string> ReplaceIndexingPolicyAsync(ConnectedState state, string databaseName, string containerName, string indexPolicyJson, CancellationToken token)
    {
        return For(state).ReplaceIndexingPolicyAsync(databaseName, containerName, indexPolicyJson, token);
    }

    public static Task<ContainerTtlView> GetTimeToLiveAsync(ConnectedState state, string databaseName, string containerName, CancellationToken token)
    {
        return For(state).GetTimeToLiveAsync(databaseName, containerName, token);
    }

    public static Task<ContainerTtlView> ReplaceTimeToLiveAsync(ConnectedState state, string databaseName, string containerName, int? defaultTimeToLive, CancellationToken token)
    {
        return For(state).ReplaceTimeToLiveAsync(databaseName, containerName, defaultTimeToLive, token);
    }

    public static Task<ContainerAnalyticalTtlView> GetAnalyticalTimeToLiveAsync(ConnectedState state, string databaseName, string containerName, CancellationToken token)
    {
        return For(state).GetAnalyticalTimeToLiveAsync(databaseName, containerName, token);
    }

    public static Task<ContainerAnalyticalTtlView> ReplaceAnalyticalTimeToLiveAsync(ConnectedState state, string databaseName, string containerName, int? analyticalTimeToLive, CancellationToken token)
    {
        return For(state).ReplaceAnalyticalTimeToLiveAsync(databaseName, containerName, analyticalTimeToLive, token);
    }

    public static Task<ConflictResolutionView> GetConflictResolutionPolicyAsync(ConnectedState state, string databaseName, string containerName, CancellationToken token)
    {
        return For(state).GetConflictResolutionPolicyAsync(databaseName, containerName, token);
    }

    public static Task<ConflictResolutionView> ReplaceConflictResolutionPolicyAsync(ConnectedState state, string databaseName, string containerName, ConflictResolutionUpdate update, CancellationToken token)
    {
        return For(state).ReplaceConflictResolutionPolicyAsync(databaseName, containerName, update, token);
    }

    public static Task<ThroughputView> GetThroughputAsync(ConnectedState state, string databaseName, string? containerName, CancellationToken token)
    {
        return For(state).GetThroughputAsync(databaseName, containerName, token);
    }

    public static Task<ThroughputView> ReplaceThroughputAsync(ConnectedState state, string databaseName, string? containerName, ThroughputUpdate update, CancellationToken token)
    {
        return For(state).ReplaceThroughputAsync(databaseName, containerName, update, token);
    }

    public static Task<ThroughputBucketsView> GetThroughputBucketsAsync(ConnectedState state, string databaseName, string containerName, CancellationToken token)
    {
        return For(state).GetThroughputBucketsAsync(databaseName, containerName, token);
    }

    public static Task<ThroughputBucketsView> SetThroughputBucketAsync(ConnectedState state, string databaseName, string containerName, int bucketId, int maxThroughputPercentage, CancellationToken token)
    {
        return For(state).SetThroughputBucketAsync(databaseName, containerName, bucketId, maxThroughputPercentage, token);
    }

    public static Task<ThroughputBucketsView> ClearThroughputBucketAsync(ConnectedState state, string databaseName, string containerName, int bucketId, CancellationToken token)
    {
        return For(state).ClearThroughputBucketAsync(databaseName, containerName, bucketId, token);
    }

    private static ICosmosResourceOperations For(ConnectedState state)
    {
        return state.ArmContext is { } armContext
            ? new ArmCosmosResourceOperations(armContext)
            : new DataPlaneCosmosResourceOperations(state.Client);
    }
}