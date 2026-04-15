using System.Collections.Generic;
using BuffLibrary.Core.Models;

namespace BuffLibrary.Core;

/// <summary>
/// Base class for all buff-related events.
/// </summary>
public sealed class BuffTrigger
{
    /// <summary>The buffable entity associated with this event.</summary>
    public Buffable Buffable { get; }

    public string TriggerType;

    public Dictionary<string, object> TriggerProperties { get; } = new Dictionary<string, object>();

    /// <summary>Initializes a new buff event.</summary>
    public BuffTrigger(Buffable buffable, string triggerType, params (string Key, string Value)[] properties)
    {
        Buffable = buffable ?? throw new System.ArgumentNullException(nameof(buffable));
        TriggerType = triggerType;
        foreach (var (key, value) in properties)
        {
            TriggerProperties[key] = value;
        }
    }
}
