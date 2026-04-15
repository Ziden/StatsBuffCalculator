using System;
using System.Linq;
using BuffLibrary.Core;
using BuffLibrary.Core.Builders;
using BuffLibrary.Core.Models;
using BuffLibrary.Tests;
using Xunit;

namespace BuffLibrary.Tests.Derivation;

public static class DerivationTestAttributes
{
    public const string ATK = "atk";
    public const string DEF = "def";
    public const string HP = "hp";
}

public class BuffDerivationTests : BuffTestBase
{

    [Fact]
    public void SimpleDerivation()
    {
        var buffable = new Buffable(Context);
        buffable.Attributes[DerivationTestAttributes.ATK] = 100;

        // 50% of ATK derives to DEF
        // modifier.Attribute = DEF (target), ToAttribute = target.atk (source)
        var buff = new BuffBuilder(Context)
            .Modify("%", 0.5, DerivationTestAttributes.DEF)
            .WithDerivation("target", DerivationTestAttributes.ATK)
            .Build();

        BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);

        // Player should have 50% of 100 = 50 DEF
        Assert.Equal(50, buffable.Attributes[DerivationTestAttributes.DEF]);
        Assert.Equal(100, buffable.Attributes[DerivationTestAttributes.ATK]);
        Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));

        // Check derivation was registered
        var atkData = buffable.Attributes.GetData(DerivationTestAttributes.ATK);
        Assert.True(atkData.Derivations.ContainsKey(DerivationTestAttributes.DEF));
    }

    [Fact]
    public void DerivationModificationHistory()
    {
        var buffable = new Buffable(Context);
        buffable.Attributes[DerivationTestAttributes.ATK] = 100;

        var buff = new BuffBuilder(Context)
            .Modify("%", 0.5, DerivationTestAttributes.DEF)
            .WithDerivation("self", DerivationTestAttributes.ATK)
            .Build();

        BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);

        // Check the modification in DEF attribute history
        var defData = buffable.Attributes.GetData(DerivationTestAttributes.DEF);
        Assert.NotEmpty(defData.History);

        var modification = defData.History.Values.First();

        // The original modifier stays on the target attribute; the source attribute is stored in the derivation metadata.
        Assert.Equal(Fix32.FromDouble(0.5), modification.Modifier.Value);
        Assert.Equal(DerivationTestAttributes.DEF, modification.Modifier.Attribute);
        Assert.Equal(ModifierType.Multiply, modification.Modifier.Type);

        // Derivated modifier should be +50 to DEF
        Assert.NotNull(modification.DerivatatedModifier);
        Assert.Equal(50, modification.DerivatatedModifier.Value);
        Assert.Equal(DerivationTestAttributes.DEF, modification.DerivatatedModifier.Attribute);
        // Derived modifiers are now FinalAdd (applied after multiplication)
        Assert.Equal(ModifierType.FinalAdd, modification.DerivatatedModifier.Type);

        Assert.Equal(buff.BuffId, modification.BuffId);
    }

    [Fact]
    public void ChangingSourceAttributeAffectsDerivatatedAttribute()
    {
        var buffable = new Buffable(Context);
        buffable.Attributes[DerivationTestAttributes.ATK] = 100;

        // 50% of ATK derives to DEF
        var buff = new BuffBuilder(Context)
            .Modify("%", 0.5, DerivationTestAttributes.DEF)
            .WithDerivation("target", DerivationTestAttributes.ATK)
            .Build();

        BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);

        Assert.Equal(50, buffable.Attributes[DerivationTestAttributes.DEF]);
        Assert.Equal(100, buffable.Attributes[DerivationTestAttributes.ATK]);

        // Add +100 attack
        var buff2 = new BuffBuilder(Context)
            .Modify("+", 100, DerivationTestAttributes.ATK)
            .Build();

        BuffLibApi.AddBuff(Context, buffable, buff2, DateTime.UtcNow);

        // Now ATK should be 200, DEF should be 50% of 200 = 100
        Assert.Equal(200, buffable.Attributes[DerivationTestAttributes.ATK]);
        Assert.Equal(100, buffable.Attributes[DerivationTestAttributes.DEF]);

        // Remove the ATK buff
        BuffLibApi.RemoveBuff(Context, buffable, buff2.BuffId);

        // ATK back to 100, DEF back to 50
        Assert.Equal(100, buffable.Attributes[DerivationTestAttributes.ATK]);
        Assert.Equal(50, buffable.Attributes[DerivationTestAttributes.DEF]);
    }

    [Fact]
    public void RemovingDerivationBuffUpdatesDerivatedAttributes()
    {
        var buffable = new Buffable(Context);
        buffable.Attributes[DerivationTestAttributes.ATK] = 100;
        buffable.Attributes[DerivationTestAttributes.DEF] = 100;

        // 50% of ATK derives to DEF
        var buff1 = new BuffBuilder(Context)
            .Modify("%", 0.5, DerivationTestAttributes.DEF)
            .WithDerivation("target", DerivationTestAttributes.ATK)
            .Build();

        BuffLibApi.AddBuff(Context, buffable, buff1, DateTime.UtcNow);

        // 50% of DEF derives to HP
        var buff2 = new BuffBuilder(Context)
            .Modify("%", 0.5, DerivationTestAttributes.HP)
            .WithDerivation("target", DerivationTestAttributes.DEF)
            .Build();

        BuffLibApi.AddBuff(Context, buffable, buff2, DateTime.UtcNow);

        // DEF = 100 + (50% of 100) = 150
        // HP = 50% of 150 = 75
        Assert.Equal(150, buffable.Attributes[DerivationTestAttributes.DEF]);
        Assert.Equal(75, buffable.Attributes[DerivationTestAttributes.HP]);

        // Remove the first buff (50% of ATK to DEF)
        BuffLibApi.RemoveBuff(Context, buffable, buff1.BuffId);

        // DEF = 100 (base only)
        // HP = 50% of 100 = 50
        Assert.Equal(100, buffable.Attributes[DerivationTestAttributes.DEF]);
        Assert.Equal(50, buffable.Attributes[DerivationTestAttributes.HP]);
    }

    [Fact]
    public void MultipleDerivationsChained()
    {
        var buffable = new Buffable(Context);
        buffable.Attributes[DerivationTestAttributes.ATK] = 100;

        // Create a chain: 50% of ATK to DEF, 50% of DEF to HP
        var buff1 = new BuffBuilder(Context)
            .Modify("%", 0.5, DerivationTestAttributes.DEF)
            .WithDerivation("target", DerivationTestAttributes.ATK)
            .Build();

        var buff2 = new BuffBuilder(Context)
            .Modify("%", 0.5, DerivationTestAttributes.HP)
            .WithDerivation("target", DerivationTestAttributes.DEF)
            .Build();

        BuffLibApi.AddBuff(Context, buffable, buff1, DateTime.UtcNow);
        BuffLibApi.AddBuff(Context, buffable, buff2, DateTime.UtcNow);

        // DEF = 50% of 100 = 50
        // HP = 50% of 50 = 25
        Assert.Equal(50, buffable.Attributes[DerivationTestAttributes.DEF]);
        Assert.Equal(25, buffable.Attributes[DerivationTestAttributes.HP]);

        // Add +100 ATK
        var buff3 = new BuffBuilder(Context)
            .Modify("+", 100, DerivationTestAttributes.ATK)
            .Build();

        BuffLibApi.AddBuff(Context, buffable, buff3, DateTime.UtcNow);

        // ATK = 200
        // DEF = 50% of 200 = 100
        // HP = 50% of 100 = 50
        Assert.Equal(200, buffable.Attributes[DerivationTestAttributes.ATK]);
        Assert.Equal(100, buffable.Attributes[DerivationTestAttributes.DEF]);
        Assert.Equal(50, buffable.Attributes[DerivationTestAttributes.HP]);
    }


    [Fact]
    public void PropagationWithDerivation()
    {
        var player = new Buffable(Context);
        player.Attributes[DerivationTestAttributes.ATK] = 100;
        player.Attributes[DerivationTestAttributes.DEF] = 50;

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
        castle.Attributes[DerivationTestAttributes.DEF] = 50;
        var castleBuff = new BuffBuilder(Context)
            .ModifyWithDerivation("%", 0.5, DerivationTestAttributes.ATK, "self", DerivationTestAttributes.DEF)
            .PropagatesToType("Player")
            .Build();

        BuffLibApi.AddBuff(Context, castle, castleBuff, DateTime.UtcNow);

        // 50% of castle's 50 DEF = 25 ATK derived to player
        Assert.Equal(125, player.Attributes[DerivationTestAttributes.ATK]); // 100 base + 25 derived
    }

}
