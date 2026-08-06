using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using BepInEx.NET.Common;
using BepInExResoniteShim;
using Elements.Core;
using FrooxEngine;
using HarmonyLib;
using System.Reflection;
using Elements.Assets;

namespace BrandingEditor;

[ResonitePlugin(PluginMetadata.GUID, PluginMetadata.NAME, PluginMetadata.VERSION, PluginMetadata.AUTHORS, PluginMetadata.REPOSITORY_URL)]
[BepInDependency(BepInExResoniteShim.PluginMetadata.GUID, BepInDependency.DependencyFlags.HardDependency)]
public class Plugin : BasePlugin
{
#nullable disable
    internal static new ManualLogSource Log;

    private static ConfigEntry<string> IconPath;
    private static ConfigEntry<string> SplashPath;
    private static ConfigEntry<float> RelativeSize;
    private static ConfigEntry<float2> LoadingBarOffset;

#nullable enable
    private const string PathSuffix = "\nRelative paths are relative to the mod's dll loaction.";
    private const string ConfigSuffix = "\n\nChanging this option will require a game restart to apply.";

    private static string? OurPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

    public override void Load()
    {
        IconPath = Config.Bind("General", "IconPath", "./Resources/icon.png", 
            "The path to the icon which will be seen on the taskbar." + PathSuffix);
        Config.Bind("General", "ReloadIcon", default(dummy), 
            new ConfigDescription("Click this button to reload the icon manually.", null, new Action(UpdateIcon)));
        SplashPath = Config.Bind("General", "SplashPath", "./Resources/splash.png", 
            "The path to the splash image which can be seen while Resonite is loading." + PathSuffix + ConfigSuffix);
        RelativeSize = Config.Bind("General", "RelativeSize", 0.3f, 
            "The height of the splash image relative to the window height (0.5 = half window height)." + ConfigSuffix);
        LoadingBarOffset = Config.Bind("General", "LoadingBarOffset", new float2(0, -0.4f), 
            "The position offset of the loading bar on the splash screen relative to the window height." + ConfigSuffix);

        IconPath.SettingChanged += (_, _) =>
        {
            UpdateIcon();
        };

        Log = base.Log;
        Log.LogInfo($"Plugin {PluginMetadata.GUID} is loaded!");

        HarmonyInstance.PatchAll();
    }

    private static void UpdateIcon()
    {
        if (Engine.Current == null) return;

        var iconPath = ProcessPath(IconPath.Value);
        if (File.Exists(iconPath))
        {
            var rendererIcon = Bitmap2D.Load(iconPath, false);
            if ((rendererIcon.Size != 128).Any())
            {
                rendererIcon = rendererIcon.GetRescaled(128, 128);
            }
            Engine.Current.RenderSystem.SetWindowIcon(rendererIcon);
        }
    }

    private static string? ProcessPath(string path)
    {
        try
        {
            if (OurPath != null && !Path.IsPathRooted(path))
            {
                path = Path.Combine(OurPath, path);
            }
            return Path.GetFullPath(Environment.ExpandEnvironmentVariables(path));
        }
        catch (Exception e)
        {
            Log.LogWarning($"Could not process path {path}: {e}");
            return null;
        }
    }

    [HarmonyPatch(typeof(Engine), "Initialize")]
    public class LaunchOptionsPatch
    {
        public static void Prefix(LaunchOptions options)
        {
            try
            {
                var iconPath = ProcessPath(IconPath.Value);
                if (File.Exists(iconPath))
                    options.OverrideRendererIcon = IconDescriptor.FromFile(iconPath);
                else
                    Log.LogWarning($"Could not find icon file at {iconPath}! Taskbar icon will not be adjusted.");

                var splashPath = ProcessPath(SplashPath.Value);
                if (File.Exists(splashPath))
                    options.OverrideSplashScreen =
                        SplashScreenDescriptor.FromFile(splashPath, LoadingBarOffset.Value, RelativeSize.Value);
                else
                    Log.LogWarning($"Could not find splash file at {splashPath}! Splash screen will not be adjusted.");
            }
            catch(Exception e)
            {
                Log.LogError("Failed to change splash screen / icon! Error: " + e);
            }
        }
    }
}
