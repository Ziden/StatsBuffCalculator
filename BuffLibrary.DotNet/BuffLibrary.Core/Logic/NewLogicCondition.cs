using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using BuffLibrary.Core;
using BuffLibrary.Core.Models;

/// <summary>
/// Delegate for condition evaluation functions.
/// </summary>
/// <param name="event">The event to evaluate against.</param>
/// <param name="args">Optional arguments for the condition (e.g., threshold values).</param>
/// <returns>True if the condition is met; otherwise false.</returns>
//public delegate bool NewConditionDelegate(BuffTrigger @event, params string[] args);

public class ConditionLogic
{

    public static bool ApplyAsInactive(Buffable buffable, BuffSpec spec, BuffTrigger? sourceEvent)
    {
         // If there are conditions, evaluate them using sourceEvent
        var shouldApply = spec.Conditions.Count == 0;
        if (spec.Conditions.Count > 0 && sourceEvent is not null)
        {
            foreach (var condition in spec.Conditions)
            {
                if (Evaluate(buffable, condition, sourceEvent))
                {
                    shouldApply = true;
                    break;
                }
            }
        }

        if (!shouldApply)
        {
            // If it didn't apply but has triggers, register for later
            if (spec.ActivationTriggers.Count > 0)
            {
                buffable.AddBuff(spec, DateTime.UtcNow, sourceEvent: null, forceApply: false);
            }
            return true;
        } else
        {
            return false;
        }
    }

    /// <summary>
    /// Evaluates a condition specification (with AND/OR/NOT/parentheses support)
    /// against an event.
    /// 
    /// Examples:
    ///   "coin_type_changed == \"gold\""
    ///   "damage > 10 AND is_critical"
    ///   "NOT (coin_type_changed == \"silver\" OR damage <= 1)"
    /// 
    /// Also supports old-style registered conditions:
    ///   "is_coin_type gold"
    /// </summary>
    public static bool Evaluate(Buffable buffable, string conditionSpec, BuffTrigger @event)
    {
        if (string.IsNullOrWhiteSpace(conditionSpec))
            return true;

        var tokens = Tokenize(conditionSpec);
        var parser = new Parser(tokens, conditionSpec);
        return parser.ParseExpressionAndEvaluate(buffable, @event);
    }

    // =========================================================
    //  Tokenizer
    // =========================================================

    private enum TokenType
    {
        Identifier,
        Number,
        String,
        Operator,   // ==, !=, >, <, >=, <=
        And,        // AND, &&, and
        Or,         // OR, ||, or
        Not,        // NOT, not
        LParen,
        RParen,
    }

    private struct Token
    {
        public TokenType Type;
        public string Text;
        public int StartIndex;
        public int EndIndex; // inclusive
    }

    private static List<Token> Tokenize(string input)
    {
        var tokens = new List<Token>();
        int i = 0;
        int n = input.Length;

        while (i < n)
        {
            char c = input[i];

            // whitespace
            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            // parentheses
            if (c == '(')
            {
                tokens.Add(new Token { Type = TokenType.LParen, Text = "(", StartIndex = i, EndIndex = i });
                i++;
                continue;
            }
            if (c == ')')
            {
                tokens.Add(new Token { Type = TokenType.RParen, Text = ")", StartIndex = i, EndIndex = i });
                i++;
                continue;
            }

            // string literal "..." or '...'
            if (c == '"' || c == '\'')
            {
                char quote = c;
                int start = i;
                i++; // skip opening quote
                int strStart = i;
                while (i < n && input[i] != quote)
                    i++;
                string str = input.Substring(strStart, i - strStart);
                if (i < n && input[i] == quote) i++; // skip closing quote

                tokens.Add(new Token
                {
                    Type = TokenType.String,
                    Text = str,
                    StartIndex = start,
                    EndIndex = i - 1
                });
                continue;
            }

            // operators: ==, !=, >=, <=, >, <, &&, ||
            if (c == '=' || c == '!' || c == '>' || c == '<' || c == '&' || c == '|')
            {
                int start = i;
                if (i + 1 < n)
                {
                    string two = input.Substring(i, 2);
                    if (two == "==" || two == "!=" || two == ">=" || two == "<=" || two == "&&" || two == "||")
                    {
                        tokens.Add(new Token
                        {
                            Type = (two == "&&") ? TokenType.And :
                                   (two == "||") ? TokenType.Or : TokenType.Operator,
                            Text = two,
                            StartIndex = start,
                            EndIndex = start + 1
                        });
                        i += 2;
                        continue;
                    }
                }

                // single-char operators > or <
                if (c == '>' || c == '<')
                {
                    tokens.Add(new Token
                    {
                        Type = TokenType.Operator,
                        Text = new string(c, 1),
                        StartIndex = start,
                        EndIndex = start
                    });
                    i++;
                    continue;
                }

                // lone ! etc - we let it fall through as identifier-ish if encountered
            }

            // number literal (very simple)
            if (char.IsDigit(c) || (c == '.' && i + 1 < n && char.IsDigit(input[i + 1])))
            {
                int start = i;
                i++;
                while (i < n && (char.IsDigit(input[i]) || input[i] == '.'))
                    i++;
                string num = input.Substring(start, i - start);
                tokens.Add(new Token
                {
                    Type = TokenType.Number,
                    Text = num,
                    StartIndex = start,
                    EndIndex = i - 1
                });
                continue;
            }

            // identifier / keywords
            if (char.IsLetter(c) || c == '_')
            {
                int start = i;
                i++;
                while (i < n && (char.IsLetterOrDigit(input[i]) || input[i] == '_'))
                    i++;
                string ident = input.Substring(start, i - start);
                var upper = ident.ToUpperInvariant();

                TokenType tType;
                if (upper == "AND")
                    tType = TokenType.And;
                else if (upper == "OR")
                    tType = TokenType.Or;
                else if (upper == "NOT")
                    tType = TokenType.Not;
                else
                    tType = TokenType.Identifier;

                tokens.Add(new Token
                {
                    Type = tType,
                    Text = ident,
                    StartIndex = start,
                    EndIndex = i - 1
                });
                continue;
            }

            // fallback: treat any other single char as identifier
            {
                int start = i;
                tokens.Add(new Token
                {
                    Type = TokenType.Identifier,
                    Text = new string(c, 1),
                    StartIndex = start,
                    EndIndex = start
                });
                i++;
            }
        }

        return tokens;
    }

    // =========================================================
    //  Parser / Evaluator (recursive descent)
    // =========================================================

    private class Parser
    {
        private readonly List<Token> _tokens;
        private readonly string _source;
        private int _pos;

        public Parser(List<Token> tokens, string source)
        {
            _tokens = tokens;
            _source = source;
            _pos = 0;
        }

        public bool ParseExpressionAndEvaluate(Buffable buffable, BuffTrigger ev)
        {
            if (_tokens.Count == 0)
                return true;

            bool result = ParseOr(buffable, ev);

            // ignore trailing garbage / unexpected tokens
            return result;
        }

        // orExpr := andExpr ( OR andExpr )*
        private bool ParseOr(Buffable buffable, BuffTrigger ev)
        {
            bool left = ParseAnd(buffable, ev);

            while (Match(TokenType.Or))
            {
                bool right = ParseAnd(buffable, ev);
                left = left || right;
            }

            return left;
        }

        // andExpr := unaryExpr ( AND unaryExpr )*
        private bool ParseAnd(Buffable buffable, BuffTrigger ev)
        {
            bool left = ParseUnary(buffable, ev);

            while (Match(TokenType.And))
            {
                bool right = ParseUnary(buffable, ev);
                left = left && right;
            }

            return left;
        }

        // unaryExpr := (NOT)* primary
        private bool ParseUnary(Buffable buffable, BuffTrigger ev)
        {
            bool negate = false;

            while (Match(TokenType.Not))
            {
                negate = !negate;
            }

            bool value = ParsePrimary(buffable, ev);
            return negate ? !value : value;
        }

        // primary := '(' expr ')' | leafCondition
        private bool ParsePrimary(Buffable buffable, BuffTrigger ev)
        {
            if (Match(TokenType.LParen))
            {
                bool inner = ParseOr(buffable, ev);
                Consume(TokenType.RParen); // best-effort
                return inner;
            }

            return ParseLeafCondition(buffable, ev);
        }

        /// <summary>
        /// Leaf condition is everything up to the next AND/OR/RIGHT_PAREN/end.
        /// We then feed that substring into single-condition evaluation.
        /// </summary>
        private bool ParseLeafCondition(Buffable buffable, BuffTrigger ev)
        {
            if (_pos >= _tokens.Count)
                return false;

            int startToken = _pos;

            while (_pos < _tokens.Count &&
                   _tokens[_pos].Type != TokenType.And &&
                   _tokens[_pos].Type != TokenType.Or &&
                   _tokens[_pos].Type != TokenType.RParen)
            {
                _pos++;
            }

            int endToken = _pos - 1;
            if (endToken < startToken)
                return false;

            int startIndex = _tokens[startToken].StartIndex;
            int endIndex = _tokens[endToken].EndIndex;
            string text = _source.Substring(startIndex, endIndex - startIndex + 1);

            return EvaluateSingleCondition(buffable, text, ev);
        }

        private bool Match(TokenType type)
        {
            if (_pos < _tokens.Count && _tokens[_pos].Type == type)
            {
                _pos++;
                return true;
            }
            return false;
        }

        private void Consume(TokenType type)
        {
            if (_pos < _tokens.Count && _tokens[_pos].Type == type)
            {
                _pos++;
            }
        }
    }

    // =========================================================
    //  Single-condition evaluation
    // =========================================================

    // property OP value
    // e.g.: trigger.damage > 10, self.property > 5, self.stats.health > self.stats.attack, 
    //       connected.ship.property > 10, connected.ship.stats.health > 50, trigger.coin_type_changed == "gold"
    // Note: Property source prefix (trigger., self., self.stats., or connected.<type>.) is REQUIRED
    // Right side can also be a property reference
    private static readonly Regex SimpleComparisonRegex = new Regex(
        @"^\s*(?<left>(?:trigger\.|self\.stats\.|self\.|connected\.[A-Za-z_][A-Za-z0-9_]*\.(?:stats\.)?)[A-Za-z_][A-Za-z0-9_]*)\s*(?<op>==|!=|>=|<=|>|<)\s*(?<right>.+?)\s*$",
        RegexOptions.Compiled);

    /// <summary>
    /// Evaluates a single leaf condition:
    /// - Registered condition: "is_coin_type gold"
    /// - Simple comparison: "trigger.damage > 10", "self.property > 5", "self.stats.health > 50", 
    ///   "self.stats.health > self.stats.attack", "connected.ship.level > 10", 
    ///   "connected.ship.stats.health > 50", "trigger.coin_type_changed == \"gold\""
    ///   Note: Property source prefix (trigger., self., self.stats., or connected.&lt;type&gt;.) is REQUIRED
    ///   Both left and right sides can be property references for stat-to-stat comparisons
    /// - Optional leading "not " for backwards compatibility.
    /// </summary>
    public static bool EvaluateSingleCondition(Buffable buffable, string spec, BuffTrigger @event)
    {
        if (string.IsNullOrWhiteSpace(spec))
            return true;

        spec = spec.Trim();

        bool negated = false;
        if (spec.StartsWith("not ", StringComparison.OrdinalIgnoreCase))
        {
            negated = true;
            spec = spec.Substring(4).Trim();
        }

        bool cmp = EvaluateSimpleExpression(buffable, spec, @event);
        return negated ? !cmp : cmp;
    }

    private static bool EvaluateSimpleExpression(Buffable buffable, string spec, BuffTrigger @event)
    {
        var match = SimpleComparisonRegex.Match(spec);
        if (!match.Success)
        {
            // Not understood as a comparison; treat as false.
            TrackError(buffable, ConditionErrorType.InvalidPropertyPath, spec, spec, null, spec);
            return false;
        }

        var left = match.Groups["left"].Value;
        var op = match.Groups["op"].Value;
        var rightRaw = match.Groups["right"].Value.Trim();

        // Resolve left side
        var leftObj = ResolvePropertyValue(buffable, left, @event, spec);
        
        // Always try to resolve right side for error tracking, even if left failed
        var rightObj = ResolvePropertyValue(buffable, rightRaw, @event, spec);
        
        // If left side failed to resolve, return false
        if (leftObj == null)
            return false;

        if (rightObj != null)
        {
            // Both sides are property references - compare directly
            return Compare(leftObj, op, rightObj);
        }

        // Right side is a literal value
        var right = StripQuotes(rightRaw);
        return Compare(leftObj, op, right);
    }

    /// <summary>
    /// Resolves a property value from trigger properties, buffable state properties, buffable attributes (stats),
    /// or connected state properties/stats.
    /// Requires explicit source prefix:
    /// - "trigger.property" - gets from trigger properties
    /// - "self.property" - gets from buffable state properties
    /// - "self.stats.statname" - gets from buffable attributes (stats)
    /// - "connected.<type>.property" - gets from connected state's properties
    /// - "connected.<type>.stats.statname" - gets from connected state's buffable attributes (stats)
    /// </summary>
    private static object? ResolvePropertyValue(Buffable buffable, string propertyPath, BuffTrigger @event, string? conditionSpec = null)
    {
        string propertyName;
        PropertySource source;
        string? connectedType = null;

        // Its a simple value without notation, so its the raw value
        if(!propertyPath.Contains("."))
        {
            return StripQuotes(propertyPath);
        }

        if (propertyPath.StartsWith("trigger.", StringComparison.OrdinalIgnoreCase))
        {
            propertyName = propertyPath.Substring(8); // "trigger." is 8 chars
            source = PropertySource.Trigger;
        }
        else if (propertyPath.StartsWith("self.stats.", StringComparison.OrdinalIgnoreCase))
        {
            propertyName = propertyPath.Substring(11); // "self.stats." is 11 chars
            source = PropertySource.Stats;
        }
        else if (propertyPath.StartsWith("self.", StringComparison.OrdinalIgnoreCase))
        {
            propertyName = propertyPath.Substring(5); // "self." is 5 chars
            source = PropertySource.State;
        }
        else if (propertyPath.StartsWith("connected.", StringComparison.OrdinalIgnoreCase))
        {
            // Parse connected.<type>.property or connected.<type>.stats.statname
            var parts = propertyPath.Substring(10).Split('.'); // "connected." is 10 chars
            if (parts.Length < 2)
            {
                return null; // Invalid format
            }

            connectedType = parts[0];
            
            if (parts[1] == "stats" && parts.Length >= 3)
            {
                // connected.<type>.stats.statname
                propertyName = parts[2];
                source = PropertySource.ConnectedStats;
            }
            else
            {
                // connected.<type>.property
                propertyName = parts[1];
                source = PropertySource.ConnectedState;
            }
        }
        else
        {
            // Property source prefix is required - return null if missing
            TrackError(buffable, ConditionErrorType.InvalidPropertyPath, propertyPath, propertyPath, null, conditionSpec);
            return null;
        }

        switch (source)
        {
            case PropertySource.Trigger:
                if (@event.TriggerProperties.TryGetValue(propertyName, out var triggerValue))
                {
                    return triggerValue;
                }
                TrackError(buffable, ConditionErrorType.TriggerPropertyNotFound, propertyPath, propertyName, null, conditionSpec);
                break;

            case PropertySource.State:
                try
                {
                    var state = buffable.Context.States.GetBuffableState(buffable);
                    if (state.Properties.TryGetValue(propertyName, out var stateValue))
                    {
                        return stateValue;
                    }
                    TrackError(buffable, ConditionErrorType.StatePropertyNotFound, propertyPath, propertyName, null, conditionSpec);
                }
                catch (KeyNotFoundException)
                {
                    // Buffable state not found, return null
                    TrackError(buffable, ConditionErrorType.BuffableStateNotRegistered, propertyPath, "buffable", $"Buffable not registered in context", conditionSpec);
                    return null;
                }
                break;

            case PropertySource.Stats:
                // Access buffable attributes (stats)
                if (buffable.Attributes.TryGetValue(propertyName, out var statValue))
                {
                    return statValue;
                }
                TrackError(buffable, ConditionErrorType.StatNotFound, propertyPath, propertyName, null, conditionSpec);
                break;

            case PropertySource.ConnectedState:
            case PropertySource.ConnectedStats:
                // Find connected state by type
                try
                {
                    var currentState = buffable.Context.States.GetBuffableState(buffable);
                    var connectedState = FindConnectedStateByType(currentState, connectedType!);
                    
                    if (connectedState == null)
                    {
                        TrackError(buffable, ConditionErrorType.ConnectedStateNotFound, propertyPath, connectedType!, $"No connected state of type '{connectedType}' found", conditionSpec);
                        return null; // No connected state of that type found
                    }

                    if (source == PropertySource.ConnectedState)
                    {
                        // Access connected state's properties
                        if (connectedState.Properties.TryGetValue(propertyName, out var connectedValue))
                        {
                            return connectedValue;
                        }
                        TrackError(buffable, ConditionErrorType.ConnectedStatePropertyNotFound, propertyPath, propertyName, $"Connected type: {connectedType}", conditionSpec);
                    }
                    else // ConnectedStats
                    {
                        // Access connected state's buffable attributes (stats)
                        if (connectedState.Buffable.Attributes.TryGetValue(propertyName, out var connectedStatValue))
                        {
                            return connectedStatValue;
                        }
                        TrackError(buffable, ConditionErrorType.ConnectedStateStatNotFound, propertyPath, propertyName, $"Connected type: {connectedType}", conditionSpec);
                    }
                }
                catch (KeyNotFoundException)
                {
                    // Current buffable state not found, return null
                    TrackError(buffable, ConditionErrorType.BuffableStateNotRegistered, propertyPath, "buffable", "Current buffable state not registered in context", conditionSpec);
                    return null;
                }
                break;
        }

        return null;
    }

    /// <summary>
    /// Tracks an error if an error collector is configured in the context.
    /// </summary>
    private static void TrackError(
        Buffable buffable,
        ConditionErrorType errorType,
        string propertyPath,
        string missingName,
        string? context,
        string? conditionSpec)
    {
        var collector = buffable.Context?.ErrorCollector;
        if (collector != null)
        {
            var error = new ConditionEvaluationError(errorType, propertyPath, missingName, context, conditionSpec);
            collector.RecordError(error);
        }
    }

    /// <summary>
    /// Finds a connected state by its PropagationType.
    /// </summary>
    private static BuffableState? FindConnectedStateByType(BuffableState currentState, string type)
    {
        foreach (var connectedState in currentState.ConnectedStates)
        {
            if (string.Equals(connectedState.PropagationType, type, StringComparison.OrdinalIgnoreCase))
            {
                return connectedState;
            }
        }
        return null;
    }

    private enum PropertySource
    {
        Trigger,
        State,
        Stats,
        ConnectedState,
        ConnectedStats
    }

    private static string StripQuotes(string input)
    {
        if (input.Length >= 2)
        {
            if ((input[0] == '"' && input[input.Length - 1] == '"') ||
                (input[0] == '\'' && input[input.Length - 1] == '\''))
            {
                return input.Substring(1, input.Length - 2);
            }
        }
        return input;
    }

    private static bool Compare(object actualObj, string op, object rightObj)
    {
        // If rightObj is a string, try to parse it as a literal value
        if (rightObj is string rightStr)
        {
            return Compare(actualObj, op, rightStr);
        }

        // Both are objects - compare directly
        return CompareObjects(actualObj, op, rightObj);
    }

    private static bool Compare(object actualObj, string op, string right)
    {
        if(actualObj is string s1 && Fix32.TryParse(s1, out var actualDouble) && right is string r2 && Fix32.TryParse(r2, out var rightDouble))
        {
            return CompareValues(actualDouble, rightDouble, op);
        }
        if (actualObj is int i)
        {
            if (!int.TryParse(right, NumberStyles.Any, CultureInfo.InvariantCulture, out var r))
                return false;
            return CompareValues(i, r, op);
        }

        if (actualObj is long l)
        {
            if (!long.TryParse(right, NumberStyles.Any, CultureInfo.InvariantCulture, out var r))
                return false;
            return CompareValues(l, r, op);
        }

        if (actualObj is float f)
        {
            if (!float.TryParse(right, NumberStyles.Any, CultureInfo.InvariantCulture, out var r))
                return false;
            return CompareValues(f, r, op);
        }

        if (actualObj is Fix32 fd)
        {
            if (!Fix32.TryParse(right, out var r))
                return false;
            return CompareValues(fd, r, op);
        }

        if (actualObj is double d)
        {
            if (!double.TryParse(right, NumberStyles.Any, CultureInfo.InvariantCulture, out var r))
                return false;
            return CompareValues(d, r, op);
        }

        if (actualObj is bool b)
        {
            if (!bool.TryParse(right, out var r))
                return false;
            return CompareValues(b, r, op);
        }

        // Fallback: string comparison (case-insensitive)
        var s = actualObj.ToString();
        return CompareValues(s, right, op, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Compares two objects directly (for property-to-property comparisons).
    /// </summary>
    private static bool CompareObjects(object leftObj, string op, object rightObj)
    {
        // Try numeric comparison first
        if (leftObj is Fix32 leftDouble && rightObj is Fix32 rightDouble)
        {
            return CompareValues(leftDouble, rightDouble, op);
        }

        if (leftObj is int leftInt && rightObj is int rightInt)
        {
            return CompareValues(leftInt, rightInt, op);
        }

        if (leftObj is long leftLong && rightObj is long rightLong)
        {
            return CompareValues(leftLong, rightLong, op);
        }

        if (leftObj is float leftFloat && rightObj is float rightFloat)
        {
            return CompareValues(leftFloat, rightFloat, op);
        }

        // Try converting both to double for comparison
        if (TryConvertToDouble(leftObj, out var leftD) && TryConvertToDouble(rightObj, out var rightD))
        {
            return CompareValues(leftD, rightD, op);
        }

        // Fallback: string comparison (case-insensitive)
        var leftStr = leftObj?.ToString() ?? "";
        var rightStr = rightObj?.ToString() ?? "";
        return CompareValues(leftStr, rightStr, op, StringComparer.OrdinalIgnoreCase);
    }

    private static bool TryConvertToDouble(object obj, out double value)
    {
        value = 0;
        if (obj == null) return false;

        if (obj is double d)
        {
            value = d;
            return true;
        }

        if (obj is int i)
        {
            value = i;
            return true;
        }

        if (obj is long l)
        {
            value = l;
            return true;
        }

        if (obj is float f)
        {
            value = f;
            return true;
        }

        if (obj is string s && double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
        {
            value = parsed;
            return true;
        }

        return false;
    }

    private static bool CompareValues<T>(T actual, T expected, string op) where T : IComparable<T>
    {
        int cmp = actual.CompareTo(expected);

        switch (op)
        {
            case "==": return cmp == 0;
            case "!=": return cmp != 0;
            case ">":  return cmp > 0;
            case "<":  return cmp < 0;
            case ">=": return cmp >= 0;
            case "<=": return cmp <= 0;
            default:   return false;
        }
    }

    private static bool CompareValues(string actual, string expected, string op, StringComparer comparer)
    {
        int cmp = comparer.Compare(actual, expected);

        switch (op)
        {
            case "==": return cmp == 0;
            case "!=": return cmp != 0;
            case ">":  return cmp > 0;
            case "<":  return cmp < 0;
            case ">=": return cmp >= 0;
            case "<=": return cmp <= 0;
            default:   return false;
        }
    }
}
