using System;

namespace BuffLibrary.Core.Models;

/// <summary>
/// Represents a specific modification applied to an attribute by a buff.
/// Tracks the source event that caused the modification.
/// </summary>
public sealed class BuffModification
{
    /// <summary>Unique identifier for this modification.</summary>
    public Guid Id { get; }

    /// <summary>The modifier being applied.</summary>
    public Modifier Modifier { get; }

    /// <summary>The buff ID that created this modification.</summary>
    public int BuffId { get; set; }

    /// <summary>The derivated modifier if this modification derives to another attribute.</summary>
    public Modifier? DerivatatedModifier { get; set; }

    /// <summary>The source buffable when this modification is from a propagated buff. Null if not propagated.</summary>
    public Buffable? SourceBuffable { get; set; }

    /// <summary>Creates a new buff modification.</summary>
    /// <param name="modifier">The modifier to apply.</param>
    /// <param name="sourceEvent">The source event, if any.</param>
    /// <exception cref="ArgumentNullException">Thrown when modifier is null.</exception>
    public BuffModification(Modifier modifier, object? sourceEvent = null)
    {
        Modifier = modifier ?? throw new ArgumentNullException(nameof(modifier));
        Id = Guid.NewGuid();
        BuffId = 0; // Will be set when applied
    }
}
