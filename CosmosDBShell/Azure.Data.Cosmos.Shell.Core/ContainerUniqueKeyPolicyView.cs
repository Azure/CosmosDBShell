// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

namespace Azure.Data.Cosmos.Shell.Core;

using Newtonsoft.Json.Linq;

internal sealed record ContainerUniqueKeyPolicyView(IReadOnlyList<ContainerUniqueKeyView> UniqueKeys)
{
    public static ContainerUniqueKeyPolicyView? FromResource(JObject resource)
    {
        if (resource["uniqueKeyPolicy"] is not JObject policy || policy["uniqueKeys"] is not JArray keys)
        {
            return null;
        }

        var constraints = new List<ContainerUniqueKeyView>(keys.Count);
        foreach (var key in keys)
        {
            if (key is not JObject constraint || constraint["paths"] is not JArray paths
                || paths.Count == 0 || paths.Any(path => path.Type != JTokenType.String))
            {
                return null;
            }

            constraints.Add(new ContainerUniqueKeyView(paths.Values<string>().Select(path => path!).ToArray()));
        }

        return new ContainerUniqueKeyPolicyView(constraints);
    }
}
