# JunkDronesPlus

Junk Drone items go straight into your inventory instead of scattering all over the ground.

## Features

- **Direct deposit:** Each player's Junk Drone fills that player's inventory. If the owner is dead or gone, items drop normally.
- **Chat announcement:** One message per drop, such as *"Junk Drone gave you 2x Soldier's Syringe and Tougher Times."*
- **Cooldown display:** Junk Drones show their cooldown next to their name in the ally list, such as `Junk Drone (1:40 / 2:00)`.

## Multiplayer

- Only the host needs the mod for items to be deposited.
- Clients need the mod to see cooldowns.
- The chat message says which player got the items.

## Configuration

| Setting | Default | Description |
| --- | --- | --- |
| `General.Enabled` | `true` | Send Junk Drone items to the owner's inventory. |
| `General.ChatMessages` | `true` | Announce deposited items in chat. |
| `General.ShowCooldown` | `true` | Show the cooldown next to Junk Drone names in the ally list. |
| `Debug.DebugLogging` | `false` | Log deposits to the BepInEx console. |
