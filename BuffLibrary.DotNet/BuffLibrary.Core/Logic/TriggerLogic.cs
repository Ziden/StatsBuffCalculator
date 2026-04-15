using System;
using System.Collections.Generic;
using System.Linq;
using BuffLibrary.Core;
using BuffLibrary.Core.Models;

public class TriggerLogic
{
    // Returns if the buff was added as inactive due to trigger
    public static bool HandleAutoTrigger(BuffTrigger sourceEvent, Buffable buffable, BuffSpec spec)
    {
        if(spec.ActivationTriggers.Count == 0) return false;
        
        if (sourceEvent is null)
        {
            buffable.AddBuff(spec, DateTime.UtcNow, sourceEvent: null, forceApply: false);
            return true;
        }

        var eventName = sourceEvent.GetType().Name;
        if (!spec.ActivationTriggers.Contains(eventName))
        {
            // Register for later trigger
            buffable.AddBuff(spec, DateTime.UtcNow, sourceEvent: null, forceApply: false);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Registers activation triggers for a buff spec on the given buffable.
    /// Activation triggers determine when a buff (with conditions) can be applied.
    /// </summary>
    public static void RegisterActivationTriggers(Buffable buffable, BuffSpec spec)
    {
        foreach (var trigger in spec.ActivationTriggers)
        {
            if (!buffable.ActivationTriggers.TryGetValue(trigger, out var list))
            {
                list = new List<int>();
                buffable.ActivationTriggers[trigger] = list;
            }
            if (!list.Contains(spec.BuffId))
            {
                list.Add(spec.BuffId);
            }
        }
    }

     /// <summary>
    /// Registers deactivation triggers for a buff spec on the given buffable.
    /// Deactivation triggers determine when an active buff should be removed.
    /// </summary>
    public static void RegisterDeactivationTriggers(Buffable buffable, BuffSpec spec)
    {
        foreach (var trigger in spec.DeactivationTriggers)
        {
            if (!buffable.DeactivationTriggers.TryGetValue(trigger, out var list))
            {
                list = new List<int>();
                buffable.DeactivationTriggers[trigger] = list;
            }
            if (!list.Contains(spec.BuffId))
            {
                list.Add(spec.BuffId);
            }
        }
    }

    /// <summary>
    /// Unregisters deactivation triggers for a buff ID.
    /// </summary>
    public static void UnregisterDeactivationTriggers(Buffable buffable, int buffId)
    {
        var triggersToRemove = new List<string>();
        foreach (var (trigger, buffIds) in buffable.DeactivationTriggers)
        {
            if (buffIds.Contains(buffId))
            {
                buffIds.Remove(buffId);
                if (buffIds.Count == 0)
                {
                    triggersToRemove.Add(trigger);
                }
            }
        }

        foreach (var trigger in triggersToRemove)
        {
            buffable.DeactivationTriggers.Remove(trigger);
        }
    }


    public static void HandleActivationTriggers(Buffable buffable, BuffTrigger ev, TriggerResult result)
    {
        var eventName = ev.TriggerType;

        // Handle activation triggers
        if (buffable.ActivationTriggers.TryGetValue(eventName, out var activateList))
        {
            // Iterate newest to oldest
            var ids = activateList.AsEnumerable().Reverse().ToList();
            
            // Remove the registration for this trigger (will re-register as needed)
            buffable.ActivationTriggers.Remove(eventName);
            
            foreach (var id in ids)
            {
                var spec = buffable.Context?.BuffSpecs.Get(id);

                // Check all conditions (AND semantics). If no conditions, treat as true.
                var allMatch = spec.Conditions.Count == 0;
                if (spec.Conditions.Count > 0)
                {
                    allMatch = true;
                    foreach (var condition in spec.Conditions)
                    {
                        if (!ConditionLogic.Evaluate(buffable, condition, ev))
                        {
                            allMatch = false;
                            break;
                        }
                    }
                }

                if (allMatch)
                {
                    // Apply the buff using the original event as source
                    buffable.AddBuff(spec, DateTime.UtcNow, ev, forceApply: true);
                    
                    // Generate modifications for event result  
                    foreach (var modifier in spec.Modifiers)
                    {
                        var modification = new BuffModification(modifier, ev);
                        result.InternalAddedModifications.Add(modification);
                    }
                }
                else
                {
                    // Conditions didn't match; re-register for later trigger
                    if (!buffable.ActivationTriggers.TryGetValue(eventName, out var list))
                    {
                        list = new List<int>();
                    }
                    if (!list.Contains(id))
                    {
                        list.Add(id);
                    }
                    buffable.ActivationTriggers[eventName] = list;
                }
            }
        }
    }

    public static void HandleDeactivationTriggers(Buffable buffable, BuffTrigger ev, TriggerResult result)
    {
        var eventName = ev.TriggerType;
        if (buffable.DeactivationTriggers.TryGetValue(eventName, out var deactivateList))
        {
            var ids = deactivateList.AsEnumerable().Reverse().ToList();
            buffable.DeactivationTriggers.Remove(eventName);
            
            foreach (var id in ids)
            {
                var spec = buffable.Context?.BuffSpecs.Get(id);
                if (spec is null) continue;

                // If buff currently active and conditions are false, remove it and re-register activation
                var isActive = buffable.ActiveBuffs.ContainsKey(id);
                var allMatch = spec.Conditions.Count == 0;
                if (spec.Conditions.Count > 0)
                {
                    allMatch = true;
                    foreach (var condition in spec.Conditions)
                    {
                        if (!ConditionLogic.Evaluate(buffable, condition, ev))
                        {
                            allMatch = false;
                            break;
                        }
                    }
                }

                if (isActive && !allMatch)
                {
                    // Remove buff
                    buffable.RemoveBuff(id);
                    
                    // Re-register activation trigger so it can be applied later
                    foreach (var trigger in spec.ActivationTriggers)
                    {
                        if (!buffable.ActivationTriggers.TryGetValue(trigger, out var list))
                        {
                            list = new List<int>();
                        }
                        if (!list.Contains(id))
                        {
                            list.Add(id);
                        }
                        buffable.ActivationTriggers[trigger] = list;
                    }
                }
                else
                {
                    // If not active and conditions now true, apply (handles edge cases)
                    if (!isActive && allMatch)
                    {
                        // Apply the buff using the original event as source
                        buffable.AddBuff(spec, DateTime.UtcNow, ev, forceApply: true);
                        if (buffable.ActiveBuffs.TryGetValue(spec.BuffId, out var instance))
                        {
                            result.InternalAddedModifications.AddRange(instance.AppliedModifications);
                        }
                    }
                    else
                    {
                        // Otherwise, re-register the deactivation trigger
                        if (!buffable.DeactivationTriggers.TryGetValue(eventName, out var list))
                        {
                            list = new List<int>();
                        }
                        if (!list.Contains(id))
                        {
                            list.Add(id);
                        }
                        buffable.DeactivationTriggers[eventName] = list;
                    }
                }
            }
        }
    }
}