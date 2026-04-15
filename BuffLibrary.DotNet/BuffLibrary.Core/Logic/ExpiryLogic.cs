using System;
using System.Collections.Generic;
using BuffLibrary.Core.Models;

namespace BuffLibrary.Core.Extensions;

/// <summary>
/// Extension methods for BuffContext and Buffable to manage buff expiry.
/// Centralizes all expiry-related logic for buff management.
/// </summary>
public static class ExpiryLogic
{
    /// <summary>Registers expiry time for a buff stack.</summary>
    /// <param name="context">The buffer context.</param>
    /// <param name="buffable">The buffable with the buff.</param>
    /// <param name="buffId">The buff ID to register.</param>
    /// <param name="expiryTime">The expiry time.</param>
    public static void RegisterExpiryTime(this BuffContext context, Buffable buffable, int buffId, DateTime expiryTime)
    {
        buffable.ExpiryTimes.Add((expiryTime, buffId));
    }

    /// <summary>Clears the expiry times for a specific buff.</summary>
    /// <param name="context">The buffer context.</param>
    /// <param name="buffable">The buffable entity.</param>
    /// <param name="buffId">The buff ID.</param>
    public static void ClearExpiryTimes(this BuffContext context, Buffable buffable, int buffId)
    {
        buffable.ExpiryTimes.RemoveAll(entry => entry.BuffId == buffId);
    }

    /// <summary>
    /// Gets all expired buffs for a buffable and returns them.
    /// Uses buffable.Context for instance-based lookup.
    /// </summary>
    /// <param name="buffable">The buffable to check for expired buffs.</param>
    /// <param name="now">The current time to check expiry against.</param>
    /// <returns>Collection of expired buff specifications.</returns>
    public static IEnumerable<BuffSpec> GetExpiredBuffs(Buffable buffable, DateTime now)
    {
        var expired = new List<BuffSpec>();
        var expiredBuffIds = new List<int>();

        // Check which buffs have expired
        foreach (var (buffId, instance) in buffable.ActiveBuffs)
        {
            if (instance.Expiry.HasValue && instance.Expiry.Value <= now)
            {
                var spec = buffable.Context?.BuffSpecs.Get(buffId);
                if (spec is not null)
                {
                    expired.Add(spec);
                    expiredBuffIds.Add(buffId);
                }
            }
        }

        // Remove expired buffs
        foreach (var buffId in expiredBuffIds)
        {
            buffable.RemoveBuff(buffId);
        }

        return expired;
    }

    /// <summary>Gets all expired buffs using current system time.</summary>
    /// <param name="buffable">The buffable to check for expired buffs.</param>
    /// <returns>Collection of expired buff specifications.</returns>
    public static IEnumerable<BuffSpec> GetExpiredBuffs(Buffable buffable)
    {
        return GetExpiredBuffs(buffable, DateTime.UtcNow);
    }
}
