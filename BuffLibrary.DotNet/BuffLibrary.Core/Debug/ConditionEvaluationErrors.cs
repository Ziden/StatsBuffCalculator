using System;
using System.Collections.Generic;

namespace BuffLibrary.Core;

/// <summary>
/// Represents an error that occurred during condition evaluation.
/// </summary>
public class ConditionEvaluationError
{
    /// <summary>The type of error that occurred.</summary>
    public ConditionErrorType ErrorType { get; }

    /// <summary>The property path that was being accessed (e.g., "trigger.damage", "self.stats.health").</summary>
    public string PropertyPath { get; }

    /// <summary>The name of the property or entity that was missing.</summary>
    public string MissingName { get; }

    /// <summary>Additional context about the error (e.g., connected type, buffable ID).</summary>
    public string? Context { get; }

    /// <summary>The condition specification that was being evaluated.</summary>
    public string? ConditionSpec { get; }

    /// <summary>Timestamp when the error occurred.</summary>
    public DateTime Timestamp { get; }

    public ConditionEvaluationError(
        ConditionErrorType errorType,
        string propertyPath,
        string missingName,
        string? context = null,
        string? conditionSpec = null)
    {
        ErrorType = errorType;
        PropertyPath = propertyPath;
        MissingName = missingName;
        Context = context;
        ConditionSpec = conditionSpec;
        Timestamp = DateTime.UtcNow;
    }

    public override string ToString()
    {
        var parts = new List<string>
        {
            $"[{ErrorType}]",
            $"PropertyPath: {PropertyPath}",
            $"Missing: {MissingName}"
        };

        if (!string.IsNullOrEmpty(Context))
        {
            parts.Add($"Context: {Context}");
        }

        if (!string.IsNullOrEmpty(ConditionSpec))
        {
            parts.Add($"Condition: {ConditionSpec}");
        }

        return string.Join(", ", parts);
    }
}

/// <summary>
/// Types of errors that can occur during condition evaluation.
/// </summary>
public enum ConditionErrorType
{
    /// <summary>Property not found in trigger properties.</summary>
    TriggerPropertyNotFound,

    /// <summary>Property not found in buffable state properties.</summary>
    StatePropertyNotFound,

    /// <summary>Stat not found in buffable attributes.</summary>
    StatNotFound,

    /// <summary>Buffable state not registered in context.</summary>
    BuffableStateNotRegistered,

    /// <summary>Connected state of the specified type not found.</summary>
    ConnectedStateNotFound,

    /// <summary>Property not found in connected state properties.</summary>
    ConnectedStatePropertyNotFound,

    /// <summary>Stat not found in connected state's buffable attributes.</summary>
    ConnectedStateStatNotFound,

    /// <summary>Invalid property path format.</summary>
    InvalidPropertyPath
}

/// <summary>
/// Interface for collecting condition evaluation errors.
/// Implement this to track errors for logging and metrics.
/// </summary>
public interface IConditionErrorCollector
{
    /// <summary>Records an error that occurred during condition evaluation.</summary>
    void RecordError(ConditionEvaluationError error);
}

/// <summary>
/// Default implementation of IConditionErrorCollector that stores errors in memory.
/// </summary>
public class InMemoryConditionErrorCollector : IConditionErrorCollector
{
    private readonly List<ConditionEvaluationError> _errors = new();

    /// <summary>Gets all recorded errors.</summary>
    public IReadOnlyList<ConditionEvaluationError> Errors => _errors;

    /// <summary>Gets the count of recorded errors.</summary>
    public int Count => _errors.Count;

    /// <summary>Records an error.</summary>
    public void RecordError(ConditionEvaluationError error)
    {
        _errors.Add(error);
    }

    /// <summary>Clears all recorded errors.</summary>
    public void Clear()
    {
        _errors.Clear();
    }
}

