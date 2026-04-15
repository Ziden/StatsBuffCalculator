using System;
using System.Linq;
using BuffLibrary.Core.Models;

namespace BuffLibrary.Core.Extensions;

/// <summary>
/// Extension methods for BuffContext and Buffable to manage buff derivations.
/// Derivations allow modifiers to derive their calculated value to a different attribute.
/// </summary>
public static class DerivationLogic
{
    /// <summary>
    /// Creates a derivation modifier from a source modifier.
    /// The derivation calculates a new value based on the source attribute (specified in ToAttribute) 
    /// and applies it to the target attribute (specified in modifier.Attribute).
    /// </summary>
    /// <param name="targetAttributes">The attributes container of the target buffable (where the derived value will be applied).</param>
    /// <param name="sourceModifier">The source modifier. The modifier.Attribute is the target attribute for derivation.</param>
    /// <param name="toAttribute">The ToAttribute string specifying the source (e.g., "self.defence" or "target.defence").</param>
    /// <param name="sourceBuffable">The source buffable (when propagation is involved). Null if not propagated.</param>
    /// <returns>A new modifier representing the derived value, applied to modifier.Attribute.</returns>
    public static Modifier CreateDerivationModifier(
        BuffAttributes.BuffableAttributes targetAttributes,
        Modifier sourceModifier,
        string toAttribute,
        Buffable? sourceBuffable = null)
    {
        // Parse ToAttribute to determine if we should use self or target
        var isSelf = ToAttributeParser.ParseToAttribute(toAttribute, out var sourceAttributeName);

        // Determine which attributes container to use for the source value
        BuffAttributes.BuffableAttributes sourceAttributes;
        if (isSelf && sourceBuffable != null)
        {
            // Use source buffable's attributes (self.attribute) - derive from the source entity
            sourceAttributes = sourceBuffable.Attributes;
        }
        else
        {
            // Use target buffable's attributes (target.attribute or when not propagated) - derive from the target entity
            sourceAttributes = targetAttributes;
        }

        // Get current value of the source attribute
        var derivatedBonus = sourceAttributes[sourceAttributeName];

        // Apply the modifier logic to derive the value
        if (sourceModifier.Type == ModifierType.Add)
        {
            derivatedBonus += sourceModifier.Value;
        }
        else if (sourceModifier.Type == ModifierType.Multiply)
        {
            derivatedBonus *= sourceModifier.Value;
        }

        // The target attribute is specified in the modifier itself (modifier.Attribute)
        // Create a new final-additive modifier with the derived value applied to the target attribute
        // FinalAdd ensures the derived value is added after multiplicative stacking, avoiding cyclic loops.
        return new Modifier(ModifierType.FinalAdd, derivatedBonus, sourceModifier.Attribute);
    }

    /// <summary>
    /// Updates derived attributes that depend on a source attribute that has changed.
    /// </summary>
    /// <param name="buffable">The buffable entity.</param>
    /// <param name="sourceAttributeId">The attribute that changed.</param>
    public static void UpdateDerivatatedAttributes(Buffable buffable, string sourceAttributeId)
    {
        var context = buffable.Context;
        var sourceData = buffable.Attributes.GetData(sourceAttributeId);

        // For each derivation from this source attribute
        foreach (var (targetAttributeId, modIds) in sourceData.Derivations)
        {
            var targetData = buffable.Attributes.GetData(targetAttributeId);

            // Find each modification that derives from this source
            foreach (var modId in modIds.ToList())
            {
                // The modification is stored in the target attribute's history
                var modification = targetData.History[modId];
                var spec = context.BuffSpecs.Get(modification.BuffId);

                // Recalculate the derivated value, using the source buffable if available
                var newDerivatatedModifier = CreateDerivationModifier(
                    buffable.Attributes,
                    modification.Modifier,
                    spec.Derivation,
                    modification.SourceBuffable
                );

                // Check if the derived value changed
                var oldDerivatatedValue = modification.DerivatatedModifier?.Value ?? 0;
                if (Math.Abs(oldDerivatatedValue - newDerivatatedModifier.Value) > 0.0001)
                {
                    // Undo the old derivated value (stored in ModFinalAdd)
                    if (modification.DerivatatedModifier is not null)
                    {
                        targetData.ModFinalAdd -= modification.DerivatatedModifier.Value;
                    }

                    // Apply the new derivated value (to ModFinalAdd)
                    targetData.ModFinalAdd += newDerivatatedModifier.Value;

                    // Update the derivated modifier
                    modification.DerivatatedModifier = newDerivatatedModifier;

                    // Recalculate the target attribute
                    targetData.Calculate();

                    // Recursively update any derivations from this target
                    UpdateDerivatatedAttributes(buffable, targetAttributeId);
                }
            }
        }
    }
}
