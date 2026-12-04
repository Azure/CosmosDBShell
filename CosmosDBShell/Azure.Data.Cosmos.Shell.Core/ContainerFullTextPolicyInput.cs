// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// ------------------------------------------------------------

namespace Azure.Data.Cosmos.Shell.Core;

using System.Collections.ObjectModel;
using System.Text.Json;
using Microsoft.Azure.Cosmos;

internal static class ContainerFullTextPolicyInput
{
    public const string OptionName = "full-text-policy";

    public static FullTextPolicy Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        ValidateProperties(root, "defaultLanguage", "fullTextPaths");
        var defaultLanguage = ReadString(root, "defaultLanguage");
        if (!root.TryGetProperty("fullTextPaths", out var paths) || paths.ValueKind != JsonValueKind.Array || paths.GetArrayLength() == 0)
        {
            throw new JsonException("'fullTextPaths' must be a non-empty array.");
        }

        var entries = new Collection<FullTextPath>();
        var seenPaths = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in paths.EnumerateArray())
        {
            ValidateProperties(entry, "path", "language");
            var path = ReadString(entry, "path");
            if (path.Length < 2 || path[0] != '/' || !seenPaths.Add(path))
            {
                throw new JsonException("Each full-text path must start with '/', name a property, and appear only once.");
            }

            entries.Add(new FullTextPath { Path = path, Language = ReadString(entry, "language") });
        }

        return new FullTextPolicy { DefaultLanguage = defaultLanguage, FullTextPaths = entries };
    }

    private static void ValidateProperties(JsonElement element, string first, string second)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("Expected a JSON object.");
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if ((property.Name != first && property.Name != second) || !names.Add(property.Name))
            {
                throw new JsonException($"Expected only '{first}' and '{second}', each specified once.");
            }
        }
    }

    private static string ReadString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String
            || value.GetString() is not { } text || string.IsNullOrWhiteSpace(text))
        {
            throw new JsonException($"'{name}' must be a non-blank string.");
        }

        return text;
    }
}
