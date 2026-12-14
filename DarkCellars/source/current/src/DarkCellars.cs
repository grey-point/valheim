using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

[assembly: InternalsVisibleTo("DarkCellars.Tests")]
[assembly: AssemblyVersion("0.1.1.0")]
[assembly: AssemblyFileVersion("0.1.1.0")]
[assembly: AssemblyInformationalVersion("0.1.1-alpha")]
[assembly: AssemblyCompany("greypoint")]
[assembly: AssemblyProduct("DarkCellars")]

namespace DarkCellars
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class DarkCellarsPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "greypoint.darkcellars";
        public const string PluginName = "DarkCellars";
        public const string PluginVersion = "0.1.1";
        internal const string ReleaseLabel = "0.1.1-alpha";
        internal static DarkCellarsPlugin Instance;
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled, RequireShelter, DebugOverlay;
        internal static ConfigEntry<float> DetectionInterval, ScanDistance, TerrainSampleRadius;
        internal static ConfigEntry<float> ActivationThreshold, FullStrengthThreshold;
        internal static ConfigEntry<float> AmbientNightMultiplier, CelestialLightMultiplier, FadeInSeconds, FadeOutSeconds;
        internal static ConfigEntry<KeyCode> ToggleDebugKey, CycleOverrideKey;
        internal static CellarSample LastSample;
        internal static LightingBlend Blend;
        internal static DebugOverride OverrideMode;
        internal static bool CanApplyLighting => Instance != null && Instance._inWorld && !Instance._faulted;

        private Harmony _harmony;
        private CellarDetector _detector;
        private bool _initialized, _inWorld, _faulted;
        private float _nextDetection, _bannerUntil;
        private Player _lastPlayer;
        private string _status = "Waiting for player";
        private GUIStyle _style;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Logger.LogInfo("DarkCellars is client-side. Skipping headless server.");
                return;
            }
            Enabled = Config.Bind("General", "Enabled", true, "Enable local cellar lighting. No server installation is needed.");
            DetectionInterval = Number("Detection", "DetectionInterval", 0.25f, 0.1f, 1f, "Seconds between geometry scans.");
            ScanDistance = Number("Detection", "ScanDistance", 18f, 6f, 40f, "Maximum overhead/sky ray distance in metres.");
            TerrainSampleRadius = Number("Detection", "TerrainSampleRadius", 8f, 3f, 20f, "Radius of read-only surrounding terrain samples in metres.");
            ActivationThreshold = Number("Detection", "ActivationThreshold", 0.62f, 0f, 0.95f, "Raw detector score where darkness begins.");
            FullStrengthThreshold = Number("Detection", "FullStrengthThreshold", 0.82f, 0.05f, 1f, "Raw score where full cellar lighting applies. Must be above ActivationThreshold.");
            RequireShelter = Config.Bind("Detection", "RequireShelter", true, "Require vanilla shelter in Auto mode. Disable if modded floors interfere with shelter detection.");
            AmbientNightMultiplier = Number("Lighting", "AmbientNightMultiplier", 0.45f, 0f, 1.5f, "Full cellar ambient RGB, as a multiple of the active environment's night ambient. Local lights are untouched.");
            CelestialLightMultiplier = Number("Lighting", "CelestialLightMultiplier", 0f, 0f, 1f, "Full cellar directional intensity, as a fraction of the environment's night intensity. Zero removes sun/moon light.");
            FadeInSeconds = Number("Lighting", "FadeInSeconds", 0.75f, 0.05f, 5f, "Time for a full-range change toward cellar lighting.");
            FadeOutSeconds = Number("Lighting", "FadeOutSeconds", 0.6f, 0.05f, 5f, "Time for a full-range change toward normal lighting.");
            DebugOverlay = Config.Bind("Debug", "Overlay", false, "Display live detector and lighting values.");
            ToggleDebugKey = Config.Bind("Debug", "ToggleOverlayKey", KeyCode.F9, "Toggle diagnostics and write a snapshot to the BepInEx log. None disables this key.");
            CycleOverrideKey = Config.Bind("Debug", "CycleOverrideKey", KeyCode.F8, "Cycle Auto / Vanilla / Night Equivalent / Full DarkCellar. None disables this key.");
            _detector = new CellarDetector();
            _initialized = true;
            try
            {
                _harmony = new Harmony(PluginGuid);
                _harmony.PatchAll(typeof(DarkCellarsPlugin).Assembly);
                Game.isModded = true;
                Logger.LogInfo($"DarkCellars {ReleaseLabel} loaded. F8 cycles lighting; F9 shows diagnostics. Client-only.");
            }
            catch (Exception ex)
            {
                _harmony?.UnpatchSelf();
                FailSoft("initialization", ex);
            }
        }

        private ConfigEntry<float> Number(string section, string name, float value, float min, float max, string help)
        {
            return Config.Bind(section, name, value, new ConfigDescription(help, new AcceptableValueRange<float>(min, max)));
        }

        private void Update()
        {
            if (!_initialized || _faulted) return;
            try { UpdateClient(); }
            catch (Exception ex) { FailSoft("detection/update", ex); }
        }

        private void UpdateClient()
        {
            Player player = Player.m_localPlayer;
            string inactive = null;
            if (player == null) inactive = "Waiting for player";
            else if (player.IsDead()) inactive = "Player dead";
            else if (player.IsTeleporting()) inactive = "Teleporting";
            else if (player.InCutscene()) inactive = "Cutscene";
            else if (player.InInterior()) inactive = "Vanilla dungeon";
            else if (GameCamera.InFreeFly()) inactive = "Free camera";
            _inWorld = inactive == null;
            if (!_inWorld)
            {
                Blend = default(LightingBlend);
                LastSample = default(CellarSample);
                _lastPlayer = null;
                _nextDetection = 0f;
                OverrideMode = DebugOverride.Auto;
                _status = inactive;
                return;
            }
            if (player != _lastPlayer)
            {
                _lastPlayer = player;
                _nextDetection = 0f;
                Blend = default(LightingBlend);
            }
            if (!global::Console.IsVisible() && !TextInput.IsVisible() && (Chat.instance == null || !Chat.instance.HasFocus()))
            {
                if (ToggleDebugKey.Value != KeyCode.None && Input.GetKeyDown(ToggleDebugKey.Value))
                {
                    DebugOverlay.Value = !DebugOverlay.Value;
                    Logger.LogInfo(DiagnosticText());
                }
                if (CycleOverrideKey.Value != KeyCode.None && Input.GetKeyDown(CycleOverrideKey.Value))
                {
                    OverrideMode = (DebugOverride)(((int)OverrideMode + 1) % 4);
                    _bannerUntil = Time.unscaledTime + 4f;
                    Logger.LogInfo("Lighting mode: " + ModeLabel() + ". " + DiagnosticText());
                }
            }
            float night = 0f, cellar = 0f;
            _status = Enabled.Value ? "Active" : "Disabled";
            if (Enabled.Value)
            {
                if (Time.unscaledTime >= _nextDetection)
                {
                    _nextDetection = Time.unscaledTime + DetectionInterval.Value;
                    LastSample = _detector.Sample(player, ScanDistance.Value, TerrainSampleRadius.Value, RequireShelter.Value);
                }
                switch (OverrideMode)
                {
                    case DebugOverride.Auto:
                        cellar = CellarMath.Factor(LastSample.RawScore, ActivationThreshold.Value, FullStrengthThreshold.Value);
                        break;
                    case DebugOverride.NightEquivalent: night = 1f; break;
                    case DebugOverride.FullDarkCellar: cellar = 1f; break;
                }
            }
            Blend.MoveTo(night, cellar, Time.unscaledDeltaTime, FadeInSeconds.Value, FadeOutSeconds.Value);
        }

        internal static void FailSoft(string stage, Exception exception)
        {
            Blend = default(LightingBlend);
            if (Instance == null || Instance._faulted) return;
            Instance._faulted = true;
            Instance._status = "Disabled after error; see BepInEx log";
            Log?.LogError("DarkCellars disabled its lighting after a " + stage + " error. " + exception);
        }

        private void OnDisable()
        {
            _inWorld = false;
            Blend = default(LightingBlend);
        }

        private void OnDestroy()
        {
            _inWorld = false;
            Blend = default(LightingBlend);
            _harmony?.UnpatchSelf();
            _harmony = null;
            Instance = null;
        }

        private static string ModeLabel()
        {
            switch (OverrideMode)
            {
                case DebugOverride.Vanilla: return "Vanilla";
                case DebugOverride.NightEquivalent: return "Night Equivalent";
                case DebugOverride.FullDarkCellar: return "Full DarkCellar";
                default: return "Auto";
            }
        }

        private string DiagnosticText()
        {
            CellarSample s = LastSample;
            return $"DarkCellars {ReleaseLabel} | {ModeLabel()} | {_status}\n" +
                $"Auto target {CellarMath.Factor(s.RawScore, ActivationThreshold.Value, FullStrengthThreshold.Value):F2} | Cellar applied {Blend.Cellar:F2} | Night applied {Blend.Night:F2} | Raw {s.RawScore:F3}\n" +
                $"Shelter {s.Sheltered} | Cover {s.CoverPercentage:P0} | Sky {s.SkyExposure:P0} | Overhead {s.OverheadOcclusion:P0}\n" +
                $"Structural layers {s.StructuralLayers} | First ceiling {s.FirstOverheadDistance:F1}m | Layer evidence {s.LayerEvidence:F2} | Terrain above {s.TerrainAbove:P0}";
        }

        private void OnGUI()
        {
            if (!_initialized || (!DebugOverlay.Value && Time.unscaledTime >= _bannerUntil)) return;
            if (_style == null) _style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft,
                fontSize = 14, richText = false, wordWrap = true, padding = new RectOffset(10,10,8,8) };
            float width = Mathf.Min(820f, Screen.width - 36f);
            string text = DebugOverlay.Value ? DiagnosticText() : "DarkCellars: " + ModeLabel() + " | " + _status;
            GUI.Box(new Rect(18f, 120f, width, DebugOverlay.Value ? 112f : 38f), text, _style);
        }
    }

    internal enum DebugOverride { Auto, Vanilla, NightEquivalent, FullDarkCellar }
}
