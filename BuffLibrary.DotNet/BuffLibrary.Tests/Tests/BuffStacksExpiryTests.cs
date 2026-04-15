using System;
using System.Linq;
using BuffLibrary.Core;
using BuffLibrary.Core.Models;
using BuffLibrary.Core.Builders;
using BuffLibrary.Core.Extensions;
using BuffLibrary.Tests;
using Xunit;

namespace BuffLibrary.Tests.BuffExpiry;

public static class BuffStacksAttributes
{
    public const string DEF = "def";
}

public class BuffStacksTests : BuffTestBase
{
    [Fact]
    public void AddingBuff_IncrementsStacks_RespectsMaxStack_And_RemovesAllOnRemove()
    {
        var buffable = new Buffable(Context);

        var buff = new BuffBuilder(Context, 1)
            .Stacks(3)
            .Modify("+", 10, BuffStacksAttributes.DEF)
            .Build();

        // Add first stack
        BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
        Assert.True(buffable.ActiveBuffs.ContainsKey(1));
        Assert.Equal(1, buffable.ActiveBuffs[1].Stack);
        Assert.Equal(10, buffable.Attributes[BuffStacksAttributes.DEF]);

        // Add second
        BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
        Assert.Equal(2, buffable.ActiveBuffs[1].Stack);
        Assert.Equal(20, buffable.Attributes[BuffStacksAttributes.DEF]);

        // Add third
        BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
        Assert.Equal(3, buffable.ActiveBuffs[1].Stack);
        Assert.Equal(30, buffable.Attributes[BuffStacksAttributes.DEF]);

        // Add fourth -> should stay at 3
        BuffLibApi.AddBuff(Context, buffable, buff, DateTime.UtcNow);
        Assert.Equal(3, buffable.ActiveBuffs[1].Stack);
        Assert.Equal(30, buffable.Attributes[BuffStacksAttributes.DEF]);

        // Remove -> all stacks removed
        BuffLibApi.RemoveBuff(Context, buffable, 1);
        Assert.Equal(0, buffable.Attributes[BuffStacksAttributes.DEF]);
        Assert.False(buffable.ActiveBuffs.ContainsKey(1));
    }

    [Fact]
    public void NextToExpire_ReturnsExpiredBuffs()
    {
        var buffable = new Buffable(Context);
        var now = DateTime.UtcNow;

        var buff = new BuffBuilder(Context)
            .Stacks(3)
            .WithDuration(10)
            .Modify("+", 50, BuffStacksAttributes.DEF)
            .Build();

        // Add 3 stacks
        BuffLibApi.AddBuff(Context, buffable, buff, now);
        BuffLibApi.AddBuff(Context, buffable, buff, now);
        BuffLibApi.AddBuff(Context, buffable, buff, now);

        // Verify all stacks applied
        Assert.Equal(3, buffable.ActiveBuffs[buff.BuffId].Stack);
        Assert.Equal(150, buffable.Attributes[BuffStacksAttributes.DEF]);

        // At expiry time
        var expiryTime = now.AddSeconds(10);
        var expiredBuffs = ExpiryLogic.GetExpiredBuffs(buffable, expiryTime).ToList();
        Assert.Single(expiredBuffs);
        Assert.Equal(buff.BuffId, expiredBuffs[0].BuffId);

        // Expiry times should be cleared
        Assert.Empty(buffable.ExpiryTimes);
    }

    [Fact]
    public void BuffStackWithExpiryAllAtOnce()
    {
        var buffable = new Buffable(Context);
        var now = DateTime.UtcNow;

        var buff = new BuffBuilder(Context)
            .Stacks(3)
            .WithDuration(10)
            .Modify("+", 10, BuffStacksAttributes.DEF)
            .Build();

        // Add 3 stacks at the same time
        BuffLibApi.AddBuff(Context, buffable, buff, now);
        BuffLibApi.AddBuff(Context, buffable, buff, now);
        BuffLibApi.AddBuff(Context, buffable, buff, now);

        Assert.Equal(3, buffable.ActiveBuffs[buff.BuffId].Stack);
        Assert.Equal(30, buffable.Attributes[BuffStacksAttributes.DEF]);

        // At expiry time, all stacks should expire at once
        var expiryTime = now.AddSeconds(10);
        var expiredBuffs = ExpiryLogic.GetExpiredBuffs(buffable, expiryTime).ToList();
        Assert.Single(expiredBuffs);

        // Buff should be removed
        Assert.False(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
        Assert.Equal(0, buffable.Attributes[BuffStacksAttributes.DEF]);
    }

    [Fact]
    public void BuffStackWithExpiryIndividualStacks()
    {
        var buffable = new Buffable(Context);
        var now = DateTime.UtcNow;

        var buff = new BuffBuilder(Context)
            .Stacks(3)
            .WithDuration(10)
            .Modify("+", 10, BuffStacksAttributes.DEF)
            .Build();

        // Add first stack at time 0
        BuffLibApi.AddBuff(Context, buffable, buff, now);
        Assert.Equal(10, buffable.Attributes[BuffStacksAttributes.DEF]);
        Assert.Single(buffable.ExpiryTimes);
        var expiry1 = now.AddSeconds(10);

        // Add second stack 5 seconds later - should have different expiry
        var time2 = now.AddSeconds(5);
        BuffLibApi.AddBuff(Context, buffable, buff, time2);
        Assert.Equal(20, buffable.Attributes[BuffStacksAttributes.DEF]);
        Assert.Equal(2, buffable.ExpiryTimes.Count);
        var expiry2 = time2.AddSeconds(10);

        // Verify expiry times are tracked
        var expiryList = buffable.ExpiryTimes.OrderBy(x => x.ExpiryTime).ToList();
        Assert.Equal(expiry1, expiryList[0].ExpiryTime);
        Assert.Equal(expiry2, expiryList[1].ExpiryTime);

        // At 15 seconds - all stacks have expired
        var expiryTime = now.AddSeconds(15);
        ExpiryLogic.GetExpiredBuffs(buffable, expiryTime);
        // Buff should be removed
        Assert.False(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
        Assert.Empty(buffable.ExpiryTimes);
    }
}
