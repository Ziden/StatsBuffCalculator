using System;
using System.Collections.Generic;
using System.Linq;
using BuffLibrary.Core.Extensions;

namespace BuffLibrary.Core.Models;

/// <summary>
/// Represents an entity that can have buffs applied to it.
/// Manages active buffs, attributes, and trigger registration.
/// </summary>
public class Buffable 
{
    /// <summary>Current attributes with all buff modifiers applied.</summary>
    public BuffAttributes.BuffableAttributes Attributes { get; }

    /// <summary>Active buffs currently applied to this buffable.</summary>
    public IDictionary<int, BuffInstance> ActiveBuffs { get; } =
        new Dictionary<int, BuffInstance>();

    /// <summary>Activation triggers: event name -> buff IDs waiting for that event.</summary>
    public Dictionary<string, List<int>> ActivationTriggers { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Deactivation triggers: event name -> buff IDs that should be removed on that event.</summary>
    public Dictionary<string, List<int>> DeactivationTriggers { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Expiry times for buffs: (ExpiryTime, BuffId) tuples.</summary>
    public List<(DateTime ExpiryTime, int BuffId)> ExpiryTimes { get; } = new();

    /// <summary>The buff context for instance-based registry access (optional, used by extensions).</summary>
    public BuffContext Context { get; private set; }

    /// <summary>Creates a new buffable entity with a buff context.</summary>
    /// <param name="context">The buff context for instance-based operations.</param>
    public Buffable(BuffContext context) 
    {
        Context = context ?? throw new ArgumentNullException(nameof(context));
        Attributes = new BuffAttributes.BuffableAttributes(Context);
    }

    /// <summary>
    /// Adds a buff to this buffable with support for activation triggers and conditional application.
    /// 
    /// When forceApply is false and the buff has activation triggers:
    /// - The buff is registered for those triggers instead of being applied immediately
    /// - The buff will be applied when one of its activation triggers fires (and conditions pass)
    /// 
    /// When forceApply is true or the buff has no activation triggers:
    /// - The buff modifiers are immediately applied to the buffable's attributes
    /// - Deactivation triggers (if any) are registered for potential removal
    /// 
    /// This method handles:
    /// - Buff stacking (incrementing application count)
    /// - Expiry time registration (for duration-based buffs)
    /// - Trigger management (activation and deactivation)
    /// - Modifier application
    /// 
    /// The actual logic is delegated to BuffManagementExtensions.AddBuffWithManagement()
    /// to keep the data model lean and focused on state management.
    /// </summary>
    /// <param name="spec">The buff specification to add.</param>
    /// <param name="now">The current time (used for stack timestamp and expiry calculation).</param>
    /// <param name="sourceEvent">Optional event that triggered this buff (used for condition evaluation).</param>
    /// <param name="forceApply">
    /// - true: Apply buff immediately, ignoring activation triggers
    /// - false: If activation triggers exist, register them; otherwise apply immediately
    /// </param>
    /// <param name="sourceBuffable">The source buffable when this buff is propagated. Null if not propagated.</param>
    public BuffInstance AddBuff(BuffSpec spec, DateTime now, BuffTrigger? sourceEvent = null, bool forceApply = false, Buffable? sourceBuffable = null)
    {
        return BuffLifecycleLogic.AddBuffWithManagement(this, spec, now, sourceEvent, forceApply, sourceBuffable);
    }

    /// <summary>
    /// Removes a buff from this buffable, cleaning up all associated state.
    /// 
    /// This method handles:
    /// - Removing buff modifiers (reverting attribute changes)
    /// - Removing the buff from active buffs
    /// - Cleaning up expiry times
    /// - Unregistering deactivation triggers
    /// - Re-registering activation triggers (so the buff can be applied again later)
    /// 
    /// The actual logic is delegated to BuffManagementExtensions.RemoveBuffWithManagement()
    /// to keep the data model lean.
    /// </summary>
    /// <param name="buffId">The ID of the buff to remove.</param>
    public void RemoveBuff(int buffId)
    {
        BuffLifecycleLogic.RemoveBuffWithManagement(this, buffId);
    }
}
