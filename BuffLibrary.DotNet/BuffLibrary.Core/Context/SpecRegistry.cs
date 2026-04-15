
using System;
using System.Collections.Generic;
using BuffLibrary.Core.Models;


/// <summary>
/// Thread-safe registry for buff specifications (instance-based).
/// </summary>
public class BuffSpecRegistry
{
    private readonly Dictionary<int, BuffSpec> _registry = new();
    /// <summary>Registers a buff specification.</summary>
    public void Register(BuffSpec spec) =>  _registry[spec.BuffId] = spec;
    
    /// <summary>Retrieves a buff specification by ID.</summary>
    public BuffSpec? Get(int id) =>
        _registry.TryGetValue(id, out var spec) ? spec : null;
}