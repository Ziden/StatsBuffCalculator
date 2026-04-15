using System;
using System.Collections.Generic;
using System.Linq;
using BuffLibrary.Core.Models;

namespace BuffLibrary.Core;


/// <summary>
/// Main API for buff operations: adding, removing, and triggering events.
/// </summary>
public static class BuffLibApi
{
    /// <summary>
    /// Removes a buff from a buffable.
    /// </summary>
    /// <param name="buffable">The target buffable entity.</param>
    /// <param name="buffId">The ID of the buff to remove.</param>
    public static void RemoveBuff(Buffable buffable, int buffId)
    {
        // Get the buff spec before removing it
        if (buffable.Context?.BuffSpecs.Get(buffId) is { } spec && spec.PropagatesToTypes.Count > 0)
        {
            // Remove from all propagation targets
            var targets = PropagationLogic.FindPropagationTargets(buffable, spec);
            foreach (var target in targets)
            {
                if (target != buffable && target.ActiveBuffs.ContainsKey(buffId))
                {
                    target.RemoveBuff(buffId);
                }
            }
        }

        // Remove from source
        buffable.RemoveBuff(buffId);
    }

    /// <summary>
    /// Triggers an event on a buffable, potentially activating or deactivating buffs based on conditions.
    /// </summary>
    /// <param name="ev">The event to trigger.</param>
    /// <returns>Result containing modifications resulting from the event.</returns>
    public static TriggerResult CallTrigger(BuffTrigger ev)
    {
        var result = new TriggerResult();
        var buffable = ev.Buffable;
        TriggerLogic.HandleActivationTriggers(buffable, ev, result);
        TriggerLogic.HandleDeactivationTriggers(buffable, ev, result);
        return result;
    }

    // ==================== Instance-Based Context Methods ====================
    // These methods accept a BuffContext parameter and use it instead of static registries.
    // This allows multiple independent buff systems to run in parallel (e.g., for multiple games).

    /// <summary>
    /// Adds a buff to a buffable with a specified activation date using a buff context.
    /// </summary>
    /// <param name="context">The buff context containing registries.</param>
    /// <param name="buffable">The target buffable entity.</param>
    /// <param name="spec">The buff specification to apply.</param>
    /// <param name="now">The activation time for the buff.</param>
    /// <returns>Result containing modifications that were applied.</returns>
    public static TriggerResult AddBuff(BuffContext context, Buffable buffable, BuffSpec spec, DateTime now)
    {
        var result = new TriggerResult();
        
        // Respect activation triggers: register if present
        if (spec.ActivationTriggers.Count > 0)
        {
            buffable.AddBuff(spec, now, sourceEvent: null, forceApply: false);
            return result;
        }

        buffable.AddBuff(spec, now, sourceEvent: null, forceApply: true);
        if (buffable.ActiveBuffs.TryGetValue(spec.BuffId, out var instance))
        {
            foreach (var modification in instance.AppliedModifications)
            {
                result.InternalAddedModifications.Add(modification);
            }
        }

        // Handle propagation to target entities
        if (spec.PropagatesToTypes.Count > 0)
        {
            PropagationLogic.PropagateBuffToTargets(context, buffable, spec, now, result);
        }

        return result;
    }

    /// <summary>
    /// Removes a buff from a buffable using a buff context.
    /// </summary>
    /// <param name="context">The buff context containing registries.</param>
    /// <param name="buffable">The target buffable entity.</param>
    /// <param name="buffId">The ID of the buff to remove.</param>
    public static void RemoveBuff(BuffContext context, Buffable buffable, int buffId)
    {
        // Get the buff spec before removing it
        if (context.BuffSpecs.Get(buffId) is { } spec && spec.PropagatesToTypes.Count > 0)
        {
            // Remove from all propagation targets
            var targets = PropagationLogic.FindPropagationTargets(buffable, spec);
            foreach (var target in targets)
            {
                if (target != buffable && target.ActiveBuffs.ContainsKey(buffId))
                {
                    RemoveBuff(context, target, buffId);
                }
            }
        }

        // Remove from source
        buffable.RemoveBuff(buffId);
    }

    // TODO: Remove, only used in tests
    [Obsolete("Use AddBuff with BuffContext instead. This is only used in tests for now and should be deleted")]
    public static TriggerResult AddBuff(Buffable buffable, BuffSpec spec, BuffTrigger? sourceEvent = null)
    {
        var result = new TriggerResult();
        
        // If spec has activation triggers, only apply immediately if the provided sourceEvent matches one of the triggers.
        if (TriggerLogic.HandleAutoTrigger(sourceEvent, buffable, spec))
        {
            return result;
        }

        if(ConditionLogic.ApplyAsInactive(buffable, spec, sourceEvent))
        {
            return result;
        }

        // When applying immediately, wrap source event into AddBuffEvent so modifications have a source event chain
        var addBuffTrigger = sourceEvent is not null ? new BuffTrigger(buffable, "AddBuffTrigger") : null;
        if(addBuffTrigger != null)
        {
            addBuffTrigger.TriggerProperties["SpecId"] = spec.BuffId.ToString();
        } 
        var instance = buffable.AddBuff(spec, DateTime.UtcNow, addBuffTrigger, forceApply: true);
        if(instance != null) {
            foreach (var modification in instance.AppliedModifications)
            {
                result.InternalAddedModifications.Add(modification);
            }
        }
        return result;
    }

}

/// <summary>
/// Result of a buff-related API operation, containing any modifications that were applied.
/// </summary>
public class TriggerResult
{
    private readonly List<BuffModification> _addedModifications = new();

    /// <summary>Modifications added as a result of this operation.</summary>
    public IReadOnlyList<BuffModification> AddedModifications => _addedModifications.AsReadOnly();

    internal List<BuffModification> InternalAddedModifications => _addedModifications;
}
