using System;
using Xunit;
using BuffLibrary.Core;
using BuffLibrary.Core.Models;
using BuffLibrary.Core.Builders;
using BuffLibrary.Tests;

namespace BuffLibrary.Tests.Conditions
{
    public static class CTestAttributes
    {
        public const string ATK = "atk";
        public const string DEF = "def";
    }

    public class ConditionsTests : BuffTestBase
    {
        [Fact]
        public void TestBasicConditionFailing()
        {
            
            var buffable = new Buffable(Context);
            var buff = new BuffBuilder(Context, 5)
                .JustIf("trigger.nonexistent_property == 1")
                .Modify("+", 30, CTestAttributes.DEF)
                .Build();

            BuffLibApi.AddBuff(buffable, buff, new BuffTrigger(buffable, "CompleteBuilding"));
            Assert.False(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
        }

        

        [Fact]
        public void NegatingCondition()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffBuilder(Context, 5)
                .JustIf("NOT (trigger.nonexistent_property == 1)")
                .Modify("+", 30, CTestAttributes.DEF)
                .Build();

            BuffLibApi.AddBuff(buffable, buff, new BuffTrigger(buffable, "CompleteBuilding"));
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
        }

        [Fact]
        public void ConditionSwitchingBuff()
        {
            var buffable = new Buffable(Context);
            
            // Register buffable state with Burning property
            var state = new BuffableState
            {
                Buffable = buffable,
                PropagationType = "TestType",
                Properties = { ["Burning"] = "0" }
            };
            Context.States.RegisterState(state);
            
            var buff = new BuffSpec(5);
            buff.ActivationTriggers.Clear();
            buff.Conditions.Clear();
            buff.ActivationTriggers.Add("DamageTrigger");
            buff.DeactivationTriggers.Add("DamageTrigger");
            buff.Conditions.Add("self.Burning == \"1\"");
            buff.Modifiers.Add(new Modifier(ModifierType.Add, 30, CTestAttributes.DEF));
            Context.BuffSpecs.Register(buff);

            // Add buff (should register trigger, not apply)
            BuffLibApi.AddBuff(buffable, buff, new BuffTrigger(buffable, "CompleteBuilding"));
            Assert.False(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(0, buffable.Attributes[CTestAttributes.DEF]);

            // Now make it burn and trigger
            state.Properties["Burning"] = "1";
            BuffLibApi.CallTrigger(new BuffTrigger(buffable, "DamageTrigger"));

            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(30, buffable.Attributes[CTestAttributes.DEF]);
            Assert.True(buffable.DeactivationTriggers.ContainsKey("DamageTrigger"));
            Assert.Contains(buff.BuffId, buffable.DeactivationTriggers["DamageTrigger"]);
            Assert.Single(buffable.Attributes.GetData(CTestAttributes.DEF).History);

            // Now stop burning and call event to remove
            state.Properties["Burning"] = "0";
            BuffLibApi.CallTrigger(new BuffTrigger(buffable, "DamageTrigger"));

            Assert.False(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            // After removal, deactivation trigger should be cleaned up
            var hasDeactivation = buffable.DeactivationTriggers.TryGetValue("DamageTrigger", out var list) && list.Contains(buff.BuffId);
            Assert.False(hasDeactivation);
            Assert.Equal(0, buffable.Attributes[CTestAttributes.DEF]);
            Assert.Empty(buffable.Attributes.GetData(CTestAttributes.DEF).History);

            // Burn again
            state.Properties["Burning"] = "1";
            BuffLibApi.CallTrigger(new BuffTrigger(buffable, "DamageTrigger"));
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(30, buffable.Attributes[CTestAttributes.DEF]);
        }

        [Fact]
        public void ConditionParameters()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffSpec(5);
            buff.ActivationTriggers.Clear();
            buff.Conditions.Clear();
            buff.ActivationTriggers.Add("DamageTrigger");
            buff.DeactivationTriggers.Add("DamageTrigger");
            buff.Conditions.Add("trigger.Damage > 10");
            buff.Modifiers.Add(new Modifier(ModifierType.Add, 30, CTestAttributes.DEF));
            Context.BuffSpecs.Register(buff);

            // Add buff (register only)
            BuffLibApi.AddBuff(buffable, buff, new BuffTrigger(buffable, "CompleteBuilding"));

            // Lower damage than threshold
            BuffLibApi.CallTrigger(new BuffTrigger(buffable, "DamageTrigger", ("Damage", "8")));
            Assert.False(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(0, buffable.Attributes[CTestAttributes.DEF]);

            // Higher damage - note: trigger properties are case-sensitive
            BuffLibApi.CallTrigger(new BuffTrigger(buffable, "DamageTrigger", ("Damage", "12")));
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(30, buffable.Attributes[CTestAttributes.DEF]);
        }

        [Fact]
        public void ReuseConditionsWithAbstraction()
        {
            // economy events
            var buffable = new Buffable(Context);

            // Buffs
            var bonusMineGoldBuff = new BuffBuilder(Context).Modify("+", 5, CTestAttributes.DEF).Whenever("MineTrigger").JustIf("trigger.coin_type_changed == \"gold\"").Build();
            var bonusLootCopperSilverBuff = new BuffBuilder(Context).Modify("+", 5, CTestAttributes.ATK).Whenever("LootTrigger").JustIf("trigger.coin_type_changed == \"copper\" OR trigger.coin_type_changed == \"silver\"").Build();

            BuffLibApi.AddBuff(buffable, bonusLootCopperSilverBuff, new BuffTrigger(buffable, "CompleteBuilding"));
            BuffLibApi.AddBuff(buffable, bonusMineGoldBuff, new BuffTrigger(buffable, "CompleteBuilding"));

            // Mine silver -> no buffs
            BuffLibApi.CallTrigger(new PlayerMineCoinsEvent(buffable, "silver", 10).ToTrigger());
            Assert.Empty(buffable.ActiveBuffs);

            // Mine gold -> mine gold buff applied
            var trig = new PlayerMineCoinsEvent(buffable, "gold", 10).ToTrigger();
            BuffLibApi.CallTrigger(trig);
            Assert.True(buffable.ActiveBuffs.ContainsKey(bonusMineGoldBuff.BuffId));

            // Loot gold -> should not activate loot buff
            BuffLibApi.CallTrigger(new PlayerLootEnemyEvent(buffable, "gold", 10).ToTrigger());
            Assert.False(buffable.ActiveBuffs.ContainsKey(bonusLootCopperSilverBuff.BuffId));

            // Loot silver -> should activate
            BuffLibApi.CallTrigger(new PlayerLootEnemyEvent(buffable, "silver", 10).ToTrigger());
            Assert.True(buffable.ActiveBuffs.ContainsKey(bonusLootCopperSilverBuff.BuffId));
        }

        // Economy event classes
        public class EconomyEvent 
        {
            public Buffable Buffable { get; }
            public string coin_type_changed { get; }
            public double coin_amount { get; }
            public BuffTrigger Trigger;
            public EconomyEvent(Buffable b, string coinType, double amount, string triggerName)
            {
                Buffable = b;
                coin_type_changed = coinType;
                coin_amount = amount;
                Trigger = new BuffTrigger(Buffable, triggerName, ("coin_type_changed", coin_type_changed), ("coin_amount", coin_amount.ToString()));
                
            }

            public BuffTrigger ToTrigger() {
                return Trigger;;
            }
        }

        public class PlayerMineCoinsEvent : EconomyEvent
        {
            public PlayerMineCoinsEvent(Buffable b, string coinType, double amount) : base(b, coinType, amount, "MineTrigger") { }
        }

        public class PlayerLootEnemyEvent : EconomyEvent
        {
            public PlayerLootEnemyEvent(Buffable b, string coinType, double amount) : base(b, coinType, amount, "LootTrigger") { }
        }
    }
 
}
