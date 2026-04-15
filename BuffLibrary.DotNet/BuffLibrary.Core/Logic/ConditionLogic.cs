

using System;
using System.Collections.Generic;
using System.Linq;
using BuffLibrary.Core;
using BuffLibrary.Core.Models;


/// <summary>
/// Delegate for condition evaluation functions.
/// </summary>
/// <param name="event">The event to evaluate against.</param>
/// <param name="args">Optional arguments for the condition (e.g., threshold values).</param>
/// <returns>True if the condition is met; otherwise false.</returns>
public delegate bool ConditionDelegate(BuffTrigger @event, params string[] args);
/*
public class ConditionLogic
{
    /// <summary>
    /// Evaluates a condition specification against an event.
    /// </summary>
    /// <param name="conditionSpec">The condition specification (e.g., "is_burning" or "not is_burning" or "damage_gt 10").</param>
    /// <param name="event">The event to evaluate against.</param>
    /// <returns>True if the condition is met; otherwise false.</returns>
    public static bool Evaluate(Buffable buffable, string conditionSpec, BuffTrigger @event)
    {
        if (string.IsNullOrWhiteSpace(conditionSpec)) return true;

        var spec = conditionSpec.Trim();
        var negated = false;
        
        // Check for "not " prefix
        if (spec.StartsWith("not ", StringComparison.OrdinalIgnoreCase))
        {
            negated = true;
            spec = spec.Substring(4).Trim();
        }

        // Parse condition name and arguments
        var parts = spec.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return true;

        var conditionName = parts[0];
        var args = parts.Skip(1).ToArray();

        // Find registered condition for event type or its base types
        var eventType = @event.TriggerType;
        ConditionDelegate? func = null;
        
        while (eventType is not null)
        {
            if (buffable.Context.Conditions.Registry.TryGetValue(eventType, out var conditionDict) &&
                conditionDict.TryGetValue(conditionName, out var foundFunc))
            {
                func = foundFunc;
                break;
            };
        }

        var result = func?.Invoke(@event, args) ?? false;
        return negated ? !result : result;
    }


    // Conditions do not match and we apply as inactive
    public static bool ApplyAsInactive(Buffable buffable, BuffSpec spec, BuffTrigger? sourceEvent)
    {
         // If there are conditions, evaluate them using sourceEvent
        var shouldApply = spec.Conditions.Count == 0;
        if (spec.Conditions.Count > 0 && sourceEvent is not null)
        {
            foreach (var condition in spec.Conditions)
            {
                if (Evaluate(buffable, condition, sourceEvent))
                {
                    shouldApply = true;
                    break;
                }
            }
        }

        if (!shouldApply)
        {
            // If it didn't apply but has triggers, register for later
            if (spec.ActivationTriggers.Count > 0)
            {
                buffable.AddBuff(spec, DateTime.UtcNow, sourceEvent: null, forceApply: false);
            }
            return true;
        } else
        {
            return false;
        }
    }
}
*/
/// <summary>
/// Instance-based, thread-safe registry for buff activation/deactivation conditions.
/// Conditions are matched to event types and can be inherited from base types.
/// </summary>
/*
public class ConditionRegistry
{
    // Map: event type -> condition name -> delegate
    private readonly Dictionary<string, Dictionary<string, ConditionDelegate>> _registry = new();
    public IReadOnlyDictionary<string, Dictionary<string, ConditionDelegate>> Registry => _registry;

    /// <summary>
    /// Registers a condition for one or more event types.
    /// </summary>
    /// <param name="eventTypes">The event types that trigger this condition.</param>
    /// <param name="name">The condition name.</param>
    /// <param name="func">The condition evaluation function.</param>
    /// <exception cref="ArgumentNullException">Thrown when eventTypes, name, or func are null.</exception>
    public void RegisterCondition(string[] eventTypes, string name, ConditionDelegate func)
    {
        if (eventTypes is null) throw new ArgumentNullException(nameof(eventTypes));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentNullException(nameof(name));
        if (func is null) throw new ArgumentNullException(nameof(func));

        foreach (var eventType in eventTypes)
        {
            if(_registry.TryGetValue(eventType, out var conditionDict) == false)
            {
                conditionDict = new Dictionary<string, ConditionDelegate>(StringComparer.OrdinalIgnoreCase);
                _registry[eventType] = conditionDict;
            }
            conditionDict[name] = func;
        }
    }

    /// <summary>Clears all registered conditions.</summary>
    public void Clear() => _registry.Clear();

    /// <summary>Gets the count of registered condition types.</summary>
    public int Count => _registry.Count;
}
*/