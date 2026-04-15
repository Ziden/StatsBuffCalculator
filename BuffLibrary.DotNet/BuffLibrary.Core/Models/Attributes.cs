using System;
using System.Collections.Generic;
using BuffLibrary.Core.Models;

namespace BuffLibrary.Core;

/// <summary>
/// Static utility class for attribute management.
/// </summary>
public static class BuffAttributes
{
    /// <summary>
    /// Container for all attributes of a buffable entity.
    /// Manages attribute values with buff modifiers applied.
    /// </summary>
    public sealed class BuffableAttributes
    {
        private BuffContext _context;
        private readonly Dictionary<string, AttributeData> _data = new();
        public BuffableAttributes(BuffContext context)
        {
            _context = context;
        }
        
        /// <summary>Gets or sets an attribute value.</summary>
        public Fix32 this[string attributeId]
        {
            get
            {
                var data = GetOrCreateData(attributeId);
                return data.FinalValue;
            }
            set // mainly for faster testing, sets as an additive for flat number
            {
                var data = GetOrCreateData(attributeId);
                data.ModAdd = value;
                data.ModMult = 0;
                data.ModFinalAdd = 0;
                data.Calculate();
            }
        }

        /// <summary>Gets the attribute data for the specified attribute.</summary>
        public AttributeData GetData(string attributeId) => GetOrCreateData(attributeId);

        /// <summary>Tries to get an attribute value.</summary>
        public bool TryGetValue(string attributeId, out Fix32 value)
        {
            if (_data.TryGetValue(attributeId, out var data))
            {
                value = data.FinalValue;
                return true;
            }
            value = Fix32.Zero;
            return false;
        }

        private AttributeData GetOrCreateData(string attributeId)
        {
            if (!_data.TryGetValue(attributeId, out var data))
            {
                data = new AttributeData();
                _data[attributeId] = data;
            }
            return data;
        }
    }
}
