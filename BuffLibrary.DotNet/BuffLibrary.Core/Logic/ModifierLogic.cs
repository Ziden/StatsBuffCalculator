using System;
using System.Collections.Generic;
using BuffLibrary.Core;
using BuffLibrary.Core.Extensions;
using BuffLibrary.Core.Models;
using static BuffLibrary.Core.BuffAttributes;

public class ModifierLogic
{
    public static void ApplyBuffModifications(Buffable buffable, BuffInstance instance, BuffSpec spec, BuffTrigger? sourceEvent, Buffable? sourceBuffable = null)
    {
        instance.AppliedModifications.Clear();

        foreach (var modifier in spec.Modifiers)
        {
            // Create modification for tracking
            var modification = new BuffModification(modifier, sourceEvent)
            {
                BuffId = spec.BuffId,
                SourceBuffable = sourceBuffable
            };

            instance.AppliedModifications.Add(modification);

            // If this buff has a derivation target, create a derived modifier
            if (!string.IsNullOrEmpty(spec.Derivation))
            {
                // ToAttribute specifies the source (self.attribute or target.attribute)
                // modifier.Attribute is the target attribute where the derived value goes
                var derivatedModifier = DerivationLogic.CreateDerivationModifier(
                    buffable.Attributes, 
                    modifier, 
                    spec.Derivation, 
                    sourceBuffable);
                modification.DerivatatedModifier = derivatedModifier;

                // The target attribute is where the derived value is applied (modifier.Attribute)
                var targetAttributeId = derivatedModifier.Attribute;
                var targetAttributeData = buffable.Attributes.GetData(targetAttributeId);

                // Parse ToAttribute to get the source attribute name for tracking
                var isSelf = ToAttributeParser.ParseToAttribute(spec.Derivation, out var sourceAttributeName);
                
                // Determine which buffable's attributes to track derivations from
                var sourceAttributesForTracking = (isSelf && sourceBuffable != null) 
                    ? sourceBuffable.Attributes 
                    : buffable.Attributes;
                
                // Track derivation: source attribute -> target modification
                var sourceData = sourceAttributesForTracking.GetData(sourceAttributeName);
                if (!sourceData.Derivations.ContainsKey(targetAttributeId))
                {
                    sourceData.Derivations[targetAttributeId] = new List<Guid>();
                }
                sourceData.Derivations[targetAttributeId].Add(modification.Id);

                // Apply the derived modifier to ModFinalAdd so derived values are applied after multiplication
                targetAttributeData.ModFinalAdd += derivatedModifier.Value * instance.Stack;
                targetAttributeData.History[modification.Id] = modification;
                targetAttributeData.Calculate();

                // If this target attribute has any derivations, update them
                if (targetAttributeData.Derivations.Count > 0)
                {
                    DerivationLogic.UpdateDerivatatedAttributes(buffable, targetAttributeId);
                }
            }
            else
            {
                // No derivation, apply directly
                var targetAttributeId = modifier.Attribute;
                var attributeData = buffable.Attributes.GetData(targetAttributeId);

                if (modifier.Type == ModifierType.Add)
                {
                    attributeData.ModAdd += modifier.Value * instance.Stack;
                }
                else
                {
                    attributeData.ModMult += modifier.Value * instance.Stack;
                }

                attributeData.History[modification.Id] = modification;
                attributeData.Calculate();

                // If this attribute has any derivations, update them
                if (attributeData.Derivations.Count > 0)
                {
                    DerivationLogic.UpdateDerivatatedAttributes(buffable, targetAttributeId);
                }
            }
        }
    }

    /// <summary>Removes modifiers from a buff incrementally without full recalculation.</summary>
    public static void RemoveBuffModifications(Buffable buffable, BuffInstance instance, BuffSpec spec)
    {
        // Collect modifications to remove
        var modificationsToRemove = new List<BuffModification>(instance.AppliedModifications);
        var touchedAttributes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var modification in modificationsToRemove)
        {
            var modifier = modification.Modifier;

            if (modification.DerivatatedModifier is not null)
            {
                // This was a derivated modification, remove the derived value
                // The target attribute is in the derivated modifier
                var targetAttributeId = modification.DerivatatedModifier.Attribute;
                var targetData = buffable.Attributes.GetData(targetAttributeId);

                // Remove derivated modifier effect from ModFinalAdd
                targetData.ModFinalAdd -= modification.DerivatatedModifier.Value * instance.Stack;
                targetData.Calculate();

                // Remove derivation tracking
                // Parse ToAttribute to get the source attribute name
                var isSelf = ToAttributeParser.ParseToAttribute(spec.Derivation!, out var sourceAttributeName);
                
                // Determine which buffable's attributes to track derivations from
                var sourceAttributesForTracking = (isSelf && modification.SourceBuffable != null) 
                    ? modification.SourceBuffable.Attributes 
                    : buffable.Attributes;
                
                var sourceData = sourceAttributesForTracking.GetData(sourceAttributeName);
                if (sourceData.Derivations.TryGetValue(targetAttributeId, out var modIds))
                {
                    modIds.Remove(modification.Id);
                    if (modIds.Count == 0)
                    {
                        sourceData.Derivations.Remove(targetAttributeId);
                    }
                }

                // Remove from target attribute's history
                targetData.History.Remove(modification.Id);
                touchedAttributes.Add(targetAttributeId);
            }
            else
            {
                // Regular modifier, remove directly
                var attributeData = buffable.Attributes.GetData(modifier.Attribute);

                if (attributeData.History.ContainsKey(modification.Id))
                {
                    attributeData.History.Remove(modification.Id);
                }

                if (modifier.Type == ModifierType.Add)
                {
                    attributeData.ModAdd -= modifier.Value * instance.Stack;
                }
                else
                {
                    attributeData.ModMult -= modifier.Value * instance.Stack;
                }

                attributeData.Calculate();
                touchedAttributes.Add(modifier.Attribute);
            }
        }

        // Update any derived attributes from touched attributes
        foreach (var attributeId in touchedAttributes)
        {
            var data = buffable.Attributes.GetData(attributeId);
            if (data.Derivations.Count > 0)
            {
                DerivationLogic.UpdateDerivatatedAttributes(buffable, attributeId);
            }
        }

        instance.AppliedModifications.Clear();
    }

    /// <summary>
    /// Applies a modification to an attribute.
    /// </summary>
    // TODO: REMOVE
    [Obsolete("Use ApplyBuffModifications instead. This is only used in tests")]
    public static void ApplyAttributesModification(BuffableAttributes buffableAttributes, BuffModification buffModification)
    {
        var modifier = buffModification.Modifier;
        var attributeData = buffableAttributes.GetData(modifier.Attribute);

        // Store in history
        attributeData.History[buffModification.Id] = buffModification;

        // Apply modifier
        if (modifier.Type == ModifierType.Add)
        {
            attributeData.ModAdd += modifier.Value;
        }
        else if (modifier.Type == ModifierType.Multiply)
        {
            attributeData.ModMult += modifier.Value;
        }
        else if (modifier.Type == ModifierType.FinalAdd)
        {
            attributeData.ModFinalAdd += modifier.Value;
        }

        attributeData.Calculate();
    }
}