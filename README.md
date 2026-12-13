# JunkDronesPlus

Junk Drone items go straight into your inventory instead of scattering all over the ground.

## Features

- **Direct deposit:** Each player's Junk Drone fills that player's inventory. If the owner is dead or gone, items drop normally.
- **Chat announcement:** One message per drop, such as *"Junk Drone gave you 2x Soldier's Syringe and Tougher Times."*
- **Cooldown display:** Junk Drones show their cooldown next to their name in the ally list, such as `Junk Drone T2 (1:40 / 2:00)`.
- **No waiting:** Junk Drones use their ability as soon as it is off cooldown, even if they are still catching up to you.
- **Sorted messages:** Items in the chat message are listed rarest first, then by count, then alphabetically.
- **Artifact of Command:** Junk Drones drop Command cubes so you choose each item, or give random items straight to you if you prefer.

## Multiplayer

- Only the host needs the mod for items to be deposited.
- Clients need the mod to see the cooldowns.
- Chat messages name the player who got the items, such as *"Junk Drone gave Bob Tougher Times."*

## Configuration

| Setting | Default | Description |
| --- | --- | --- |
| `General.Enabled` | `true` | Send Junk Drone items to the owner's inventory. |
| `General.ChatMessages` | `true` | Announce deposited items in chat. |
| `General.ShowCooldown` | `true` | Show the cooldown next to Junk Drone names in the ally list. |
| `General.UseWhenReady` | `true` | Use the ability as soon as it is off cooldown, without waiting to catch up to you. |
| `General.SortChatItems` | `true` | Sort the items in chat messages: rarest first, then most copies, then alphabetically. Off: the order the drone dropped them. |
| `Command.CommandCubes` | `true` | With the Artifact of Command, drop Command cubes so you choose each item. Off: random items go straight to your inventory. |
| `Debug.DebugLogging` | `false` | Log deposits to the BepInEx console. |

## Installation

Requires [BepInExPack](https://thunderstore.io/c/riskofrain2/p/bbepis/BepInExPack/). Download the zip from [Thunderstore](https://thunderstore.io/c/riskofrain2/p/SeveredEnvy/JunkDronesPlus/) or [GitHub](https://github.com/hotcatgirl69/ROR2-JunkDronesPlus/releases), then copy its `plugins/JunkDronesPlus` folder into `BepInEx/plugins/`. Settings are in `BepInEx/config/SeveredEnvy.JunkDronesPlus.cfg` after the first launch.

Found a bug? [Open an issue on GitHub](https://github.com/hotcatgirl69/ROR2-JunkDronesPlus/issues).
