# Changelog

## 1.2.0

- Settings can be changed in game with [Risk of Options](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/) (optional). Changes apply immediately.
- `General.Enabled` now turns off the whole mod, including the ally-list cooldown and using the ability when ready, not just item depositing. Item depositing has its own `General.DepositItems` setting.
- `General.ShowCooldown` is renamed `General.ShowCooldowns`. If you had turned it off, turn it off again.
- Turning off the cooldown display mid-run now removes it from the ally list instead of leaving the last time showing.

## 1.1.0

- Junk Drones now use their ability as soon as it is off cooldown, instead of waiting to catch up to you first. Turn this off with the new `General.UseWhenReady` setting.
- The ally list now shows "Ready" for drones that haven't used their ability yet, for clients too (before, clients saw no cooldown until the drone's first use).
- Shorter ally list names: "Junk Drone (Tier 2)" now shows as "Junk Drone T2" in the ally list and chat messages.
- With the Artifact of Command, Junk Drones now drop Command cubes so you choose each item. Turn off the new `Command.CommandCubes` setting to get random items straight into your inventory instead.
- Chat messages list items sorted: rarest first, then most copies, then alphabetically. Turn this off with the new `General.SortChatItems` setting.

## 1.0.2

- Shorter chat message in grey, like the game's pickup messages: "Junk Drone gave you Lens-Maker's Glasses."

## 1.0.1

- README: updated the cooldown display description to match 1.0.0.
- Multiplayer chat message now leads with the owner's name, e.g. "Player1's Junk Drone deposited 3 temporary items: …".

## 1.0.0

- Clients with the mod now see Junk Drone cooldowns too (the host sends them).
- Cooldowns show time left and the full cooldown, e.g. `1:40 / 2:00`.
- Chat message now says how many items were deposited and that they're temporary.

## 0.3.0

- Show each Junk Drone's cooldown in the ally list (host and single player).
- Read drone tier from the game's upgrade counter.

## 0.2.1

- Fix the mod failing to load (and no config file) if the Junk Drone state couldn't be found.
- Debug logging now follows the config setting.
- Fix a small memory leak when a drone was destroyed mid-drop.

## 0.2.0

- First release.
