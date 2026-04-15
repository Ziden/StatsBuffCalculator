using System;
using System.Linq;
using BuffLibrary.Core;
using BuffLibrary.Core.Builders;
using BuffLibrary.Core.Models;
using BuffLibrary.Tests;
using Xunit;

namespace BuffLibrary.Tests
{
    public static class TestAttributes
    {
        public const string ATK = "atk";
        public const string DEF = "def";
        public const string HP = "hp";
    }

    public class Test3BuffsTests : BuffTestBase
    {
        [Fact]
        public void AddingBuff_AppliesAdditiveModifier_AndRegistersActiveBuff()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffBuilder(Context)
                .Modify("+", 30, TestAttributes.DEF)
                .Build();

            var evRes = BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.Equal(30, buffable.Attributes[TestAttributes.DEF]);
            Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
        }

        [Fact]
        public void RemovingBuff_RevertsMultiplicativeModifier()
        {
            var buffable = new Buffable(Context);
            buffable.Attributes[TestAttributes.ATK] = 100;

            var buff = new BuffBuilder(Context)
                .Modify("*", 0.5, TestAttributes.ATK)
                .Build();

            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.Equal(150, buffable.Attributes[TestAttributes.ATK]);

            BuffLibApi.RemoveBuff(Context, buffable, buff.BuffId);
            Assert.Equal(100, buffable.Attributes[TestAttributes.ATK]);
            Assert.False(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
        }

        [Fact]
        public void AddingMultipleModifiers_CombineAddAndMultiply()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffBuilder(Context)
                .Modify("+", 50, TestAttributes.DEF)
                .Modify("+", 50, TestAttributes.DEF)
                .Modify("*", 0.5, TestAttributes.DEF)
                .Build();
            
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.Equal(150, buffable.Attributes[TestAttributes.DEF]);
        }

        [Fact]
        public void BuffTrigger_RegistersTrigger_ThenCallEvent_ActivatesBuff()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffBuilder(Context, 5)
                .Whenever("FartTrigger")
                .Modify("+", 30, TestAttributes.DEF)
                .Build();

            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            // buff not yet active
            Assert.Equal(0, buffable.Attributes[TestAttributes.DEF]);
            Assert.True(buffable.ActivationTriggers.ContainsKey("FartTrigger"));

            // Call event
            var fev = new BuffTrigger(buffable, "FartTrigger");
            var res = BuffLibApi.CallTrigger(fev);
            Assert.Equal(30, buffable.Attributes[TestAttributes.DEF]);
            Assert.False(buffable.ActivationTriggers.ContainsKey("FartTrigger"));
        }

        [Fact]
        public void BuffEventModificationsLog_ReturnsCorrectModification()
        {
            var buffable = new Buffable(Context);
            var buff = new BuffBuilder(Context).Modify("+", 5, TestAttributes.ATK).Whenever("FartTrigger").Build();
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);

            var fart = new BuffTrigger(buffable, "FartTrigger");
            var result = BuffLibApi.CallTrigger(fart);
            var mods = result.AddedModifications;
            Assert.Single(mods);
            var m = mods[0];
            Assert.Equal(buff.BuffId, buff.BuffId);
            Assert.Equal(5, m.Modifier.Value);
            Assert.Equal(TestAttributes.ATK, m.Modifier.Attribute);
        }
    }
}
