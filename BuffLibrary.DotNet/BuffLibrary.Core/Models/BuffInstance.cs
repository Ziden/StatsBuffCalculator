using System;
using System.Collections.Generic;

namespace BuffLibrary.Core.Models;

/// <summary>
/// Represents an active instance of a buff applied to a buffable.
/// Tracks stacking and expiry times.
/// </summary>
public sealed class BuffInstance
{
    /// <summary>The buff specification for this instance.</summary>
    public BuffSpec Spec { get; }

    /// <summary>Current stack count.</summary>
    public int Stack { get; private set; }

    /// <summary>Time when this buff expires, if duration is set.</summary>
    public DateTime? Expiry { get; private set; }

    /// <summary>Modifications currently applied by this buff instance.</summary>
    public List<BuffModification> AppliedModifications { get; } = new();

    /// <summary>Creates a new buff instance.</summary>
    /// <param name="spec">The buff specification.</param>
    /// <exception cref="ArgumentNullException">Thrown when spec is null.</exception>
    public BuffInstance(BuffSpec spec)
    {
        Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        Stack = 0;
    }

    /// <summary>Adds one stack to this buff.</summary>
    /// <param name="now">The current time (used for expiry calculation).</param>
    public void AddStack(DateTime now)
    {
        if (Spec.MaxStack <= 0) return;
        if (Stack >= Spec.MaxStack) return;
        
        Stack++;
        
        if (Spec.DurationSeconds > 0)
        {
            Expiry = now.AddSeconds(Spec.DurationSeconds);
        }
    }

    /// <summary>Resets this buff instance to initial state.</summary>
    public void Reset()
    {
        Stack = 0;
        Expiry = null;
    }
}
