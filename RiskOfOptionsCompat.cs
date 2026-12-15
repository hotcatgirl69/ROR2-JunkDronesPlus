using System.IO;
using System.Runtime.CompilerServices;
using RiskOfOptions;
using RiskOfOptions.Options;
using UnityEngine;

namespace JunkDronesPlus
{
    // Only touched when Risk of Options is installed, so the mod still loads without it.
    internal static class RiskOfOptionsCompat
    {
        public const string GUID = "com.rune580.riskofoptions";

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Init(string dllPath)
        {
            ModSettingsManager.AddOption(new CheckBoxOption(Plugin.Enabled));
            ModSettingsManager.AddOption(new CheckBoxOption(Plugin.DepositItems));
            ModSettingsManager.AddOption(new CheckBoxOption(Plugin.UseWhenReady));
            ModSettingsManager.AddOption(new CheckBoxOption(Plugin.ChatMessages));
            ModSettingsManager.AddOption(new CheckBoxOption(Plugin.SortChatItems));
            ModSettingsManager.AddOption(new CheckBoxOption(Plugin.ShowCooldowns));
            ModSettingsManager.AddOption(new CheckBoxOption(Plugin.CommandCubes));
            ModSettingsManager.AddOption(new CheckBoxOption(Plugin.DebugLogging));
            ModSettingsManager.SetModDescription("Junk Drone items go straight into your inventory. ");

            // The Thunderstore icon sits one folder above the DLL in an r2modman install.
            string iconPath = Path.Combine(Path.GetDirectoryName(dllPath), "..", "icon.png");
            if (File.Exists(iconPath))
            {
                var texture = new Texture2D(2, 2);
                if (texture.LoadImage(File.ReadAllBytes(iconPath)))
                    ModSettingsManager.SetModIcon(Sprite.Create(texture,
                        new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f)));
            }
        }
    }
}
