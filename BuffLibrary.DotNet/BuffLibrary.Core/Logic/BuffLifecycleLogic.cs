using System;
using System.Collections.Generic;
using BuffLibrary.Core.Models;

namespace BuffLibrary.Core.Extensions;

/// <summary>
/// Extension methods for Buffable to manage buff lifecycle operations.
/// This separates the orchestration logic from the data model.
/// </summary>
public static class BuffLifecycleLogic
{
    /// <summary>
    /// Adds a buff to this buffable entity, managing all lifecycle aspects including triggers, 
    /// expiry registration, and modifier application.
    /// </summary>
    /// <param name="buffable">The buffable entity to add the buff to.</param>
    /// <param name="spec">The buff specification to apply.</param>
    /// <param name="now">The time at which the buff is being added.</param>
    /// <param name="sourceEvent">Optional event that triggered this buff (used for condition evaluation).</param>
    /// <param name="forceApply">
    /// When true: Immediately applies the buff's modifiers, bypassing activation triggers.
    /// When false: If the spec has activation triggers, registers them instead of applying immediately.
    /// This allows conditional application based on future events.
    /// </param>
    /// <param name="sourceBuffable">The source buffable when this buff is propagated. Null if not propagated.</param>
    public static BuffInstance AddBuffWithManagement(
        Buffable buffable,
        BuffSpec spec,
        DateTime now,
        BuffTrigger? sourceEvent = null,
        bool forceApply = false,
        Buffable? sourceBuffable = null)
    {
        var context = buffable.Context;
        if (spec is null) throw new ArgumentNullException(nameof(spec));
        if (context is null) throw new ArgumentNullException(nameof(context));

        // Validate ToAttribute format if it's set
        if (!string.IsNullOrEmpty(spec.Derivation))
        {
            try
            {
                ToAttributeParser.ParseToAttribute(spec.Derivation, out _);
            }
            catch (ArgumentException ex)
            {
                throw new ArgumentException($"Invalid ToAttribute format in buff {spec.BuffId}: {ex.Message}", nameof(spec), ex);
            }
        }

        // If buff has activation triggers and we're not forcing application, register trigger instead
        if (!forceApply && spec.ActivationTriggers.Count > 0)
        {
            TriggerLogic.RegisterActivationTriggers(buffable, spec);
            return null;
        }

        // Either forcing apply, or no triggers exist
        var isNewBuff = !buffable.ActiveBuffs.TryGetValue(spec.BuffId, out var instance);
        
        if (isNewBuff)
        {
            instance = new BuffInstance(spec);
            buffable.ActiveBuffs[spec.BuffId] = instance;
        }
        else
        {
            // If buff already exists, remove old modifications before incrementing stack
            ModifierLogic.RemoveBuffModifications(buffable, instance!, spec);
        }

        instance.AddStack(now);

        // Register expiry time if buff has a duration
        if (instance.Expiry.HasValue)
        {
            context.RegisterExpiryTime(buffable, spec.BuffId, instance.Expiry.Value);
        }

        // Register deactivation triggers for this buff
        TriggerLogic.RegisterDeactivationTriggers(buffable, spec);

        // Apply modifiers with new stack count, passing source buffable for propagation
        ModifierLogic.ApplyBuffModifications(buffable, instance, spec, sourceEvent, sourceBuffable);
        
        return instance;
    }

    /// <summary>
    /// Removes a buff from a buffable, cleaning up all associated state including triggers and expiry times.
    /// </summary>
    /// <param name="context">The buff context.</param>
    /// <param name="buffable">The buffable to remove the buff from.</param>
    /// <param name="buffId">The ID of the buff to remove.</param>
    public static void RemoveBuffWithManagement(Buffable buffable, int buffId)
    {
        var context = buffable.Context;
        if (!buffable.ActiveBuffs.TryGetValue(buffId, out var instance))
        {
            return;
        }

        // Get spec before removing
        var spec = context.BuffSpecs.Get(buffId);

        ModifierLogic.RemoveBuffModifications(buffable, instance, spec);

        // Remove the active buff
        buffable.ActiveBuffs.Remove(buffId);

        // Clean up expiry times for this buff
        context.ClearExpiryTimes(buffable, buffId);

        // Clean up any deactivation trigger registrations for this buff
        TriggerLogic.UnregisterDeactivationTriggers(buffable, buffId);

        // Re-register activation triggers so the buff can be applied later
        if (spec is not null)
        {
            TriggerLogic.RegisterActivationTriggers(buffable, spec);
        }
    }

   
}
