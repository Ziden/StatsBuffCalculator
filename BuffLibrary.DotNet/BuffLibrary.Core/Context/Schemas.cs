
using System.Collections.Generic;


public class SchemaRegistry
{
    private readonly Dictionary<string, PropertySchema> _triggerSchemas = new ();
    private readonly Dictionary<string, PropertySchema> _buffableStateSchema = new ();

    public void RegisterTrigger(string name, params (string PropertyName, PropertyType Type)[] properties)
    {
        var schema = new PropertySchema();
        foreach (var (propertyName, type) in properties)
        {
            schema.MandatoryProperties[propertyName] = type;
        }
        _triggerSchemas[name] = schema;
    }

    public void RegisterMandatoryBuffableProperties(string buffableType, params (string PropertyName, PropertyType Type)[] properties)
    {
        var schema = new PropertySchema();
        foreach (var (propertyName, type) in properties)
        {
            schema.MandatoryProperties[propertyName] = type;
        }
        _buffableStateSchema[buffableType] = schema;
    }
}

public class PropertySchema
{
    public Dictionary<string, PropertyType> MandatoryProperties = new ();
}

public class AcceptedProperty
{
    public string Name;
    public PropertyType Type;
}

public enum PropertyType
{
    Number, Bool, String
}