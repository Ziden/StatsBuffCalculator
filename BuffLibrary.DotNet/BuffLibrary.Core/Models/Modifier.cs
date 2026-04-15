using System;

namespace BuffLibrary.Core.Models;

/// <summary>
/// Defines the type of modification applied by a buff modifier.
/// </summary>
public enum ModifierType : byte
{
    /// <summary>Additive modification (adds to base value).</summary>
    Add,
    
    /// <summary>Multiplicative modification (multiplies final value).</summary>
    Multiply
    ,
    /// <summary>Final additive modification applied after multiplication.</summary>
    FinalAdd
}

/// <summary>
/// Represents a single modifier applied by a buff to an attribute.
/// </summary>
public sealed class Modifier
{
    /// <summary>The type of modification.</summary>
    public ModifierType Type { get; }

    /// <summary>The modification value (added or multiplied).</summary>
    public Fix32 Value { get; }

    /// <summary>The attribute being modified.</summary>
    public string Attribute { get; }

    /// <summary>Creates a new modifier.</summary>
    /// <param name="type">The type of modification.</param>
    /// <param name="value">The modification value.</param>
    /// <param name="attribute">The attribute name to modify.</param>
    /// <exception cref="ArgumentNullException">Thrown when attribute is null or empty.</exception>
    public Modifier(ModifierType type, Fix32 value, string attribute)
    {
        if (string.IsNullOrWhiteSpace(attribute))
        {
            throw new ArgumentNullException(nameof(attribute));
        }

        Type = type;
        Value = value;
        Attribute = attribute;
    }
}
