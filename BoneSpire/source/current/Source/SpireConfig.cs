using System;
using BepInEx.Configuration;
using Jotunn.Extensions;

namespace GreyPoint.BoneSpire;

internal sealed class SpireConfig : IDisposable
{
    private readonly ConfigFile file;
    private readonly ConfigEntry<float> greaterMin, greaterMax, lesserMin, lesserMax, link, radius;
    private readonly ConfigEntry<bool> enabled;
    private readonly ConfigEntry<string> preset;
    internal static bool NightEnabled { get; private set; }
    internal static float NightRadius { get; private set; } = 40f;
    internal static string NightPreset { get; private set; } = "Darklands_dark";

    internal SpireConfig(ConfigFile config)
    {
        file = config;
        greaterMin = Bind("Protection", "Greater minimum radius", 10, "Protection of an empty Greater.");
        greaterMax = Bind("Protection", "Greater maximum radius", 100, "Protection of a full Greater before Lesser contributions.");
        lesserMin = Bind("Protection", "Lesser minimum contribution", 0, "Contribution of an empty linked Lesser.");
        lesserMax = Bind("Protection", "Lesser maximum contribution", 5, "Contribution of a full linked Lesser.");
        link = Bind("Protection", "Lesser linking distance", 100, "Horizontal linking distance from each Greater.");
        enabled = config.BindConfig("Atmosphere", "EnableNightAtmosphere", true, "Show the local nighttime environment near Greater Spires.", synced: true);
        radius = Bind("Atmosphere", "NightAtmosphereRadius", 40, "Horizontal range of the night environment.");
        preset = config.BindConfig("Atmosphere", "NightAtmospherePreset", "Darklands_dark", "Name of a Valheim environment.", synced: true);
        file.SettingChanged += Changed;
        Apply();
    }

    private ConfigEntry<float> Bind(string section, string key, float value, string help) =>
        file.BindConfig(section, key, value, help + " Distance in meters.", synced: true, acceptableValues: new Distance(value));

    private sealed class Distance : AcceptableValueBase
    {
        private readonly float fallback;
        public Distance(float fallback) : base(typeof(float)) { this.fallback = fallback; }
        public override object Clamp(object value) => ProtectionValues.Distance((float)value, fallback);
        public override bool IsValid(object value) => value is float n && n >= 0f && !float.IsInfinity(n);
        public override string ToDescriptionString() => "# Enter a finite, nonnegative distance.";
    }

    private void Changed(object sender, SettingChangedEventArgs args) => Apply();
    private void Apply()
    {
        SpireRules.Protection = new ProtectionValues(greaterMin.Value, greaterMax.Value, lesserMin.Value, lesserMax.Value, link.Value);
        NightEnabled = enabled.Value;
        NightRadius = radius.Value;
        NightPreset = string.IsNullOrWhiteSpace(preset.Value) ? "Darklands_dark" : preset.Value.Trim();
        SpawnProtection.Invalidate();
        SpireAtmosphere.Invalidate();
    }

    public void Dispose()
    {
        file.SettingChanged -= Changed;
        SpireRules.Protection = new ProtectionValues(10,100,0,5,100);
        NightEnabled = false;
        SpawnProtection.Invalidate();
    }
}
