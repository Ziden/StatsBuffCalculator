using System;
using System.Linq;
using BuffLibrary.Core;
using BuffLibrary.Core.Models;
using BuffLibrary.Core.Builders;
using BuffLibrary.Core.Extensions;
using BuffLibrary.Tests;
using Xunit;

namespace BuffLibrary.Tests.BuffExpiry;

public static class ExpiryTestAttributes
{
    public const string DEF = "def";
}

public class BuffExpiryTests : BuffTestBase
{
        [Fact]
        public void AddingBuff_RegistersExpiryTime()
        {
            var buffable = new Buffable(Context);
            var now = DateTime.UtcNow;

            var buff = new BuffBuilder(Context, 1)
                .WithDuration(10)
                .Modify("+", 50, ExpiryTestAttributes.DEF)
                .Build();        // Add the buff
        var expiryTime = now.AddSeconds(10);
        BuffLibApi.AddBuff(Context, buffable, buff, now);

        // Verify attribute was applied
        Assert.Equal(50, buffable.Attributes[ExpiryTestAttributes.DEF]);
        Assert.True(buffable.ActiveBuffs.ContainsKey(buff.BuffId));

        // Check the expiry time was registered
        Assert.Single(buffable.ExpiryTimes);
        var (registeredExpiryTime, buffId) = buffable.ExpiryTimes[0];
        Assert.Equal(expiryTime, registeredExpiryTime);
        Assert.Equal(buff.BuffId, buffId);
    }

    [Fact]
    public void BuffExpiring()
    {
        var buffable = new Buffable(Context);
        var now = DateTime.UtcNow;

        var buff = new BuffBuilder(Context, 1)
            .WithDuration(10)
            .Modify("+", 50, ExpiryTestAttributes.DEF)
            .Build();

        BuffLibApi.AddBuff(Context, buffable, buff, now);
        Assert.Equal(50, buffable.Attributes[ExpiryTestAttributes.DEF]);

        // At expiry time, attribute reading triggers expiry check
        var expiryTime = now.AddSeconds(10);
        ExpiryLogic.GetExpiredBuffs(buffable, expiryTime);

        Assert.Equal(0, buffable.Attributes[ExpiryTestAttributes.DEF]);
        Assert.False(buffable.ActiveBuffs.ContainsKey(buff.BuffId));
        Assert.Empty(buffable.ExpiryTimes);
    }

    [Fact]
    public void RegisteringOneExpiryPerStack()
    {
        var buffable = new Buffable(Context);
        var now = DateTime.UtcNow;

        var buff = new BuffBuilder(Context, 1)
            .Stacks(3)
            .WithDuration(10)
            .Modify("+", 50, ExpiryTestAttributes.DEF)
            .Build();

        // Add 3 stacks
        BuffLibApi.AddBuff(Context, buffable, buff, now);
        BuffLibApi.AddBuff(Context, buffable, buff, now);
        BuffLibApi.AddBuff(Context, buffable, buff, now);

        Assert.Equal(150, buffable.Attributes[ExpiryTestAttributes.DEF]);
        Assert.Equal(3, buffable.ExpiryTimes.Count);

        // All should have the same expiry time
        var expiryTimes = buffable.ExpiryTimes.Select(x => x.ExpiryTime).Distinct().ToList();
        Assert.Single(expiryTimes);
    }

    [Fact]
    public void BuffWithoutDuration_NoExpiryRegistration()
    {
        var buffable = new Buffable(Context);
        var now = DateTime.UtcNow;

        var buff = new BuffBuilder(Context, 1)
            .Modify("+", 50, ExpiryTestAttributes.DEF)
            .Build();

        BuffLibApi.AddBuff(Context, buffable, buff, now);
        Assert.Equal(50, buffable.Attributes[ExpiryTestAttributes.DEF]);

        // No expiry times should be registered
        Assert.Empty(buffable.ExpiryTimes);
    }

    [Fact]
    public void RemovingBuff_ClearsExpiryTimes()
    {
        var buffable = new Buffable(Context);
        var now = DateTime.UtcNow;

        var buff = new BuffBuilder(Context, 1)
            .WithDuration(10)
            .Modify("+", 50, ExpiryTestAttributes.DEF)
            .Build();

        BuffLibApi.AddBuff(Context, buffable, buff, now);
        Assert.Single(buffable.ExpiryTimes);

        // Remove buff
        BuffLibApi.RemoveBuff(Context, buffable, buff.BuffId);
        Assert.Empty(buffable.ExpiryTimes);
        Assert.Equal(0, buffable.Attributes[ExpiryTestAttributes.DEF]);
    }

    [Fact]
    public void MultipleBuffsWithDifferentExpiries()
    {
        var buffable = new Buffable(Context);
        var now = DateTime.UtcNow;

        var buff1 = new BuffBuilder(Context, 1)
            .WithDuration(5)
            .Modify("+", 10, ExpiryTestAttributes.DEF)
            .Build();

        var buff2 = new BuffBuilder(Context, 2)
            .WithDuration(10)
            .Modify("+", 20, ExpiryTestAttributes.DEF)
            .Build();

        BuffLibApi.AddBuff(Context, buffable, buff1, now);
        BuffLibApi.AddBuff(Context, buffable, buff2, now);

        Assert.Equal(30, buffable.Attributes[ExpiryTestAttributes.DEF]);
        Assert.Equal(2, buffable.ExpiryTimes.Count);

        // First buff expires at 5 seconds
        var time5 = now.AddSeconds(5);
        ExpiryLogic.GetExpiredBuffs(buffable, time5);
        Assert.Equal(20, buffable.Attributes[ExpiryTestAttributes.DEF]);
        Assert.Single(buffable.ExpiryTimes);

        // Second buff expires at 10 seconds
        var time10 = now.AddSeconds(10);
        ExpiryLogic.GetExpiredBuffs(buffable, time10);
        Assert.Equal(0, buffable.Attributes[ExpiryTestAttributes.DEF]);
        Assert.Empty(buffable.ExpiryTimes);
    }
}
