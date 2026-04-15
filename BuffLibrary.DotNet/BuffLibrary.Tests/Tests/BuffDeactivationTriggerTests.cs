using System;
using BuffLibrary.Core;
using BuffLibrary.Core.Builders;
using BuffLibrary.Core.Models;
using BuffLibrary.Tests;
using Xunit;

namespace BuffLibrary.Tests
{
    public static class DeactivationTestAttributes
    {
        public const string ATK = "atk";
        public const string DEF = "def";
        public const string HP = "hp";
    }

    public class BuffDeactivationTriggerTests : BuffTestBase
    {
        [Fact]
        public void DeactivationTrigger_WithoutConditions_DoesNotRemoveBuff()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffSpec(1);
            buff.Modifiers.Add(new Modifier(ModifierType.Add, 30, DeactivationTestAttributes.DEF));
            buff.DeactivationTriggers.Add("RemoveTrigger");
            // No conditions - deactivation triggers require conditions to become false
            Context.BuffSpecs.Register(buff);

            // Add buff directly (force apply)
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(30, buffable.Attributes[DeactivationTestAttributes.DEF]);
            Assert.True(buffable.DeactivationTriggers.ContainsKey("RemoveTrigger"));
            Assert.Contains(buff.BuffId, buffable.DeactivationTriggers["RemoveTrigger"]);

            // Fire deactivation trigger - without conditions, buff should NOT be removed
            // (deactivation triggers only remove when conditions become false)
            var trigger = new BuffTrigger(buffable, "RemoveTrigger");
            BuffLibApi.CallTrigger(trigger);

            // Buff should still be active (deactivation triggers need conditions)
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(30, buffable.Attributes[DeactivationTestAttributes.DEF]);
            // Deactivation trigger should be re-registered
            Assert.True(buffable.DeactivationTriggers.ContainsKey("RemoveTrigger"));
        }

        [Fact]
        public void DeactivationTrigger_WithConditions_RemovesBuffWhenConditionsBecomeFalse()
        {
            var buffable = new Buffable(Context);
            
            // Register buffable state with Health property
            var state = new BuffableState
            {
                Buffable = buffable,
                PropagationType = "TestType",
                Properties = { ["Health"] = "100" }
            };
            Context.States.RegisterState(state);

            var buff = new BuffSpec(1);
            buff.Modifiers.Add(new Modifier(ModifierType.Add, 50, DeactivationTestAttributes.ATK));
            buff.DeactivationTriggers.Add("HealthCheckTrigger");
            buff.Conditions.Add("self.Health > 50");
            Context.BuffSpecs.Register(buff);

            // Add buff
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(50, buffable.Attributes[DeactivationTestAttributes.ATK]);

            // Fire trigger with health still above threshold - buff should remain
            state.Properties["Health"] = "75";
            var trigger1 = new BuffTrigger(buffable, "HealthCheckTrigger");
            BuffLibApi.CallTrigger(trigger1);
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(50, buffable.Attributes[DeactivationTestAttributes.ATK]);

            // Fire trigger with health below threshold - buff should be removed
            state.Properties["Health"] = "30";
            var trigger2 = new BuffTrigger(buffable, "HealthCheckTrigger");
            BuffLibApi.CallTrigger(trigger2);
            Assert.False(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(0, buffable.Attributes[DeactivationTestAttributes.ATK]);
        }

        [Fact]
        public void DeactivationTrigger_WithTriggerProperties_RemovesBuffBasedOnTriggerCondition()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffSpec(1);
            buff.Modifiers.Add(new Modifier(ModifierType.Add, 40, DeactivationTestAttributes.DEF));
            buff.DeactivationTriggers.Add("DamageTrigger");
            buff.Conditions.Add("trigger.Damage < 20");
            Context.BuffSpecs.Register(buff);

            // Add buff
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(40, buffable.Attributes[DeactivationTestAttributes.DEF]);

            // Fire trigger with low damage (condition still true) - buff should remain
            var trigger1 = new BuffTrigger(buffable, "DamageTrigger", ("Damage", "10"));
            BuffLibApi.CallTrigger(trigger1);
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(40, buffable.Attributes[DeactivationTestAttributes.DEF]);

            // Fire trigger with high damage (condition becomes false) - buff should be removed
            var trigger2 = new BuffTrigger(buffable, "DamageTrigger", ("Damage", "25"));
            BuffLibApi.CallTrigger(trigger2);
            Assert.False(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(0, buffable.Attributes[DeactivationTestAttributes.DEF]);
        }

        [Fact]
        public void MultipleDeactivationTriggers_AllRegistered_CanRemoveBuffWhenConditionsFalse()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffSpec(1);
            buff.Modifiers.Add(new Modifier(ModifierType.Add, 25, DeactivationTestAttributes.HP));
            buff.DeactivationTriggers.Add("Trigger1");
            buff.DeactivationTriggers.Add("Trigger2");
            buff.DeactivationTriggers.Add("Trigger3");
            buff.Conditions.Add("trigger.ShouldKeep == \"yes\"");
            Context.BuffSpecs.Register(buff);

            // Add buff
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.True(buffable.DeactivationTriggers.ContainsKey("Trigger1"));
            Assert.True(buffable.DeactivationTriggers.ContainsKey("Trigger2"));
            Assert.True(buffable.DeactivationTriggers.ContainsKey("Trigger3"));

            // Fire first trigger with condition false - buff should be removed
            var trigger1 = new BuffTrigger(buffable, "Trigger1", ("ShouldKeep", "no"));
            BuffLibApi.CallTrigger(trigger1);
            Assert.False(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(0, buffable.Attributes[DeactivationTestAttributes.HP]);
        }

        [Fact]
        public void DeactivationTrigger_WhenBuffNotActive_DoesNotError()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffSpec(1);
            buff.Modifiers.Add(new Modifier(ModifierType.Add, 30, DeactivationTestAttributes.DEF));
            buff.DeactivationTriggers.Add("RemoveTrigger");
            Context.BuffSpecs.Register(buff);

            // Don't add the buff, but fire the trigger anyway
            var trigger = new BuffTrigger(buffable, "RemoveTrigger");
            BuffLibApi.CallTrigger(trigger);

            // Should not error, and buff should still not be active
            Assert.False(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(0, buffable.Attributes[DeactivationTestAttributes.DEF]);
        }

        [Fact]
        public void DeactivationTrigger_WithMultipleConditions_AnyFalseRemovesBuff()
        {
            var buffable = new Buffable(Context);
            
            // Register buffable state
            var state = new BuffableState
            {
                Buffable = buffable,
                PropagationType = "TestType",
                Properties = { ["Health"] = "100", ["Shield"] = "50" }
            };
            Context.States.RegisterState(state);

            var buff = new BuffSpec(1);
            buff.Modifiers.Add(new Modifier(ModifierType.Add, 60, DeactivationTestAttributes.ATK));
            buff.DeactivationTriggers.Add("StatusCheckTrigger");
            buff.Conditions.Add("self.Health > 30");
            buff.Conditions.Add("self.Shield > 20");
            Context.BuffSpecs.Register(buff);

            // Add buff
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));

            // Fire trigger with one condition false - buff should be removed (any false removes it)
            state.Properties["Health"] = "20"; // Below threshold
            state.Properties["Shield"] = "40"; // Above threshold
            var trigger1 = new BuffTrigger(buffable, "StatusCheckTrigger");
            BuffLibApi.CallTrigger(trigger1);
            Assert.False(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
        }

        [Fact]
        public void DeactivationTrigger_Registration_OccursWhenBuffIsAdded()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffSpec(1);
            buff.Modifiers.Add(new Modifier(ModifierType.Add, 20, DeactivationTestAttributes.DEF));
            buff.DeactivationTriggers.Add("TestDeactivationTrigger");
            Context.BuffSpecs.Register(buff);

            // Before adding buff, deactivation trigger should not be registered
            Assert.False(buffable.DeactivationTriggers.ContainsKey("TestDeactivationTrigger"));

            // Add buff
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);

            // After adding buff, deactivation trigger should be registered
            Assert.True(buffable.DeactivationTriggers.ContainsKey("TestDeactivationTrigger"));
            Assert.Contains(buff.BuffId, buffable.DeactivationTriggers["TestDeactivationTrigger"]);
        }

        [Fact]
        public void DeactivationTrigger_Cleanup_OccursWhenBuffIsRemoved()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffSpec(1);
            buff.Modifiers.Add(new Modifier(ModifierType.Add, 20, DeactivationTestAttributes.DEF));
            buff.DeactivationTriggers.Add("TestDeactivationTrigger");
            Context.BuffSpecs.Register(buff);

            // Add buff
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.True(buffable.DeactivationTriggers.ContainsKey("TestDeactivationTrigger"));

            // Remove buff manually
            BuffLibApi.RemoveBuff(Context, buffable, buff.BuffId);

            // Deactivation trigger should be cleaned up
            var hasDeactivation = buffable.DeactivationTriggers.TryGetValue("TestDeactivationTrigger", out var list) && list.Contains(buff.BuffId);
            Assert.False(hasDeactivation);
        }


        [Fact]
        public void DeactivationTrigger_WithNoConditions_ReRegistersTrigger()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffSpec(1);
            buff.Modifiers.Add(new Modifier(ModifierType.Add, 35, DeactivationTestAttributes.HP));
            buff.DeactivationTriggers.Add("SimpleRemoveTrigger");
            // No conditions - deactivation triggers require conditions to become false
            Context.BuffSpecs.Register(buff);

            // Add buff
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(35, buffable.Attributes[DeactivationTestAttributes.HP]);

            // Fire deactivation trigger - without conditions, buff should NOT be removed
            // The trigger will be re-registered instead
            var trigger = new BuffTrigger(buffable, "SimpleRemoveTrigger");
            BuffLibApi.CallTrigger(trigger);
            
            // Buff should still be active
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(35, buffable.Attributes[DeactivationTestAttributes.HP]);
            // Deactivation trigger should be re-registered
            Assert.True(buffable.DeactivationTriggers.ContainsKey("SimpleRemoveTrigger"));
        }

        [Fact]
        public void DeactivationTrigger_WithConditionsTrue_DoesNotRemoveBuff()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffSpec(1);
            buff.Modifiers.Add(new Modifier(ModifierType.Add, 40, DeactivationTestAttributes.DEF));
            buff.DeactivationTriggers.Add("ConditionalRemoveTrigger");
            buff.Conditions.Add("trigger.KeepActive == \"yes\"");
            Context.BuffSpecs.Register(buff);

            // Add buff
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));

            // Fire trigger with condition still true - buff should remain
            var trigger = new BuffTrigger(buffable, "ConditionalRemoveTrigger", ("KeepActive", "yes"));
            BuffLibApi.CallTrigger(trigger);
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
            Assert.Equal(40, buffable.Attributes[DeactivationTestAttributes.DEF]);
        }

        [Fact]
        public void MultipleBuffs_WithDifferentDeactivationTriggers_IndependentRemoval()
        {
            var buffable = new Buffable(Context);
            
            var buff1 = new BuffSpec(1);
            buff1.Modifiers.Add(new Modifier(ModifierType.Add, 10, DeactivationTestAttributes.ATK));
            buff1.DeactivationTriggers.Add("RemoveBuff1");
            buff1.Conditions.Add("trigger.KeepBuff1 == \"yes\"");
            Context.BuffSpecs.Register(buff1);

            var buff2 = new BuffSpec(2);
            buff2.Modifiers.Add(new Modifier(ModifierType.Add, 20, DeactivationTestAttributes.DEF));
            buff2.DeactivationTriggers.Add("RemoveBuff2");
            buff2.Conditions.Add("trigger.KeepBuff2 == \"yes\"");
            Context.BuffSpecs.Register(buff2);

            // Add both buffs
            BuffLibApi.AddBuff(Context, buffable, buff1, DateTime.UtcNow);
            BuffLibApi.AddBuff(Context, buffable, buff2, DateTime.UtcNow);
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff1.BuffId));
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff2.BuffId));
            Assert.Equal(10, buffable.Attributes[DeactivationTestAttributes.ATK]);
            Assert.Equal(20, buffable.Attributes[DeactivationTestAttributes.DEF]);

            // Remove first buff via its deactivation trigger (condition becomes false)
            var trigger1 = new BuffTrigger(buffable, "RemoveBuff1", ("KeepBuff1", "no"));
            BuffLibApi.CallTrigger(trigger1);
            Assert.False(buffable.ActiveBuffs.ContainsKey(buff1.BuffId));
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff2.BuffId));
            Assert.Equal(0, buffable.Attributes[DeactivationTestAttributes.ATK]);
            Assert.Equal(20, buffable.Attributes[DeactivationTestAttributes.DEF]);

            // Remove second buff via its deactivation trigger (condition becomes false)
            var trigger2 = new BuffTrigger(buffable, "RemoveBuff2", ("KeepBuff2", "no"));
            BuffLibApi.CallTrigger(trigger2);
            Assert.False(buffable.ActiveBuffs.ContainsKey(buff1.BuffId));
            Assert.False(buffable.ActiveBuffs.ContainsKey(buff2.BuffId));
            Assert.Equal(0, buffable.Attributes[DeactivationTestAttributes.ATK]);
            Assert.Equal(0, buffable.Attributes[DeactivationTestAttributes.DEF]);
        }
    }
}

