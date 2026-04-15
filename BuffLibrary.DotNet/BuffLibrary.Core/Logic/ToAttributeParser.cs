using System;

namespace BuffLibrary.Core.Extensions;

/// <summary>
/// Helper class to parse ToAttribute strings that support self.attribute and target.attribute syntax.
/// </summary>
public static class ToAttributeParser
{
    /// <summary>
    /// Parses a ToAttribute string to extract the prefix (self/target) and attribute name.
    /// </summary>
    /// <param name="toAttribute">The ToAttribute string (e.g., "self.defence" or "target.attack").</param>
    /// <param name="attributeName">The extracted attribute name (e.g., "defence" or "attack").</param>
    /// <returns>True if it's "self", false if it's "target", throws exception if invalid format.</returns>
    /// <exception cref="ArgumentException">Thrown when ToAttribute doesn't start with "self." or "target."</exception>
    public static bool ParseToAttribute(string toAttribute, out string attributeName)
    {
        if (string.IsNullOrWhiteSpace(toAttribute))
        {
            throw new ArgumentException("ToAttribute cannot be null or empty when derivation is used.", nameof(toAttribute));
        }

        const string selfPrefix = "self.";
        const string targetPrefix = "target.";

        if (toAttribute.StartsWith(selfPrefix, StringComparison.OrdinalIgnoreCase))
        {
            attributeName = toAttribute.Substring(selfPrefix.Length);
            if (string.IsNullOrWhiteSpace(attributeName))
            {
                throw new ArgumentException("ToAttribute must specify an attribute name after 'self.' (e.g., 'self.defence').", nameof(toAttribute));
            }
            return true; // isSelf = true
        }
        else if (toAttribute.StartsWith(targetPrefix, StringComparison.OrdinalIgnoreCase))
        {
            attributeName = toAttribute.Substring(targetPrefix.Length);
            if (string.IsNullOrWhiteSpace(attributeName))
            {
                throw new ArgumentException("ToAttribute must specify an attribute name after 'target.' (e.g., 'target.attack').", nameof(toAttribute));
            }
            return false; // isSelf = false
        }
        else
        {
            throw new ArgumentException(
                $"ToAttribute must start with 'self.' or 'target.' (e.g., 'self.defence' or 'target.attack'). Got: '{toAttribute}'",
                nameof(toAttribute));
        }
    }
}
