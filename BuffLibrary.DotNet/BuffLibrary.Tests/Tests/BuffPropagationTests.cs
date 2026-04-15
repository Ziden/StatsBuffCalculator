using System;
using System.Collections.Generic;
using BuffLibrary.Core;
using BuffLibrary.Core.Builders;
using BuffLibrary.Core.Models;
using BuffLibrary.Tests;
using Xunit;

namespace BuffLibrary.Tests.Propagation;

/// <summary>Test attributes for propagation tests.</summary>
public static class PropagationTestAttributes
{
    public const string ATK = "atk";
    public const string DEF = "def";
    public const string HP = "hp";
}

public class BuffPropagationTests : BuffTestBase
{
    [Fact]
    public void SimplePropagation()
    {
        var player = new Buffable(Context);
        player.Attributes[PropagationTestAttributes.ATK] = 100;

        var castle = new Buffable(Context);

        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player,
        });

        Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        });

        // Castle buff +50 ATK that propagates to players
        var castleBuff = new BuffBuilder(Context)
            .Modify("+", 50, PropagationTestAttributes.ATK)
            .PropagatesToType("Player")
            .Build();

        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);

        // Buff should be in both castle and player
        Assert.True(castle.ActiveBuffs.ContainsKey(castleBuff.BuffId));
        Assert.True(player.ActiveBuffs.ContainsKey(castleBuff.BuffId));

        // Player ATK should be 100 + 50 = 150
        Assert.Equal(150, player.Attributes[PropagationTestAttributes.ATK]);
    }

    [Fact]
    public void PropagationModifyingSource()
    {
        var player = new Buffable(Context);
        player.Attributes[PropagationTestAttributes.ATK] = 100;

        var castle = new Buffable(Context);

        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player,
        });

        Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        });

        // Castle buff +50 ATK that propagates to both castle and players
        var castleBuff = new BuffBuilder(Context)
            .Modify("+", 50, PropagationTestAttributes.ATK)
            .PropagatesToType("Castle")
            .PropagatesToType("Player")
            .Build();

        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);

        // Player and castle should both get the buff
        Assert.True(castle.ActiveBuffs.ContainsKey(castleBuff.BuffId));
        Assert.True(player.ActiveBuffs.ContainsKey(castleBuff.BuffId));

        // Both should have +50 ATK
        Assert.Equal(150, player.Attributes[PropagationTestAttributes.ATK]);
        Assert.Equal(50, castle.Attributes[PropagationTestAttributes.ATK]);
    }

    [Fact]
    public void RemovingPropagation()
    {
        var player = new Buffable(Context);
        player.Attributes[PropagationTestAttributes.ATK] = 100;

        var castleBuff = new BuffBuilder(Context)
            .Modify("%", 0.5, PropagationTestAttributes.ATK)
            .PropagatesToType("Player")
            .Build();

        var castle = new Buffable(Context);

            Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player,
        });

        Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        });

        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);
        Assert.Equal(150, player.Attributes[PropagationTestAttributes.ATK]);

        BuffLibApi.RemoveBuff(castle, castleBuff.BuffId);
        Assert.Equal(100, player.Attributes[PropagationTestAttributes.ATK]);
    }

    [Fact]
    public void MultiplePlayersReceivePropagation()
    {
        var player1 = new Buffable(Context);
        player1.Attributes[PropagationTestAttributes.ATK] = 100;

        var player2 = new Buffable(Context);
        player2.Attributes[PropagationTestAttributes.ATK] = 200;

        var castle = new Buffable(Context);

        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player1,
        });

        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player2,
        });

        Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        });

        var castleBuff = new BuffBuilder(Context)
            .Modify("+", 50, PropagationTestAttributes.ATK)
            .PropagatesToType("Player")
            .Build();

        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);

        // Both players should have received the buff
        Assert.True(player1.ActiveBuffs.ContainsKey(castleBuff.BuffId));
        Assert.True(player2.ActiveBuffs.ContainsKey(castleBuff.BuffId));

        // Both should have +50 ATK
        Assert.Equal(150, player1.Attributes[PropagationTestAttributes.ATK]);
        Assert.Equal(250, player2.Attributes[PropagationTestAttributes.ATK]);
    }

    [Fact]
    public void EquipmentPropagationToOwner()
    {
        var player = new Buffable(Context);
        player.Attributes[PropagationTestAttributes.ATK] = 100;

        var equipment = new Buffable(Context);

        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player,
        });

        Context.RegisterState(new BuffableState() {
            PropagationType = "Equipment",
            Buffable = equipment,
        });

        // Equipment buff that propagates to player owner
        var equipmentBuff = new BuffBuilder(Context)
            .Modify("+", 30, PropagationTestAttributes.ATK)
            .PropagatesToType("Player")
            .Build();

        BuffLibApi.AddBuff(Context, equipment, equipmentBuff, DateTime.UtcNow);

        // Player should have the buff
        Assert.True(player.ActiveBuffs.ContainsKey(equipmentBuff.BuffId));
        Assert.Equal(130, player.Attributes[PropagationTestAttributes.ATK]);
    }

    [Fact]
    public void PropagationWithDerivation()
    {
        var player = new Buffable(Context);
        player.Attributes[PropagationTestAttributes.ATK] = 100;
        player.Attributes[PropagationTestAttributes.DEF] = 50;

        var castle = new Buffable(Context);

        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player,
        }); 

        Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        }); 

        // Castle has 50 DEF (we'll set it), buff derives 50% of castle's DEF to player's ATK, and propagates to players
        castle.Attributes[PropagationTestAttributes.DEF] = 50;
        var castleBuff = new BuffBuilder(Context)
            .Modify("%", 0.5, PropagationTestAttributes.ATK)
            .WithDerivation("self", PropagationTestAttributes.DEF)
            .PropagatesToType("Player")
            .Build();

        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);

        // 50% of castle's 50 DEF = 25 ATK derived to player
        Assert.Equal(125, player.Attributes[PropagationTestAttributes.ATK]); // 100 base + 25 derived
    }

    [Fact]
    public void NoPropagationWithoutConfiguration()
    {
        var player = new Buffable(Context);
        player.Attributes[PropagationTestAttributes.ATK] = 100;

        var castle = new Buffable(Context);

         Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player,
        }); 

        Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        }); 

        // Buff with no propagation configuration
        var castleBuff = new BuffBuilder(Context)
            .Modify("+", 50, PropagationTestAttributes.ATK)
            .Build();

        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);

        // Only castle should have the buff, not the player
        Assert.True(castle.ActiveBuffs.ContainsKey(castleBuff.BuffId));
        Assert.False(player.ActiveBuffs.ContainsKey(castleBuff.BuffId));

        // Only castle ATK affected
        Assert.Equal(50, castle.Attributes[PropagationTestAttributes.ATK]);
        Assert.Equal(100, player.Attributes[PropagationTestAttributes.ATK]);
    }

    [Fact]
    public void InactivatingPropagationTarget()
    {
        var player = new Buffable(Context);
        var castle = new Buffable(Context);

        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player,
        }); 

        Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        }); 

        // A castle buff +50 ATK that propagates to players
        var castleBuff = new BuffBuilder(Context)
            .Modify("+", 50, PropagationTestAttributes.ATK)
            .PropagatesToType("Player")
            .Build();

        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);
        Assert.Equal(50, player.Attributes[PropagationTestAttributes.ATK]);

        // Remove buff from the player (not from source)
        BuffLibApi.RemoveBuff(player, castleBuff.BuffId);

        // Buff should be removed from player but still in castle
        Assert.False(player.ActiveBuffs.ContainsKey(castleBuff.BuffId));
        Assert.True(castle.ActiveBuffs.ContainsKey(castleBuff.BuffId));
        Assert.Equal(0, player.Attributes[PropagationTestAttributes.ATK]);
    }

    [Fact]
    public void InactivatingPropagator()
    {
        var player = new Buffable(Context);
        var castle = new Buffable(Context);

         Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player,
        }); 

        Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        }); 

        // A castle buff +50 ATK that propagates to players
        var castleBuff = new BuffBuilder(Context)
            .Modify("+", 50, PropagationTestAttributes.ATK)
            .PropagatesToType("Player")
            .Build();

        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);
        Assert.Equal(50, player.Attributes[PropagationTestAttributes.ATK]);

        // Remove buff from source (castle)
        BuffLibApi.RemoveBuff(castle, castleBuff.BuffId);

        // Buff should be removed from both castle and player
        Assert.False(castle.ActiveBuffs.ContainsKey(castleBuff.BuffId));
        Assert.False(player.ActiveBuffs.ContainsKey(castleBuff.BuffId));
        Assert.Equal(0, player.Attributes[PropagationTestAttributes.ATK]);
    }

    [Fact]
    public void PropagationConditionAndTrigger()
    {
        var player1 = new Buffable(Context);
        player1.Attributes[PropagationTestAttributes.ATK] = 100;

        var player2 = new Buffable(Context);
        player2.Attributes[PropagationTestAttributes.ATK] = 200;

        var castle = new Buffable(Context);

        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player1,
        }); 

         Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player2,
        }); 

        Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        }); 

        // A castle buff that propagates 50% ATK to players
        var castleBuff = new BuffBuilder(Context)
            .Modify("%", 0.5, PropagationTestAttributes.ATK)
            .PropagatesToType("Player")
            .Build();

        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);

        // Both players should have the buff applied immediately (propagation during add)
        Assert.True(castle.ActiveBuffs.ContainsKey(castleBuff.BuffId));
        Assert.True(player1.ActiveBuffs.ContainsKey(castleBuff.BuffId));
        Assert.True(player2.ActiveBuffs.ContainsKey(castleBuff.BuffId));

        // Both players should have 50% bonus ATK
        Assert.Equal(150, player1.Attributes[PropagationTestAttributes.ATK]);
        Assert.Equal(300, player2.Attributes[PropagationTestAttributes.ATK]);
    }

    [Fact]
    public void PropagationRegistersNoTriggersWhenNoTriggersSpecified()
    {
        var player = new Buffable(Context);
        player.Attributes[PropagationTestAttributes.ATK] = 50;
        player.Attributes[PropagationTestAttributes.DEF] = 75;

        var equipment = new Buffable(Context);
        equipment.Attributes[PropagationTestAttributes.ATK] = 100;

        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player,
        }); 

        Context.RegisterState(new BuffableState() {
            PropagationType = "Equipment",
            Buffable = equipment,
        }); 

        var castle = new Buffable(Context);

        // Buff with no triggers that propagates to player
        var buff1 = new BuffBuilder(Context)
            .Modify("%", 0.5, PropagationTestAttributes.DEF)
            .PropagatesToType("Player")
            .Build();

        BuffLibApi.AddBuff(Context, equipment, buff1, DateTime.UtcNow);

        // Since there are no activation triggers (auto-applies) and no propagation triggers,
        // no triggers should be registered
        Assert.Empty(equipment.ActivationTriggers);
        Assert.Empty(player.ActivationTriggers);

        // Add another buff with propagation
        var buff2 = new BuffBuilder(Context)
            .Modify("%", 0.5, PropagationTestAttributes.ATK)
            .PropagatesToType("Player")
            .Build();

        BuffLibApi.AddBuff(Context, equipment, buff2, DateTime.UtcNow);

        // Still no triggers should be registered for propagation
        Assert.Empty(equipment.ActivationTriggers);
        Assert.Empty(player.ActivationTriggers);
    }

    [Fact]
    public void PropagationToMultipleTargetTypes()
    {
        var player = new Buffable(Context);
        player.Attributes[PropagationTestAttributes.ATK] = 50;

        var equipment = new Buffable(Context);
        equipment.Attributes[PropagationTestAttributes.ATK] = 100;

        var castle = new Buffable(Context);

        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player,
        }); 

        Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        }); 

        Context.RegisterState(new BuffableState() {
            PropagationType = "Equipment",
            Buffable = equipment,
        }); 

        // Buff that propagates to both Player and Equipment types
        var buff = new BuffBuilder(Context)
            .Modify("+", 25, PropagationTestAttributes.ATK)
            .PropagatesToType("Player")
            .PropagatesToType("Equipment")
            .Build();

        BuffLibApi.AddBuff(Context, castle, buff, DateTime.UtcNow);

        // Castle should have the buff
        Assert.True(castle.ActiveBuffs.ContainsKey(buff.BuffId));

        // Player should have the buff (propagated)
        Assert.True(player.ActiveBuffs.ContainsKey(buff.BuffId));
        Assert.Equal(75, player.Attributes[PropagationTestAttributes.ATK]);

        Assert.True(equipment.ActiveBuffs.ContainsKey(buff.BuffId));
        Assert.Equal(125, equipment.Attributes[PropagationTestAttributes.ATK]);
    }

    [Fact]
    public void PropagationAvoidsCircularReferences()
    {
        var player1 = new Buffable(Context);
        player1.Attributes[PropagationTestAttributes.ATK] = 100;

        var player2 = new Buffable(Context);
        player2.Attributes[PropagationTestAttributes.ATK] = 100;

        var castle = new Buffable(Context);

        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player1,
        }); 

        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player2,
        }); 

        Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        }); 

        // Buff that propagates to TestPlayer (should apply to player1 and player2 once each)
        var buff = new BuffBuilder(Context)
            .Modify("+", 50, PropagationTestAttributes.ATK)
            .PropagatesToType("Player")
            .Build();

        BuffLibApi.AddBuff(Context, castle, buff, DateTime.UtcNow);

        // Both players should have the buff exactly once (no duplication)
        Assert.True(player1.ActiveBuffs.ContainsKey(buff.BuffId));
        Assert.True(player2.ActiveBuffs.ContainsKey(buff.BuffId));

        // Check stack count is 1 (not duplicated)
        Assert.Equal(1, player1.ActiveBuffs[buff.BuffId].Stack);
        Assert.Equal(1, player2.ActiveBuffs[buff.BuffId].Stack);

        // ATK values should reflect single buff application
        Assert.Equal(150, player1.Attributes[PropagationTestAttributes.ATK]);
        Assert.Equal(150, player2.Attributes[PropagationTestAttributes.ATK]);
    }

    [Fact]
    public void PropagationWithStacks()
    {
        var player = new Buffable(Context);

        var castle = new Buffable(Context);


        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player,
        }); 

        Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        }); 

        // A global castle buff of +50 ATK that can stack up to 3 times and propagates to players
        var castleBuff = new BuffBuilder(Context)
            .Modify("+", 50, PropagationTestAttributes.ATK)
            .PropagatesToType("Player")
            .Stacks(3)
            .Build();

        // Add the first stack
        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);
        Assert.Equal(50, player.Attributes[PropagationTestAttributes.ATK]);
        Assert.Equal(1, player.ActiveBuffs[castleBuff.BuffId].Stack);
        Assert.Equal(1, castle.ActiveBuffs[castleBuff.BuffId].Stack);

        // Add a second stack
        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);
        Assert.Equal(2, player.ActiveBuffs[castleBuff.BuffId].Stack);
        Assert.Equal(2, castle.ActiveBuffs[castleBuff.BuffId].Stack);
        Assert.Equal(100, player.Attributes[PropagationTestAttributes.ATK]);

        // Add the third stack
        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);
        Assert.Equal(150, player.Attributes[PropagationTestAttributes.ATK]);

        // An extra stack should not propagate the buff anymore (max stacks reached)
        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);
        Assert.Equal(150, player.Attributes[PropagationTestAttributes.ATK]);
    }

    [Fact]
    public void Test3LevelWithConnections()
    {
        var player = new Buffable(Context);
        var castle = new Buffable(Context);
        var playerEquipment = new Buffable(Context);
        var castleEquipment = new Buffable(Context);

        var playerState = Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player,
        }); 

        var playerEqState = Context.RegisterState(new BuffableState() {
            PropagationType = "Equipment",
            Buffable = playerEquipment,
        }); 

        var castleEqState = Context.RegisterState(new BuffableState() {
            PropagationType = "Equipment",
            Buffable = castleEquipment,
        }); 

        var castleState = Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        }); 

        Context.States.ConnectStates(castleState, castleEqState);
        Context.States.ConnectStates(castleState, playerState);
        Context.States.ConnectStates(playerState, playerEqState);

        // A global castle buff of +50 ATK that can stack up to 3 times and propagates to players
        var castleBuff = new BuffBuilder(Context)
            .Modify("+", 50, PropagationTestAttributes.ATK)
            .PropagatesToType("Equipment")
            .Build();

        // Add the first stack
        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);

        // Player should not have received it because it does not propagate to players
        Assert.False(player.ActiveBuffs.ContainsKey(castleBuff.BuffId));

        // Player equipment is of the propagation type but its not connected so it should not propagate 
        Assert.False(playerEquipment.ActiveBuffs.ContainsKey(castleBuff.BuffId));
   
        // Castle equipment is connected to the castle so it should receive the buff
        Assert.True(castleEquipment.ActiveBuffs.ContainsKey(castleBuff.BuffId));
    }

    [Fact]
    public void InactivatingPropagatedBuffStackFromSource()
    {
        var player = new Buffable(Context);

        var castle = new Buffable(Context);

        Context.RegisterState(new BuffableState() {
            PropagationType = "Player",
            Buffable = player,
        }); 

        Context.RegisterState(new BuffableState() {
            PropagationType = "Castle",
            Buffable = castle,
        }); 


        // A global castle buff of +50 ATK that can stack and propagates to players
        var castleBuff = new BuffBuilder(Context)
            .Modify("+", 50, PropagationTestAttributes.ATK)
            .PropagatesToType("Player")
            .Stacks(3)
            .Build();

        // Add three stacks of the buff
        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);
        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);
        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);
        Assert.Equal(150, player.Attributes[PropagationTestAttributes.ATK]);

        // Stacks are added both to source as well as to propagation target
        Assert.Equal(3, player.ActiveBuffs[castleBuff.BuffId].Stack);
        Assert.Equal(3, castle.ActiveBuffs[castleBuff.BuffId].Stack);

        // Remove the buff from the source - this removes ALL stacks (propagates to targets as well)
        BuffLibApi.RemoveBuff(castle, castleBuff.BuffId);

        // Buff should be completely removed from both castle and player
        Assert.False(castle.ActiveBuffs.ContainsKey(castleBuff.BuffId));
        Assert.False(player.ActiveBuffs.ContainsKey(castleBuff.BuffId));
        Assert.Equal(0, player.Attributes[PropagationTestAttributes.ATK]);
        Assert.Equal(0, castle.Attributes[PropagationTestAttributes.ATK]);
    }
}
