using System;
using BuffLibrary.Core;
using BuffLibrary.Core.Models;
using BuffLibrary.Core.Builders;
using Xunit;

namespace BuffLibrary.Tests
{
    public static class Attributes
    {
        public const string DEF = "def";
    }

    public class BuffStacksTests : BuffTestBase
    {
        [Fact]
        public void AddingBuff_IncrementsStacks_RespectsMaxStack_And_RemovesAllOnRemove()
        {
            var buffable = new Buffable(Context);
            
            // Set initial mod_add value for def attribute
            buffable.Attributes[Attributes.DEF] = 0;

            var buff = new BuffBuilder(Context, 1)
                .Stacks(3)
                .Modify("+", 10, Attributes.DEF)
                .Build();

            // Add first stack
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.True(buffable.ActiveBuffs.ContainsKey(1));
            Assert.Equal(1, buffable.ActiveBuffs[1].Stack);
            Assert.Equal(10, buffable.Attributes[Attributes.DEF]);

            // Add second
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.Equal(2, buffable.ActiveBuffs[1].Stack);
            Assert.Equal(20, buffable.Attributes[Attributes.DEF]);

            // Add third
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.Equal(3, buffable.ActiveBuffs[1].Stack);
            Assert.Equal(30, buffable.Attributes[Attributes.DEF]);

            // Add fourth -> should stay at 3
            BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
            Assert.Equal(3, buffable.ActiveBuffs[1].Stack);
            Assert.Equal(30, buffable.Attributes[Attributes.DEF]);

            // Remove buff -> attributes back to base
            BuffLibApi.RemoveBuff(Context, buffable, 1);
            Assert.False(buffable.ActiveBuffs.ContainsKey(1));
            Assert.Equal(0, buffable.Attributes[Attributes.DEF]);
        }
    }
}