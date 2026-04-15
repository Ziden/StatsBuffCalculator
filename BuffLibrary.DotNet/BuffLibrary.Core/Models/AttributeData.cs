using System;
using System.Collections.Generic;

namespace BuffLibrary.Core.Models;

/// <summary>
/// Stores data for a single attribute, including modifiers and modification history.
/// </summary>
public sealed class AttributeData
{
    /// <summary>Sum of additive modifiers plus base value.</summary>
    public Fix32 ModAdd { get; set; }

    /// <summary>Sum of multiplicative modifiers.</summary>
    public Fix32 ModMult { get; set; }

    /// <summary>Sum of final additive modifiers applied after multiplication.</summary>
    public Fix32 ModFinalAdd { get; set; }

    /// <summary>Calculated final value: ModAdd * (1 + ModMult).</summary>
    public Fix32 FinalValue { get; private set; }

    /// <summary>History of all modifications applied to this attribute.</summary>
    public Dictionary<Guid, BuffModification> History { get; } = new();

    /// <summary>Tracks derivations: target attribute -> list of modification IDs that derive to it.</summary>
    public Dictionary<string, List<Guid>> Derivations { get; } = new();

    /// <summary>Creates a new attribute data instance with zero values.</summary>
    public AttributeData()
    {
        ModAdd = 0;
        ModMult = 0;
        ModFinalAdd = 0;
        FinalValue = 0;
    }

    /// <summary>Recalculates the final value based on current modifiers.</summary>
    public void Calculate() =>
        FinalValue = ModAdd * (1 + ModMult) + ModFinalAdd;
}
