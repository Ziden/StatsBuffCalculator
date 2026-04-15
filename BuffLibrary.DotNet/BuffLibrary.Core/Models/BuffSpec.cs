using System;
using System.Collections.Generic;

namespace BuffLibrary.Core.Models;

/// <summary>
/// Specification defining a buff's properties, modifiers, triggers, and conditions.
/// </summary>
public sealed class BuffSpec
{
    /// <summary>The unique identifier for this buff.</summary>
    public int BuffId { get; set; }

    /// <summary>Maximum number of times this buff can be stacked. Default is 1.</summary>
    public int MaxStack { get; set; } = 1;

    /// <summary>Duration of the buff in seconds. -1 represents infinite duration.</summary>
    public int DurationSeconds { get; set; } = -1;

    /// <summary>Modifiers applied by this buff.</summary>
    public List<Modifier> Modifiers { get; } = new();

    /// <summary>Event types that trigger activation of this buff.</summary>
    public List<string> ActivationTriggers { get; } = new();

    /// <summary>Event types that trigger deactivation of this buff.</summary>
    public List<string> DeactivationTriggers { get; } = new();

    /// <summary>Conditions that must be met for this buff to activate.</summary>
    public List<string> Conditions { get; } = new();

    /// <summary>
    /// Optional target attribute for derivation. When set, modifiers derive to this attribute.
    /// Contains the format "self.attributeName" or "target.attributeName" that indicates the source of derivation.
    /// </summary>
    public string? Derivation { get; set; }

    /// <summary>Target types for propagation. If set, buff propagates to entities of these types.</summary>
    public List<string> PropagatesToTypes { get; } = new();

    /// <summary>Creates a new buff specification. Use BuffContext.BuffSpecs.Register() to register it.</summary>
    public BuffSpec()
    {
        BuffId = 0; // Will be assigned by context registry
    }

    /// <summary>Creates a new buff specification with the specified ID.</summary>
    public BuffSpec(int id)
    {
        BuffId = id;
    }
}
