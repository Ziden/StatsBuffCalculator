using System;
using BuffLibrary.Core.Models;

namespace BuffLibrary.Core.Builders;

/// <summary>
/// Fluent builder for creating buff specifications.
/// </summary>
public class BuffBuilder
{
    private static IdGenerator idGenerator = new();
    private readonly BuffSpec _spec;
    private readonly BuffContext? _context;

    /// <summary>Creates a new buff builder with an optional specific ID.</summary>
    /// <param name="id">Optional buff ID. If null, an ID will be auto-generated.</param>
    public BuffBuilder(int? id = null)
    {
        _spec = id.HasValue ? new BuffSpec(id.Value) : new BuffSpec();
        _context = null;
    }

    /// <summary>Creates a new buff builder with a buff context for instance-based registration.</summary>
    /// <param name="context">The buff context to register the buff to.</param>
    /// <param name="id">Optional buff ID. If null, an ID will be auto-generated.</param>
    public BuffBuilder(BuffContext context, int? id = null)
    {
        if (context is null) throw new ArgumentNullException(nameof(context));
        _context = context;
        
        if (id.HasValue)
        {
            _spec = new BuffSpec(id.Value);
        }
        else
        {
            _spec = new BuffSpec();
            _spec.BuffId = idGenerator.Next();
        }
    }

    /// <summary>
    /// Adds a modifier to the buff.
    /// </summary>
    /// <param name="op">The modifier operation: "+" for additive, anything else for multiplicative.</param>
    /// <param name="value">The modification value.</param>
    /// <param name="attribute">The attribute name to modify.</param>
    /// <returns>This builder for method chaining.</returns>
    public BuffBuilder Modify(string op, double value, string attribute)
    {
        var modifierType = op == "+" ? ModifierType.Add : ModifierType.Multiply;
        _spec.Modifiers.Add(new Modifier(modifierType, value, attribute));
        return this;
    }

    /// <summary>
    /// Adds a derivation modifier to the buff.
    /// </summary>
    /// <param name="op"></param>
    /// <param name="value"></param>
    /// <param name="attribute"></param>
    /// <param name="entity"></param>
    /// <param name="toAttribute"></param>
    /// <returns></returns>
    public BuffBuilder ModifyWithDerivation(string op, double value, string attribute, string entity, string toAttribute)
    {
        var modifierType = op == "+" ? ModifierType.Add : ModifierType.Multiply;
        var modifier = new Modifier(modifierType, value, attribute);
        _spec.Modifiers.Add(modifier);
        _spec.Derivation = $"{entity}.{toAttribute}";
        return this;
    }

    /// <summary>
    /// Adds a condition that must be met for the buff to activate.
    /// </summary>
    /// <param name="conditionSpec">The condition specification (e.g., "is_burning" or "not is_burning").</param>
    /// <returns>This builder for method chaining.</returns>
    public BuffBuilder JustIf(string conditionSpec)
    {
        if (!string.IsNullOrWhiteSpace(conditionSpec))
        {
            _spec.Conditions.Add(conditionSpec);
        }
        return this;
    }

    /// <summary>
    /// Registers an event type as an activation trigger for this buff.
    /// </summary>
    /// <typeparam name="TEvent">The event type that triggers this buff.</typeparam>
    /// <returns>This builder for method chaining.</returns>
    public BuffBuilder Whenever(string triggerName) 
    {
        _spec.ActivationTriggers.Add(triggerName);
        return this;
    }

    /// <summary>
    /// Sets the source attribute for derivation. Modifiers will derive from this attribute (self or target entity) to the modifier's attribute.
    /// </summary>
    /// <param name="entity">Either "self" to derive from the source entity (when propagated) or "target" to derive from the target entity.</param>
    /// <param name="attributeName">The attribute name to derive from (e.g., "defence", "attack").</param>
    /// <returns>This builder for method chaining.</returns>
    public BuffBuilder WithDerivation(string entity, string attributeName)
    {
        if (string.IsNullOrWhiteSpace(entity))
            throw new ArgumentException("Entity must be 'self' or 'target'.", nameof(entity));
        if (string.IsNullOrWhiteSpace(attributeName))
            throw new ArgumentException("Attribute name cannot be null or empty.", nameof(attributeName));

        var entityLower = entity.ToLowerInvariant();
        if (entityLower != "self" && entityLower != "target")
            throw new ArgumentException("Entity must be 'self' or 'target'.", nameof(entity));

        _spec.Derivation = $"{entityLower}.{attributeName}";
        return this;
    }

    /// <summary>
    /// Configures the buff to propagate to entities of specified type.
    /// </summary>
    /// <typeparam name="T">The type that should receive this buff.</typeparam>
    /// <returns>This builder for method chaining.</returns>
    public BuffBuilder PropagatesToType(string buffstateType)
    {
        _spec.PropagatesToTypes.Add(buffstateType);
        return this;
    }

    /// <summary>
    /// Sets the maximum number of times this buff can be stacked.
    /// </summary>
    /// <param name="maxStack">The maximum number of stacks.</param>
    /// <returns>This builder for method chaining.</returns>
    public BuffBuilder Stacks(int maxStack)
    {
        _spec.MaxStack = maxStack;
        return this;
    }

    /// <summary>
    /// Sets the duration of the buff in seconds.
    /// </summary>
    /// <param name="durationSeconds">The duration in seconds. Use -1 for infinite duration.</param>
    /// <returns>This builder for method chaining.</returns>
    public BuffBuilder WithDuration(int durationSeconds)
    {
        _spec.DurationSeconds = durationSeconds;
        return this;
    }

    /// <summary>Builds and returns the buff specification, registering it to the context.</summary>
    public BuffSpec Build()
    {
        if (_context is null)
            throw new InvalidOperationException("BuffBuilder requires a BuffContext to be provided. Use 'new BuffBuilder(context)' instead of the parameterless constructor.");
        
        _context.BuffSpecs.Register(_spec);
        return _spec;
    }
}
