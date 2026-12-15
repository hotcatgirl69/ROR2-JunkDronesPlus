using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using EntityStates.Drone.DroneJunk;
using HarmonyLib;
using RoR2;
using RoR2.Networking;
using RoR2.UI;
using UnityEngine;
using UnityEngine.Networking;

namespace JunkDronesPlus
{
    [BepInPlugin(GUID, NAME, VERSION)]
    [BepInDependency(RiskOfOptionsCompat.GUID, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string GUID = "SeveredEnvy.JunkDronesPlus";
        public const string NAME = "JunkDronesPlus";
        public const string VERSION = "1.2.0";

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> DepositItems;
        internal static ConfigEntry<bool> UseWhenReady;
        internal static ConfigEntry<bool> ChatMessages;
        internal static ConfigEntry<bool> SortChatItems;
        internal static ConfigEntry<bool> ShowCooldowns;
        internal static ConfigEntry<bool> CommandCubes;
        internal static ConfigEntry<bool> DebugLogging;
        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true,
                "Turns the whole mod on or off.");
            DepositItems = Config.Bind("General", "DepositItems", true,
                "Junk Drone items go straight into the owner's inventory instead of dropping on the ground.");
            UseWhenReady = Config.Bind("General", "UseWhenReady", true,
                "Junk Drones use their ability as soon as it's off cooldown, instead of waiting to catch up to you. Only the host needs this.");
            ChatMessages = Config.Bind("General", "ChatMessages", true,
                "Announce deposited items in chat.");
            SortChatItems = Config.Bind("General", "SortChatItems", true,
                "Sort the items in chat messages: rarest first, then most copies, then alphabetically. Off: the order the drone dropped them.");
            ShowCooldowns = Config.Bind("General", "ShowCooldowns", true,
                "Show each Junk Drone's cooldown next to its name in the ally list. Clients need the mod installed to see it.");
            CommandCubes = Config.Bind("Command", "CommandCubes", true,
                "With the Artifact of Command, Junk Drones drop Command cubes so you choose each item. Turn off to get random items straight into your inventory instead.");
            DebugLogging = Config.Bind("Debug", "DebugLogging", false,
                "Log deposits to the BepInEx console.");

            if (Chainloader.PluginInfos.ContainsKey(RiskOfOptionsCompat.GUID))
                RiskOfOptionsCompat.Init(Info.Location);

            CooldownSync.Init();
            new Harmony(GUID).PatchAll();
        }
    }

    // Clients don't receive minion skill cooldowns, so the host sends each Junk Drone's
    // "ready at" time to clients that have the mod. Clients announce themselves with a
    // hello message, so players without the mod never get messages they can't handle.
    internal static class CooldownSync
    {
        private const short HelloMsg = 4269;
        private const short CooldownMsg = 4270;

        private static readonly HashSet<NetworkConnection> moddedClients = new HashSet<NetworkConnection>();
        internal struct Cooldown
        {
            public Run.FixedTimeStamp readyAt;
            public float total;
        }

        // Filled on the host when a cooldown starts, and on clients from the host's messages.
        internal static readonly Dictionary<NetworkInstanceId, Cooldown> cooldowns =
            new Dictionary<NetworkInstanceId, Cooldown>();

        private class CooldownMessage : MessageBase
        {
            public NetworkInstanceId drone;
            public Cooldown cooldown;

            public override void Serialize(NetworkWriter writer)
            {
                writer.Write(drone);
                writer.Write(cooldown.readyAt);
                writer.Write(cooldown.total);
            }

            public override void Deserialize(NetworkReader reader)
            {
                drone = reader.ReadNetworkId();
                cooldown.readyAt = reader.ReadFixedTimeStamp();
                cooldown.total = reader.ReadSingle();
            }
        }

        internal static void Init()
        {
            NetworkManagerSystem.onStartServerGlobal += () =>
            {
                moddedClients.Clear();
                cooldowns.Clear();
                NetworkServer.RegisterHandler(HelloMsg, OnHello);
            };
            NetworkManagerSystem.onServerDisconnectGlobal += conn => moddedClients.Remove(conn);

            NetworkManagerSystem.onStartClientGlobal += client => client.RegisterHandler(CooldownMsg, OnCooldown);
            NetworkManagerSystem.onStopClientGlobal += () => cooldowns.Clear();
            NetworkManagerSystem.onClientConnectGlobal += conn =>
            {
                if (!NetworkServer.active)
                    conn.Send(HelloMsg, new UnityEngine.Networking.NetworkSystem.EmptyMessage());
            };
        }

        private static void OnHello(NetworkMessage msg)
        {
            moddedClients.Add(msg.conn);

            // Catch the new client up on drones that have already used their ability.
            foreach (var entry in cooldowns)
                msg.conn.Send(CooldownMsg, new CooldownMessage { drone = entry.Key, cooldown = entry.Value });
        }

        private static void OnCooldown(NetworkMessage msg)
        {
            var m = msg.ReadMessage<CooldownMessage>();
            cooldowns[m.drone] = m.cooldown;
        }

        // Called on the host right after Surprise.OnExit resets the cooldown. The remaining time at
        // that moment is the full cooldown for this drone, after its tier reduction.
        internal static void CooldownStarted(CharacterBody body)
        {
            if (!IsJunkDrone(body)) return;
            var skill = body.skillLocator.primary;
            var total = skill.stock > 0 ? 0f : skill.cooldownRemaining;
            var cooldown = new Cooldown { readyAt = Run.FixedTimeStamp.now + total, total = total };
            cooldowns[body.netId] = cooldown;

            var m = new CooldownMessage { drone = body.netId, cooldown = cooldown };
            foreach (var conn in moddedClients)
                conn.Send(CooldownMsg, m);
        }

        internal static bool IsJunkDrone(CharacterBody body) =>
            body && body.name.StartsWith("JunkDroneBody") && body.skillLocator && body.skillLocator.primary;
    }

    internal static class DroneNames
    {
        // Tier as the game counts it: 1 + DroneUpgradeHidden count.
        internal static int Tier(CharacterBody body) =>
            body && body.inventory ? 1 + body.inventory.GetItemCountEffective(DLC3Content.Items.DroneUpgradeHidden) : 1;

        // "Junk Drone T2"; tier 1 keeps the plain name.
        internal static string WithTier(string name, int tier) => tier > 1 ? $"{name} T{tier}" : name;
    }

    // Surprise.OnExit is where the drone resets its cooldown and drops all its items,
    // so any droplet created while it runs comes from the drone.
    [HarmonyPatch(typeof(Surprise), nameof(Surprise.OnExit))]
    internal static class SurprisePatch
    {
        internal static CharacterBody drone;
        internal static CharacterMaster owner;
        internal static readonly List<PickupIndex> deposited = new List<PickupIndex>();

        private static void Prefix(Surprise __instance)
        {
            if (!Plugin.Enabled.Value || !Plugin.DepositItems.Value || !NetworkServer.active) return;

            var body = __instance.outer.GetComponent<CharacterBody>();
            if (!body || !body.master) return;

            drone = body;
            owner = body.master.minionOwnership.ownerMaster;
        }

        // Runs after OnExit has reset the cooldown, whether or not the drop itself was intercepted.
        private static void Postfix(Surprise __instance)
        {
            if (NetworkServer.active)
                CooldownSync.CooldownStarted(__instance.outer.GetComponent<CharacterBody>());
        }

        private static void Finalizer()
        {
            if (drone && owner && deposited.Count > 0 && Plugin.ChatMessages.Value)
                Announce();

            drone = null;
            owner = null;
            deposited.Clear();
        }

        private static int Rarity(ItemTier tier)
        {
            switch (tier)
            {
                case ItemTier.Tier3: return 3;
                case ItemTier.Tier2: return 2;
                case ItemTier.Tier1: return 1;
                default: return 0;
            }
        }

        private static void Announce()
        {
            var items = deposited
                .GroupBy(p => p)
                .Select(g =>
                {
                    var def = PickupCatalog.GetPickupDef(g.Key);
                    return new { def, count = g.Count(), name = Language.GetString(def.nameToken) };
                });

            // Rarest first, then most copies, then A-Z. Unsorted keeps the order the drone dropped them.
            if (Plugin.SortChatItems.Value)
                items = items
                    .OrderByDescending(x => Rarity(x.def.itemTier))
                    .ThenByDescending(x => x.count)
                    .ThenBy(x => x.name, System.StringComparer.CurrentCultureIgnoreCase);

            var names = items
                .Select(x =>
                {
                    var name = Util.GenerateColoredString(x.name, x.def.baseColor);
                    return x.count > 1 ? $"{x.count}x {name}" : name;
                })
                .ToList();

            var list = names.Count == 1 ? names[0]
                : names.Count == 2 ? names[0] + " and " + names[1]
                : string.Join(", ", names.Take(names.Count - 1)) + ", and " + names.Last();

            // In multiplayer everyone sees the message, so name the owner; in single player say "you".
            var pcmc = owner.playerCharacterMasterController;
            var recipient = PlayerCharacterMasterController.instances.Count > 1 && pcmc ? pcmc.GetDisplayName() : "you";
            var message = $"{DroneNames.WithTier(drone.GetDisplayName(), DroneNames.Tier(drone))} gave {recipient} {list}.";

            // cEvent is the style the game uses for its own pickup messages.
            Chat.SendBroadcastChat(new Chat.SimpleChatMessage { baseToken = $"<style=cEvent>{message}</style>" });
        }
    }

    // The overload Surprise.DropTempItemServer calls.
    [HarmonyPatch(typeof(PickupDropletController), nameof(PickupDropletController.CreatePickupDroplet),
        typeof(UniquePickup), typeof(Vector3), typeof(Vector3))]
    internal static class DropletPatch
    {
        private static bool Prefix(UniquePickup pickup)
        {
            var owner = SurprisePatch.owner;
            if (!SurprisePatch.drone || !owner || !owner.inventory) return true;

            // Let the droplet land so the game turns it into a Command cube.
            if (Plugin.CommandCubes.Value && RoR2.Artifacts.CommandArtifactManager.IsCommandArtifactEnabled) return true;

            var ownerBody = owner.GetBody();
            if (!ownerBody || !ownerBody.healthComponent.alive) return true;

            var def = PickupCatalog.GetPickupDef(pickup.pickupIndex);
            if (def == null || def.itemIndex == ItemIndex.None) return true;

            owner.inventory.GiveItemTemp(def.itemIndex, 1f);
            SurprisePatch.deposited.Add(pickup.pickupIndex);

            if (Plugin.DebugLogging.Value)
                Plugin.Log.LogInfo($"Deposited {def.internalName} into {owner.name}'s inventory");

            return false;
        }
    }

    // The drone's AI only uses Surprise when its skill driver's conditions are met, which makes it wait
    // until it catches up to its owner. Firing the skill as soon as it's ready skips that wait.
    // BaseAI only runs on the server.
    [HarmonyPatch(typeof(RoR2.CharacterAI.BaseAI), "FixedUpdate")]
    internal static class UseWhenReadyPatch
    {
        private static void Postfix(RoR2.CharacterAI.BaseAI __instance)
        {
            if (!Plugin.UseWhenReady.Value || !Plugin.Enabled.Value) return;

            var body = __instance.body;
            if (!CooldownSync.IsJunkDrone(body) || body.skillLocator.primary.stock <= 0) return;

            // Surprise drops nothing in the Bazaar and other quiet stages, so save the cooldown.
            if (SceneInfo.instance && SceneInfo.instance.sceneDef.sceneType == SceneType.Intermission) return;

            // Only when the items can go straight into the owner's inventory.
            var owner = __instance.master ? __instance.master.minionOwnership.ownerMaster : null;
            var ownerBody = owner ? owner.GetBody() : null;
            if (!ownerBody || !ownerBody.healthComponent.alive) return;

            body.skillLocator.primary.ExecuteIfReady();
        }
    }

    // The ally card only rewrites its label when the name changes, so the suffix is re-applied every frame.
    // Both host and clients read CooldownSync.cooldowns, so they show the same numbers.
    [HarmonyPatch(typeof(AllyCardController), "LateUpdate")]
    internal static class AllyCardPatch
    {
        private static readonly AccessTools.FieldRef<AllyCardController, string> cachedBestName =
            AccessTools.FieldRefAccess<AllyCardController, string>("cachedBestName");

        private static void Postfix(AllyCardController __instance)
        {
            if (!__instance.sourceMaster) return;

            var body = __instance.sourceMaster.GetBody();
            if (!CooldownSync.IsJunkDrone(body)) return;

            // Turned off mid-run: put the plain name back, since the card won't rewrite it by itself.
            if (!Plugin.ShowCooldowns.Value || !Plugin.Enabled.Value)
            {
                var name = cachedBestName(__instance);
                if (name != null && __instance.nameLabel.text != name)
                    __instance.nameLabel.text = name;
                return;
            }

            // No entry means this body hasn't used its ability yet: new bodies (bought, or carried
            // into a new stage) start ready, and the host sends every stored entry to clients on hello.
            var remaining = CooldownSync.cooldowns.TryGetValue(body.netId, out var cooldown)
                ? cooldown.readyAt.timeUntilClamped
                : 0f;
            var suffix = remaining <= 0f
                ? "<color=#7CFC00>Ready</color>"
                : $"<color=#FFD700>{FormatTime(remaining)}</color><color=#9A9A9A> / {FormatTime(cooldown.total)}</color>";
            __instance.nameLabel.text = $"{ShortName(__instance, body)} ({suffix})";
        }

        // Util.GetBestBodyName adds the tier as "Junk Drone (Tier 2)" (DRONE_TIER_SUFFIX). With the
        // cooldown that gets too long for the ally card, so it becomes "Junk Drone T2".
        private static string ShortName(AllyCardController card, CharacterBody body)
        {
            var name = cachedBestName(card);
            var tier = DroneNames.Tier(body);
            if (tier <= 1) return name;

            var tierSuffix = Language.GetStringFormatted("DRONE_TIER_SUFFIX", "", tier);
            return name.EndsWith(tierSuffix)
                ? DroneNames.WithTier(name.Substring(0, name.Length - tierSuffix.Length).TrimEnd(), tier)
                : name;
        }

        private static string FormatTime(float seconds)
        {
            var s = Mathf.CeilToInt(seconds);
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
