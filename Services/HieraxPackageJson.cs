using System.Text.Json;
using ChatABC.Models;

namespace ChatABC.Services;

public static class HieraxPackageJson
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public static string Serialize(WorkPackageV1 package)
    {
        Validate(package);
        return JsonSerializer.Serialize(package, SerializerOptions);
    }

    public static string Serialize(ResultPackageV1 package)
    {
        Validate(package);
        return JsonSerializer.Serialize(package, SerializerOptions);
    }

    public static WorkPackageV1 DeserializeWorkPackage(string json)
    {
        var package = Deserialize<WorkPackageV1>(json, "Work Package");
        Validate(package);
        return package;
    }

    public static ResultPackageV1 DeserializeResultPackage(string json)
    {
        var package = Deserialize<ResultPackageV1>(json, "Result Package");
        Validate(package);
        return package;
    }

    public static void Validate(WorkPackageV1 package)
    {
        ArgumentNullException.ThrowIfNull(package);
        ValidateCommon(package.Schema, package.CorrelationId, package.ProjectId, package.BacklogItemId, package.WorkspaceKey, WorkPackageV1.SchemaName);
        Require(package.Title, "Title");
        Require(package.Requirement, "Requirement");
    }

    public static void Validate(ResultPackageV1 package)
    {
        ArgumentNullException.ThrowIfNull(package);
        ValidateCommon(package.Schema, package.CorrelationId, package.ProjectId, package.BacklogItemId, package.WorkspaceKey, ResultPackageV1.SchemaName);
        Require(package.DevelopmentSessionId, "DevelopmentSessionId");
        Require(package.Branch, "Branch");
        Require(package.BaseCommit, "BaseCommit");
        Require(package.BuildResult, "BuildResult");
        Require(package.SuggestedTransition, "SuggestedTransition");
        Require(package.Summary, "Summary");
        if (package.ChangedFileCount < 0 || package.TestsPassed < 0 || package.TestsFailed < 0)
        {
            throw new InvalidDataException("ChangedFileCount und Testzähler dürfen nicht negativ sein.");
        }
    }

    private static T Deserialize<T>(string json, string packageName)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidDataException($"{packageName} ist leer.");
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json, SerializerOptions)
                ?? throw new InvalidDataException($"{packageName} enthält kein Objekt.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"{packageName} enthält kein gültiges JSON.", exception);
        }
    }

    private static void ValidateCommon(string schema, string correlationId, string projectId, string backlogItemId, string workspaceKey, string expectedSchema)
    {
        if (!string.Equals(schema, expectedSchema, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Nicht unterstütztes Schema '{schema}'; erwartet wird '{expectedSchema}'.");
        }

        if (!Guid.TryParse(correlationId, out _))
        {
            throw new InvalidDataException("CorrelationId muss eine GUID sein.");
        }

        Require(projectId, "ProjectId");
        Require(backlogItemId, "BacklogItemId");
        Require(workspaceKey, "WorkspaceKey");
    }

    private static void Require(string? value, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidDataException($"{propertyName} ist ein Pflichtfeld.");
        }
    }
}
