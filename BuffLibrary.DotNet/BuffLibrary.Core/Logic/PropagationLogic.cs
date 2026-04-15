using System;
using System.Collections.Generic;
using BuffLibrary.Core.Models;

namespace BuffLibrary.Core;

/// <summary>
/// Utility class for managing buff propagation to target entities.
/// </summary>
public static class PropagationLogic
{
     /// <summary>Finds all buffables that match propagation target types.</summary>
    public static List<Buffable> FindPropagationTargets(Buffable source, BuffSpec spec)
    {
        var targets = new List<Buffable> { source };
        spec.PropagatesToTypes.ForEach(targetType =>
        {

            var sourceState = source.Context.States.GetBuffableState(source);
            if(sourceState.ConnectedStates.Count == 0) // no connections, propagate to everyone
            {
                foreach(var t in source.Context.States.GetStatesByType(targetType))
                {
                    targets.AddRange(t.Buffable);
                }
            } else {
                foreach(var state in sourceState.ConnectedStates)
                {
                    if(state.PropagationType != targetType)
                        continue;
                    targets.AddRange(state.Buffable);
                }
            }
        });
        return targets;
    }

     /// <summary>Propagates a buff to all target entities using a buff context.</summary>
    public static void PropagateBuffToTargets(BuffContext context, Buffable source, BuffSpec spec, DateTime now, TriggerResult result)
    {
        // Find all descendant Buffable objects that match propagation target types
        List<Buffable> propagationTargets = FindPropagationTargets(source, spec);

        foreach (var target in propagationTargets)
        {
            if (target == source)
                continue; // Skip the source, already handled

            // Add buff to target, passing source so derivation can use self. syntax
            target.AddBuff(spec, now, sourceEvent: null, forceApply: true, sourceBuffable: source);
            if (target.ActiveBuffs.TryGetValue(spec.BuffId, out var instance))
            {
                foreach (var modification in instance.AppliedModifications)
                {
                    result.InternalAddedModifications.Add(modification);
                }
            }
        }
    }
}
