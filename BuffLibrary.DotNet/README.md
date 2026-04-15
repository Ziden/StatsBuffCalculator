# BuffLibrary.Net - Buffalo Buffet

This library was vibe-coded by our friend Claude, ported and extended from an old BuffLibrary written in Python.

It's a feature-rich buff calculator to be used across systems and games aiming to solve long-standing problems and development speed killers.

There's still things to address, test cases were mostly manually introduced from use-cases and test code coverage is around 86%.

This library is not necessarily intended to be used but could give us ideas and approaches, so sharing it.

## What this library solves:

- Unified architecture into a simple system that can be used both full calculation on-demand and event based reactive. (the core is reactive)
- Fully game agnostic, even stats and conditions
- Condition "scripting" (e.g ship.stats.attack > 40 AND ship.stats.def >= 30 OR ship.is_burning == true)
- Divided features required to support in logical categories
- IL2CPP compatible
- pythonnet compatible with minimal overhead.
- Quantum (ARPG) compatible with determinism achieved with 32 bits fixed point
- Fully stateless calculation, context can be provided externally
- Supports most current buff calculation requirements
- Extensible
- Can compile to both .net standard 2.1 for Unity and .net core for backend
- Good test coverage and with realistic game design use cases (85% at this given moment)

# Features & Naming Conventions

### Buffable

A buffable is an entity that can hold buffs, that is, a list of stats and a list of modifications to those stats that can follow some rules.

### Modifiers

It all begins with the formula:

```
sum(additives) * (sum(multiplicatives) + 1) + sum(finaladditives)
```

Buffs can modify both additives and multiplicatives, where final additives are the result of derivations to achieve what's called "bracketing"

```
Ship:
+100 Attack
+50% Attack
+50% Attack

Result: 200 attack
```

### Derivation

Derivation is the ability to [transform one stat in another](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/BuffDerivationTests.cs?ref_type=heads#L31), previously used for instance in [Officer Core Stats](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/BuffDerivationTests.cs?ref_type=heads#L89).

```
Ship:
+100 Attack
+50% Attack -> Def

Result:
100 Attack
50 Def
```

### Propagation

Propagation is the ability to add a buff to something but [affect something else that's connected](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/BuffPropagationTests.cs?ref_type=heads#L42), simplest example is a [buff on the starbase that affects all ships](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/BuffPropagationTests.cs?ref_type=heads#L149)

```
Starbase:
+50 Attack to Ship

ShipA:
+100 Attack

ShipB:
+200 Attack

Result:

ShipA Attack: 150
ShipB Attack: 250
```

### Expiry

Expiry is the ability to have a buff that only lasts for a [duration of time](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/BuffExpiryTests.cs?ref_type=heads#L50) then is removed. (e.g 10 seconds)

### Triggers

Triggers are the back-bone of the buff system. They are events that contains little pieces of context with information about what's happening, example is a "Ship is dealing damage" during combat or "A buff has been added". They provide contextual information both specific to that trigger and also information about the entities involved.

A buff, when having a trigger, is an `inactive buff` until it's trigger has been reached.

[Example of a buff that's only applied after a trigger is reached](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/Test3BuffsTests.cs?ref_type=heads#L70)

```
+100% Attack to Ship
On Trigger: Ship Mined
```

After activated, the buff can only be removed by either a condition toggle or [another trigger](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/BuffDeactivationTriggerTests.cs?ref_type=heads#L310).

### Conditions

Conditions are checks that are ran during triggers to evaluate if a buff should be activated or deactivated.
They can read information from:
- [The buffable stats](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/TestConditionParsing.cs?ref_type=heads#L394)
- [The buffable contextual state](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/TestConditionParsing.cs?ref_type=heads#L380)
- [Other connected buffables stats or contextual states](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/TestConditionParsing.cs?ref_type=heads#L633)
- [The trigger context](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/TestConditionParsing.cs?ref_type=heads#L127)

They perform this using a "script-like" language

Reading buffable stats

```
self.stats.attack > 50 AND self.stats.defense > 30
```

Reading buffable provided contextual information

```
self.is_mining = true OR self.is_docked = true
```

Reading connected entities via propagation, example on a ship buff checking [starbase contextual data](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/TestConditionParsing.cs?ref_type=heads#L661)

```
connected.Starbase.has_shield = true
```

### Propagation + Derivation

When propagating a derivation, the game designer can choose which stat should be used by telling the system if [self](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/BuffPropagationTests.cs?ref_type=heads#L217) or [target](https://gitlab.com/scopely/electrum/sandbox/BuffLibraryPrototype/-/blob/main/BuffLibrary.DotNet/BuffLibrary.Tests/Tests/BuffDerivationTests.cs?ref_type=heads#L31) stat should be used.

Example:

```
Ship with 100 HP, 20 ATK
Officer with 10 ATK
```

We could have a following buff:
```
Officer Buff:
+50% self.ATK -> HP
Propagates to Ship

Result: Ship has 105 HP
```

Or also:

```
Officer Buff:
+50% target.ATK -> HP
Propagates to Ship

Result: Ship has 110 HP
```

This is what was previously used on some ship components and core stats with a bit more freedom.

This can also be used to use connected entities to get the values for derivations

```
Starbase:
Bonus Resources: 500

Officer Buff:
+50% connected.Starbase.Bonus_Resources -> HP
Propagates to Ship

Result: Ship HP: 350
```

# Debugability

### Schema Validation

Each trigger has defined properties that can be read, and each type of entity has a set of contextual properties it can read.
Those are defined by game-designers and implemented by developers, and the system should validate that all incoming specs are using valid properties

### Error Tracking

The condition parser supports an error tracking to track what properties/parsing went missing or are invalid.

### State Diffing

Since the system is stateless, it has little overhead to check if a given entity contextual state is different on client/server for instance as client can always read them from server and compare.


### To-Dos:

- Merge only-test used methods (marked with TODOS or Obsolete)
- Support removing buff stacks with deactivation triggers or expiry one by one (now it removes the whole buff with all stacks)
- Make validation to validate all conditions on specs
- Make schema validation (e.g which properties are required/allowed on each trigger/buffable state)
- Make things serializable in a cross system deterministic manner (investigate msgpack, protobuf, flatbuffers)

### Performance To-Dos:

- Move attributes to ushort ids instead of strings for lower memory footprint
- Move propagation types to ushort ids instead of strings for lower memory footprint
- Move trigger types to ushort ids instead of strings for lower memory footprint
- Pre-bake condition handlers on IL generating delegates on server for significant performance improvement (won't work on client due to IL2CPP conversion)
- Entity lookups for propagation can use indexed entity types instead of List<EntityState>