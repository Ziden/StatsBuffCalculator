using System;
using System.Collections.Generic;
using BuffLibrary.Core;
using BuffLibrary.Core.Models;
using Xunit;


public abstract class TestData 
{
    protected Buffable _buffable;
    protected BuffTrigger _trigger;
    protected BuffContext _context = new BuffContext();

    protected TestData()
    {
        _buffable = new Buffable(_context);
        _trigger = new BuffTrigger(_buffable, "TestTrigger");
        _trigger.TriggerProperties.Clear();
    }
}

public class ConditionParsingTests : TestData
{
    [Fact]
    public void Evaluate_NumberGreaterThan_True()
    {
        _trigger.TriggerProperties["damage"] = "15";

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.damage > 10", _trigger);

        Assert.True(result);
    }


    [Fact]
    public void Evaluate_NumberLessOrEqual_False()
    {
        _trigger.TriggerProperties["damage"] = "5";

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.damage > 10", _trigger);

        Assert.False(result);
    }

     [Fact]
    public void EvaluateSingle_NumberLessOrEqual_False()
    {
        _trigger.TriggerProperties["damage"] = "5";

        bool result = ConditionLogic.EvaluateSingleCondition(_buffable, "trigger.damage > 10", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_NumberEqual_True()
    {
        _trigger.TriggerProperties["stacks"] = 3;

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.stacks == 3", _trigger);

        Assert.True(result);
    }

    // ---------- String comparisons ----------

    [Fact]
    public void Evaluate_StringEquals_DoubleQuotes_True()
    {
        _trigger.TriggerProperties["coin_type_changed"] = "gold";

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.coin_type_changed == \"gold\"", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_StringEquals_SingleQuotes_True()
    {
        _trigger.TriggerProperties["coin_type_changed"] = "gold";

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.coin_type_changed == 'gold'", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_StringNotEquals_True()
    {
        _trigger.TriggerProperties["coin_type_changed"] = "silver";

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.coin_type_changed != \"gold\"", _trigger);

        Assert.True(result);
    }

    // ---------- Bool comparisons ----------

    [Fact]
    public void Evaluate_BoolTrue_Comparison_True()
    {
        _trigger.TriggerProperties["is_critical"] = true;

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.is_critical == true", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_BoolFalse_Comparison_False()
    {
        _trigger.TriggerProperties["is_critical"] = false;

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.is_critical == true", _trigger);

        Assert.False(result);
    }

    // ---------- AND / OR / NOT / parentheses ----------

    [Fact]
    public void Evaluate_AndOperator_BothTrue_True()
    {
        _trigger.TriggerProperties["damage"] = 20;
        _trigger.TriggerProperties["is_critical"] = "true";

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.damage > 10 AND trigger.is_critical == true", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_AndOperator_OneFalse_False()
    {
        _trigger.TriggerProperties["damage"] = 8;
        _trigger.TriggerProperties["is_critical"] = "true";

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.damage > 10 AND trigger.is_critical == true", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_OrOperator_OneTrue_True()
    {
        _trigger.TriggerProperties["damage"] = 8;
        _trigger.TriggerProperties["is_critical"] = "true";

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.damage > 10 OR trigger.is_critical == true", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_OrOperator_BothFalse_False()
    {
        _trigger.TriggerProperties["damage"] = 8;
        _trigger.TriggerProperties["is_critical"] = false;

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.damage > 10 OR trigger.is_critical == true", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_NotUnaryOperator_TrueBecomesFalse()
    {
        _trigger.TriggerProperties["is_critical"] = "true";

        bool result = ConditionLogic.Evaluate(_buffable, "NOT trigger.is_critical == true", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_NotUnaryAndOldStyleNot_Prefix_True()
    {
        _trigger.TriggerProperties["is_critical"] = false;

        // old leaf-level "not " is handled as well
        bool result = ConditionLogic.Evaluate(_buffable, "not trigger.is_critical == true", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_Parentheses_PrecedenceCorrect()
    {
        _trigger.TriggerProperties["damage"] = 5;
        _trigger.TriggerProperties["is_critical"] = true;
        _trigger.TriggerProperties["some_flag"] = false;

        // (trigger.damage > 10 OR trigger.is_critical == true) AND trigger.some_flag == false
        bool result = ConditionLogic.Evaluate(
            _buffable,
            "(trigger.damage > 10 OR trigger.is_critical == true) AND trigger.some_flag == false",
            _trigger
        );

        // left side: false OR true => true; true AND false => false
        // Wait: some_flag == false is true, so final: true AND true => true
        Assert.True(result);
    }

    [Fact]
    public void Evaluate_Parentheses_ComplexExpression()
    {
        _trigger.TriggerProperties["coin_type_changed"] = "gold";
        _trigger.TriggerProperties["damage"] = 12;
        _trigger.TriggerProperties["is_critical"] = false;

        // (trigger.coin_type_changed == "gold" AND trigger.damage > 10) OR trigger.is_critical == true
        bool result = ConditionLogic.Evaluate(
            _buffable,
            "(trigger.coin_type_changed == \"gold\" AND trigger.damage > 10) OR trigger.is_critical == true",
            _trigger
        );

        Assert.True(result);
    }

    // ---------- Registered conditions integration ----------

    [Fact]
    public void Evaluate_RegisteredCondition_UsedAsLeaf()
    {
        _trigger.TriggerProperties["damage"] = 25;

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.damage > 10", _trigger);
        Assert.True(result);
    }

    [Fact]
    public void Evaluate_RegisteredCondition_InComplexExpression()
    {
        _trigger.TriggerProperties["coin_type_changed"] = "gold";
        _trigger.TriggerProperties["damage"] = 5;

        // trigger.coin_type_changed == gold AND trigger.damage < 10
        bool result = ConditionLogic.Evaluate(
            _buffable,
            "trigger.coin_type_changed == gold AND trigger.damage < 10",
            _trigger
        );

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_UnknownProperty_ReturnsFalse()
    {
        bool result = ConditionLogic.Evaluate(_buffable, "trigger.nonexistent > 0", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_PropertyWithoutPrefix_ReturnsFalse()
    {
        _trigger.TriggerProperties["damage"] = "15";

        // Property without prefix should return false (prefix is required)
        bool result = ConditionLogic.Evaluate(_buffable, "damage > 10", _trigger);

        Assert.False(result);
    }

    // ---------- Property source prefixes (trigger. and self.) ----------

    [Fact]
    public void Evaluate_TriggerPrefix_ExplicitlyGetsFromTrigger()
    {
        _trigger.TriggerProperties["damage"] = "15";

        bool result = ConditionLogic.Evaluate(_buffable, "trigger.damage > 10", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_TriggerPrefix_WithSelfPropertyInState_StillUsesTrigger()
    {
        // Set up buffable state with a property
        var state = new BuffableState
        {
            Buffable = _buffable,
            PropagationType = "TestType",
            Properties = { ["damage"] = "5" }
        };
        _context.States.RegisterState(state);

        // Set trigger property with same name but different value
        _trigger.TriggerProperties["damage"] = "15";

        // trigger.damage should use trigger value (15), not state value (5)
        bool result = ConditionLogic.Evaluate(_buffable, "trigger.damage > 10", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_SelfPrefix_GetsFromBuffableState()
    {
        var state = new BuffableState
        {
            Buffable = _buffable,
            PropagationType = "TestType",
            Properties = { ["health"] = "80" }
        };
        _context.States.RegisterState(state);

        bool result = ConditionLogic.Evaluate(_buffable, "self.health > 50", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_SelfPrefix_WithTriggerPropertyWithSameName_StillUsesState()
    {
        var state = new BuffableState
        {
            Buffable = _buffable,
            PropagationType = "TestType",
            Properties = { ["damage"] = "20" }
        };
        _context.States.RegisterState(state);

        // Set trigger property with same name but different value
        _trigger.TriggerProperties["damage"] = "5";

        // self.damage should use state value (20), not trigger value (5)
        bool result = ConditionLogic.Evaluate(_buffable, "self.damage > 10", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_SelfPrefix_PropertyNotFound_ReturnsFalse()
    {
        // Register state but without the property
        var state = new BuffableState
        {
            Buffable = _buffable,
            PropagationType = "TestType",
            Properties = { ["other_property"] = "value" }
        };
        _context.States.RegisterState(state);

        bool result = ConditionLogic.Evaluate(_buffable, "self.nonexistent > 0", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_SelfPrefix_NoStateRegistered_ReturnsFalse()
    {
        // Don't register any state
        bool result = ConditionLogic.Evaluate(_buffable, "self.health > 0", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_MixedPrefixes_InComplexExpression()
    {
        var state = new BuffableState
        {
            Buffable = _buffable,
            PropagationType = "TestType",
            Properties = { ["health"] = "80" }
        };
        _context.States.RegisterState(state);

        _trigger.TriggerProperties["damage"] = "15";
        _trigger.TriggerProperties["is_critical"] = true;

        // Mix trigger and self properties in one expression
        bool result = ConditionLogic.Evaluate(
            _buffable,
            "trigger.damage > 10 AND self.health > 50 AND trigger.is_critical == true",
            _trigger
        );

        Assert.True(result);
    }

    // ---------- Stats access (self.stats.) ----------

    [Fact]
    public void Evaluate_SelfStats_CompareToLiteral_True()
    {
        _buffable.Attributes["health"] = 100;

        bool result = ConditionLogic.Evaluate(_buffable, "self.stats.health > 50", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_SelfStats_CompareToLiteral_False()
    {
        _buffable.Attributes["health"] = 30;

        bool result = ConditionLogic.Evaluate(_buffable, "self.stats.health > 50", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_SelfStats_CompareStats_True()
    {
        _buffable.Attributes["health"] = 100;
        _buffable.Attributes["attack"] = 50;

        // health > attack
        bool result = ConditionLogic.Evaluate(_buffable, "self.stats.health > self.stats.attack", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_SelfStats_CompareStats_False()
    {
        _buffable.Attributes["health"] = 30;
        _buffable.Attributes["attack"] = 50;

        // health > attack (should be false)
        bool result = ConditionLogic.Evaluate(_buffable, "self.stats.health > self.stats.attack", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_SelfStats_EqualComparison_True()
    {
        _buffable.Attributes["health"] = 100;
        _buffable.Attributes["max_health"] = 100;

        bool result = ConditionLogic.Evaluate(_buffable, "self.stats.health == self.stats.max_health", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_SelfStats_EqualComparison_False()
    {
        _buffable.Attributes["health"] = 80;
        _buffable.Attributes["max_health"] = 100;

        bool result = ConditionLogic.Evaluate(_buffable, "self.stats.health == self.stats.max_health", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_SelfStats_CompareStatsWithGreaterThanOrEqual_True()
    {
        _buffable.Attributes["health"] = 100;
        _buffable.Attributes["attack"] = 100;

        bool result = ConditionLogic.Evaluate(_buffable, "self.stats.health >= self.stats.attack", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_SelfStats_MissingStat_ReturnsFalse()
    {
        // Don't set any stats

        bool result = ConditionLogic.Evaluate(_buffable, "self.stats.nonexistent > 0", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_SelfStats_MixedWithOtherSources()
    {
        var state = new BuffableState
        {
            Buffable = _buffable,
            PropagationType = "TestType",
            Properties = { ["level"] = "10" }
        };
        _context.States.RegisterState(state);

        _buffable.Attributes["health"] = 100;
        _trigger.TriggerProperties["damage"] = "15";

        // Mix stats, state properties, and trigger properties
        bool result = ConditionLogic.Evaluate(
            _buffable,
            "self.stats.health > 50 AND self.level == 10 AND trigger.damage > 10",
            _trigger
        );

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_SelfStats_CompareStatsInComplexExpression()
    {
        _buffable.Attributes["health"] = 100;
        _buffable.Attributes["attack"] = 50;
        _buffable.Attributes["defense"] = 75;

        // (health > attack) AND (defense > attack)
        bool result = ConditionLogic.Evaluate(
            _buffable,
            "(self.stats.health > self.stats.attack) AND (self.stats.defense > self.stats.attack)",
            _trigger
        );

        Assert.True(result);
    }

    // ---------- Connected state access (connected.<type>.) ----------

    [Fact]
    public void Evaluate_ConnectedState_PropertyAccess_True()
    {
        // Create two buffables and connect them
        var player = _buffable;
        var ship = new Buffable(_context);

        var playerState = new BuffableState
        {
            Buffable = player,
            PropagationType = "Player"
        };
        _context.States.RegisterState(playerState);

        var shipState = new BuffableState
        {
            Buffable = ship,
            PropagationType = "Ship",
            Properties = { ["level"] = "15" }
        };
        _context.States.RegisterState(shipState);

        _context.States.ConnectStates(playerState, shipState);

        // Access connected ship's property
        bool result = ConditionLogic.Evaluate(player, "connected.Ship.level > 10", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_ConnectedState_PropertyAccess_False()
    {
        var player = _buffable;
        var ship = new Buffable(_context);

        var playerState = new BuffableState
        {
            Buffable = player,
            PropagationType = "Player"
        };
        _context.States.RegisterState(playerState);

        var shipState = new BuffableState
        {
            Buffable = ship,
            PropagationType = "Ship",
            Properties = { ["level"] = "5" }
        };
        _context.States.RegisterState(shipState);

        _context.States.ConnectStates(playerState, shipState);

        bool result = ConditionLogic.Evaluate(player, "connected.Ship.level > 10", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_ConnectedState_StatsAccess_True()
    {
        var player = _buffable;
        var ship = new Buffable(_context);

        var playerState = new BuffableState
        {
            Buffable = player,
            PropagationType = "Player"
        };
        _context.States.RegisterState(playerState);

        var shipState = new BuffableState
        {
            Buffable = ship,
            PropagationType = "Ship"
        };
        _context.States.RegisterState(shipState);

        _context.States.ConnectStates(playerState, shipState);

        ship.Attributes["health"] = 100;

        // Access connected ship's stats
        bool result = ConditionLogic.Evaluate(player, "connected.Ship.stats.health > 50", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_ConnectedState_CompareStats_True()
    {
        var player = _buffable;
        var ship = new Buffable(_context);

        var playerState = new BuffableState
        {
            Buffable = player,
            PropagationType = "Player"
        };
        _context.States.RegisterState(playerState);

        var shipState = new BuffableState
        {
            Buffable = ship,
            PropagationType = "Ship"
        };
        _context.States.RegisterState(shipState);

        _context.States.ConnectStates(playerState, shipState);

        player.Attributes["attack"] = 50;
        ship.Attributes["defense"] = 30;

        // Compare player's attack to ship's defense
        bool result = ConditionLogic.Evaluate(player, "self.stats.attack > connected.Ship.stats.defense", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_ConnectedState_NoConnection_ReturnsFalse()
    {
        var player = _buffable;
        var ship = new Buffable(_context);

        var playerState = new BuffableState
        {
            Buffable = player,
            PropagationType = "Player"
        };
        _context.States.RegisterState(playerState);

        var shipState = new BuffableState
        {
            Buffable = ship,
            PropagationType = "Ship",
            Properties = { ["level"] = "15" }
        };
        _context.States.RegisterState(shipState);

        // Don't connect them

        bool result = ConditionLogic.Evaluate(player, "connected.Ship.level > 10", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_ConnectedState_WrongType_ReturnsFalse()
    {
        var player = _buffable;
        var castle = new Buffable(_context);

        var playerState = new BuffableState
        {
            Buffable = player,
            PropagationType = "Player"
        };
        _context.States.RegisterState(playerState);

        var castleState = new BuffableState
        {
            Buffable = castle,
            PropagationType = "Castle",
            Properties = { ["level"] = "15" }
        };
        _context.States.RegisterState(castleState);

        _context.States.ConnectStates(playerState, castleState);

        // Try to access Ship type, but only Castle is connected
        bool result = ConditionLogic.Evaluate(player, "connected.Ship.level > 10", _trigger);

        Assert.False(result);
    }

    [Fact]
    public void Evaluate_ConnectedState_MultipleConnections_FindsCorrectType()
    {
        var player = _buffable;
        var ship = new Buffable(_context);
        var castle = new Buffable(_context);

        var playerState = new BuffableState
        {
            Buffable = player,
            PropagationType = "Player"
        };
        _context.States.RegisterState(playerState);

        var shipState = new BuffableState
        {
            Buffable = ship,
            PropagationType = "Ship",
            Properties = { ["level"] = "20" }
        };
        _context.States.RegisterState(shipState);

        var castleState = new BuffableState
        {
            Buffable = castle,
            PropagationType = "Castle",
            Properties = { ["level"] = "10" }
        };
        _context.States.RegisterState(castleState);

        _context.States.ConnectStates(playerState, shipState);
        _context.States.ConnectStates(playerState, castleState);

        // Should find Ship, not Castle
        bool result = ConditionLogic.Evaluate(player, "connected.Ship.level > 15", _trigger);

        Assert.True(result);
    }

    [Fact]
    public void Evaluate_ConnectedState_MixedWithOtherSources()
    {
        var player = _buffable;
        var ship = new Buffable(_context);

        var playerState = new BuffableState
        {
            Buffable = player,
            PropagationType = "Player",
            Properties = { ["player_level"] = "10" }
        };
        _context.States.RegisterState(playerState);

        var shipState = new BuffableState
        {
            Buffable = ship,
            PropagationType = "Ship",
            Properties = { ["ship_level"] = "15" }
        };
        _context.States.RegisterState(shipState);

        _context.States.ConnectStates(playerState, shipState);

        player.Attributes["health"] = 100;
        ship.Attributes["defense"] = 50;
        _trigger.TriggerProperties["damage"] = "20";

        // Mix all sources: self property, self stats, connected property, connected stats, trigger
        bool result = ConditionLogic.Evaluate(
            player,
            "self.player_level == 10 AND self.stats.health > 50 AND connected.Ship.ship_level > 10 AND connected.Ship.stats.defense > 30 AND trigger.damage > 15",
            _trigger
        );

        Assert.True(result);
    }

    // ---------- Error tracking ----------

    [Fact]
    public void Evaluate_ErrorTracking_TriggerPropertyNotFound()
    {
        var collector = new InMemoryConditionErrorCollector();
        _context.ErrorCollector = collector;

        // Try to access non-existent trigger property
        ConditionLogic.Evaluate(_buffable, "trigger.nonexistent > 0", _trigger);

        Assert.Equal(1, collector.Count);
        var error = collector.Errors[0];
        Assert.Contains("trigger.nonexistent", error.ToString());
        Assert.Equal(ConditionErrorType.TriggerPropertyNotFound, error.ErrorType);
        Assert.Equal("trigger.nonexistent", error.PropertyPath);
        Assert.Equal("nonexistent", error.MissingName);
    }

    [Fact]
    public void Evaluate_ErrorTracking_StatePropertyNotFound()
    {
        var collector = new InMemoryConditionErrorCollector();
        _context.ErrorCollector = collector;

        var state = new BuffableState
        {
            Buffable = _buffable,
            PropagationType = "TestType",
            Properties = { ["existing"] = "value" }
        };
        _context.States.RegisterState(state);

        // Try to access non-existent state property
        ConditionLogic.Evaluate(_buffable, "self.nonexistent > 0", _trigger);

        Assert.Equal(1, collector.Count);
        var error = collector.Errors[0];
        Assert.Equal(ConditionErrorType.StatePropertyNotFound, error.ErrorType);
        Assert.Equal("self.nonexistent", error.PropertyPath);
        Assert.Equal("nonexistent", error.MissingName);
    }

    [Fact]
    public void Evaluate_ErrorTracking_StatNotFound()
    {
        var collector = new InMemoryConditionErrorCollector();
        _context.ErrorCollector = collector;

        // Try to access non-existent stat
        ConditionLogic.Evaluate(_buffable, "self.stats.nonexistent > 0", _trigger);

        Assert.Equal(1, collector.Count);
        var error = collector.Errors[0];
        Assert.Equal(ConditionErrorType.StatNotFound, error.ErrorType);
        Assert.Equal("self.stats.nonexistent", error.PropertyPath);
        Assert.Equal("nonexistent", error.MissingName);
    }

    [Fact]
    public void Evaluate_ErrorTracking_BuffableStateNotRegistered()
    {
        var collector = new InMemoryConditionErrorCollector();
        _context.ErrorCollector = collector;

        // Try to access state property without registering state
        ConditionLogic.Evaluate(_buffable, "self.property > 0", _trigger);

        Assert.Equal(1, collector.Count);
        var error = collector.Errors[0];
        Assert.Equal(ConditionErrorType.BuffableStateNotRegistered, error.ErrorType);
        Assert.Equal("self.property", error.PropertyPath);
    }

    [Fact]
    public void Evaluate_ErrorTracking_ConnectedStateNotFound()
    {
        var collector = new InMemoryConditionErrorCollector();
        _context.ErrorCollector = collector;

        var playerState = new BuffableState
        {
            Buffable = _buffable,
            PropagationType = "Player"
        };
        _context.States.RegisterState(playerState);

        // Try to access connected state that doesn't exist
        ConditionLogic.Evaluate(_buffable, "connected.Ship.level > 0", _trigger);

        Assert.Equal(1, collector.Count);
        var error = collector.Errors[0];
        Assert.Equal(ConditionErrorType.ConnectedStateNotFound, error.ErrorType);
        Assert.Equal("connected.Ship.level", error.PropertyPath);
        Assert.Equal("Ship", error.MissingName);
        Assert.Contains("No connected state of type 'Ship'", error.Context ?? "");
    }

    [Fact]
    public void Evaluate_ErrorTracking_ConnectedStatePropertyNotFound()
    {
        var collector = new InMemoryConditionErrorCollector();
        _context.ErrorCollector = collector;

        var player = _buffable;
        var ship = new Buffable(_context);

        var playerState = new BuffableState
        {
            Buffable = player,
            PropagationType = "Player"
        };
        _context.States.RegisterState(playerState);

        var shipState = new BuffableState
        {
            Buffable = ship,
            PropagationType = "Ship",
            Properties = { ["existing"] = "value" }
        };
        _context.States.RegisterState(shipState);

        _context.States.ConnectStates(playerState, shipState);

        // Try to access non-existent property in connected state
        ConditionLogic.Evaluate(player, "connected.Ship.nonexistent > 0", _trigger);

        Assert.Equal(1, collector.Count);
        var error = collector.Errors[0];
        Assert.Equal(ConditionErrorType.ConnectedStatePropertyNotFound, error.ErrorType);
        Assert.Equal("connected.Ship.nonexistent", error.PropertyPath);
        Assert.Equal("nonexistent", error.MissingName);
        Assert.Contains("Connected type: Ship", error.Context ?? "");
    }

    [Fact]
    public void Evaluate_ErrorTracking_ConnectedStateStatNotFound()
    {
        var collector = new InMemoryConditionErrorCollector();
        _context.ErrorCollector = collector;

        var player = _buffable;
        var ship = new Buffable(_context);

        var playerState = new BuffableState
        {
            Buffable = player,
            PropagationType = "Player"
        };
        _context.States.RegisterState(playerState);

        var shipState = new BuffableState
        {
            Buffable = ship,
            PropagationType = "Ship"
        };
        _context.States.RegisterState(shipState);

        _context.States.ConnectStates(playerState, shipState);

        // Try to access non-existent stat in connected state
        ConditionLogic.Evaluate(player, "connected.Ship.stats.nonexistent > 0", _trigger);

        Assert.Equal(1, collector.Count);
        var error = collector.Errors[0];
        Assert.Equal(ConditionErrorType.ConnectedStateStatNotFound, error.ErrorType);
        Assert.Equal("connected.Ship.stats.nonexistent", error.PropertyPath);
        Assert.Equal("nonexistent", error.MissingName);
        Assert.Contains("Connected type: Ship", error.Context ?? "");
    }

    [Fact]
    public void Evaluate_ErrorTracking_InvalidPropertyPath()
    {
        var collector = new InMemoryConditionErrorCollector();
        _context.ErrorCollector = collector;

        // Try to use property without prefix (invalid)
        ConditionLogic.Evaluate(_buffable, "invalid > 0", _trigger);

        Assert.Equal(1, collector.Count);
        var error = collector.Errors[0];
        Assert.Equal(ConditionErrorType.InvalidPropertyPath, error.ErrorType);
        Assert.Equal("invalid > 0", error.PropertyPath);
    }

    [Fact]
    public void Evaluate_ErrorTracking_MultipleErrors()
    {
        var collector = new InMemoryConditionErrorCollector();
        _context.ErrorCollector = collector;

        // Evaluate condition with multiple missing properties
        ConditionLogic.Evaluate(_buffable, "trigger.missing1 > self.stats.missing2", _trigger);

        Assert.Equal(2, collector.Count);
        Assert.Contains(collector.Errors, e => e.ErrorType == ConditionErrorType.TriggerPropertyNotFound && e.MissingName == "missing1");
        Assert.Contains(collector.Errors, e => e.ErrorType == ConditionErrorType.StatNotFound && e.MissingName == "missing2");
    }

    [Fact]
    public void Evaluate_ErrorTracking_NoCollector_NoErrors()
    {
        // Don't set error collector
        _context.ErrorCollector = null;

        // Try to access non-existent property
        ConditionLogic.Evaluate(_buffable, "trigger.nonexistent > 0", _trigger);

        // Should not throw, just return false
        // No way to verify errors weren't tracked, but this ensures no exceptions
        Assert.True(true);
    }

    [Fact]
    public void Evaluate_ErrorTracking_ConditionSpecIncluded()
    {
        var collector = new InMemoryConditionErrorCollector();
        _context.ErrorCollector = collector;

        var conditionSpec = "trigger.missing > 10";
        ConditionLogic.Evaluate(_buffable, conditionSpec, _trigger);

        Assert.Equal(1, collector.Count);
        var error = collector.Errors[0];
        Assert.Equal(conditionSpec, error.ConditionSpec);
    }

    [Fact]
    public void Evaluate_ErrorTracking_ComplexExpression_MultipleErrors()
    {
        var collector = new InMemoryConditionErrorCollector();
        _context.ErrorCollector = collector;

        // Complex expression with multiple missing properties
        ConditionLogic.Evaluate(
            _buffable,
            "trigger.missing1 > 0 AND self.stats.missing2 > 0 AND connected.Ship.missing3 > 0",
            _trigger
        );

        // Should track errors for each missing property
        Assert.True(collector.Count >= 3);
    }
}
