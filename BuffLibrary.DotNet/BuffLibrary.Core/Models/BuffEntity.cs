using System.Collections.Generic;
using BuffLibrary.Core.Models;

/// <summary>
/// Represents an entity that can have buffs applied to it, and also have data to match conditions and a Type to define
/// </summary>
public class BuffableState
{
    public Buffable Buffable;
    public Dictionary<string, string> Properties = new Dictionary<string, string>();
    public string PropagationType;

    /// <summary>
    /// Connected states for propagation and condition handling purposes.
    /// </summary>
    public List<BuffableState> ConnectedStates = new List<BuffableState>();
}