

using System;
using System.Collections.Generic;
using BuffLibrary.Core.Models;

public class BuffableStates 
{
    internal Dictionary<string, List<BuffableState>> StatesPerType = new();
    internal Dictionary<Buffable, BuffableState> States = new();

    public void ConnectStates(BuffableState stateA, BuffableState stateB)
    {
        if (!stateA.ConnectedStates.Contains(stateB))
        {
            stateA.ConnectedStates.Add(stateB);
        }
        if (!stateB.ConnectedStates.Contains(stateA))
        {
            stateB.ConnectedStates.Add(stateA);
        }
    }

    public BuffableState RegisterState(BuffableState state)
    {
        var typeName = state.PropagationType;
        if (!StatesPerType.ContainsKey(typeName))
        {
            StatesPerType[typeName] = new List<BuffableState>();
        }
        StatesPerType[typeName].Add(state);
        States[state.Buffable] = state;
        return state;
    }

     public BuffableState GetBuffableState(Buffable buffable) {
        if (States.TryGetValue(buffable, out var state))
        {
            return state;
        }
        throw new KeyNotFoundException("Buffable state not found in context.");
    }

    public IReadOnlyList<BuffableState> GetStatesByType(string typeName)
    {
        if (StatesPerType.TryGetValue(typeName, out var entities))
        {
            return entities;
        }
        return Array.Empty<BuffableState>();
    }

    public void Clear()
    {
        StatesPerType.Clear();
        States.Clear();
    }
}