namespace BuffLibrary.Core;

/// <summary>
/// Container for all buff-related registries and services.
/// Provides a single point of access for buff specifications, conditions etc.
/// Instance-based design allows multiple independent buff contexts (e.g., for multiple games).
/// </summary>
public class BuffContext
{
    /// <summary>
    /// Buffable states which tells type of buffables and current properties to match conditions
    /// </summary>
    public BuffableStates States { get; } = new();

    /// <summary>
    /// Buff spec registry which tells how each buff should behave
    /// </summary>
    public BuffSpecRegistry BuffSpecs { get; } = new();

    /// <summary>
    /// Schemas registry which holds property schemas for buffables and triggers so we can validate property maps
    /// </summary>
    public SchemaRegistry Schemas { get; } = new();

    /// <summary>
    /// Optional error collector for tracking condition evaluation errors.
    /// Set this to enable error tracking for debugging, logging, and metrics.
    /// </summary>
    public IConditionErrorCollector? ErrorCollector { get; set; }

    public BuffableState RegisterState(BuffableState state) => States.RegisterState(state); // TODO: Remove this method
}
