
## Village life (added)
- **Villagers** (`Characters/Civilians.cs`, `CivilianBuilder.cs`): goat, cow, rabbit, dog, cat, sheep and elephant faces. They walk the sidewalks, cross at zebra crossings, browse the garage, admire the mansion and walk into the Mall and come back out. Market vendors and the Mall shopkeeper stand still. They run when shots are fired nearby. Hurting one costs 300 coins.
- **Traffic** (`World/Traffic.cs`): village cars, tractors and bikes (with animal riders) loop on both roads, drive on the left, slow down for anything ahead.
- **Interiors**: walk into the Mall (door on the south side) and stand at the counter to SHOP; walk into the mansion and stand at the bed to SLEEP (heals + saves).
- **Hyena respawn**: killed hyenas return after `Balance.HyenaRespawnDelay` (30 s) at the den spawn point farthest from Sheru (never closer than `HyenaRespawnMinDistance`). Set `Balance.HyenasRespawn = false` to make kills permanent for the session.
