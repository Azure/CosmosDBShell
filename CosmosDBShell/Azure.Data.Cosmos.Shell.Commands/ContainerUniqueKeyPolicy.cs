// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

namespace Azure.Data.Cosmos.Shell.Commands;

using System.Text.Json;
using Azure.Data.Cosmos.Shell.Core;
using Azure.Data.Cosmos.Shell.Util;

internal static class ContainerUniqueKeyPolicy
{
    public static IReadOnlyList<IReadOnlyList<string>> Parse(string? legacy, string? json)
    {
        var constraints = new List<IReadOnlyList<string>>();
        if (json is null)
        {
            if (string.IsNullOrWhiteSpace(legacy))
            {
                return constraints;
            }

            constraints.Add(legacy.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }
        else
        {
            if (legacy is not null)
            {
                throw CommandException.Usage("mkcon", MessageService.GetString("command-mkcon-error_unique_key_policy_conflict"));
            }

            try
            {
                using var document = JsonDocument.Parse(json);
                var keys = ReadArrayProperty(document.RootElement, "uniqueKeys");
                foreach (var key in keys.EnumerateArray())
                {
                    var paths = ReadArrayProperty(key, "paths");
                    constraints.Add(paths.EnumerateArray().Select(ReadPath).ToArray());
                }
            }
            catch (JsonException ex)
            {
                throw InvalidPolicy(ex);
            }
        }

        if (constraints.Count is < 1 or > 10
            || constraints.Sum(paths => paths.Count) > 16
            || constraints.Any(paths => paths.Count == 0
                || paths.Any(path => path.Length < 2 || path[0] != '/' || string.IsNullOrWhiteSpace(path[1..]))
                || paths.Distinct(StringComparer.Ordinal).Count() != paths.Count))
        {
            throw InvalidPolicy();
        }

        return constraints;
    }

    private static string ReadPath(JsonElement path)
    {
        if (path.ValueKind != JsonValueKind.String)
        {
            throw InvalidPolicy();
        }

        try
        {
            return path.GetString()!;
        }
        catch (InvalidOperationException ex)
        {
            // JsonDocument defers decoding escaped surrogate pairs until the string is read.
            throw InvalidPolicy(ex);
        }
    }

    private static JsonElement ReadArrayProperty(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object
            || element.EnumerateObject().Count() != 1
            || !element.TryGetProperty(name, out var array)
            || array.ValueKind != JsonValueKind.Array)
        {
            throw InvalidPolicy();
        }

        return array;
    }

    private static CommandException InvalidPolicy(Exception? inner = null)
    {
        return CommandException.Usage("mkcon", MessageService.GetString("command-mkcon-error_invalid_unique_key_policy"), inner);
    }
}
