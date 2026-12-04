// PoV Gem Rows: ersetzt das Hex-Board von Path of Valheiman 7 (Ausruestung -> Skills) durch 10 Gem-Reihen mit je
// 1 Haupt-Sockel und 5 Support-Sockeln, ein Gem-Inventar mit 24 Plaetzen und eine gemessene DPS-Anzeige.
// PoVs Board-Regeln (GemBoard.Resolve) bleiben unveraendert; "Nachbar" heisst "gleiche Reihe".
// Entwurf: Docs\GemReihen.md, Bauplan: Docs\GemReihen-Plan.md. PoV nur per Reflection/Harmony.
// Gebaut mit csc (.NET Framework 4, C# 5): Tools\PoVGemRows\Build-PoVGemRows.ps1
using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(PovGuid, BepInDependency.DependencyFlags.HardDependency)]
    public class PoVGemRowsPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "senfdeckel.povgemrows";
        public const string PluginName = "PoV Gem Rows";
        public const string PluginVersion = "1.0.4";
        public const string PovGuid = "treextr.pathofvalheiman";

        public static ManualLogSource log;
        public static bool Dedicated;
        public static ConfigEntry<bool> cfgEnabled, cfgShowDps, cfgLogMigration;
        public static ConfigEntry<float> cfgFightGap;

        void Awake()
        {
            log = Logger;
            cfgEnabled = Config.Bind("General", "Enabled", true,
                "An: Gem-Reihen statt Hex-Board. ACHTUNG: Aus heisst, PoV liest ein umgebautes Board nicht mehr und verwirft die Gems " +
                "in den Reihen beim naechsten Speichern (die Sicherung senfdeckel.gemrows.board bleibt, bis das Plugin wieder an ist).");
            cfgShowDps = Config.Bind("General", "ShowDps", true, "DPS der letzten Kaempfe rechts neben jeder Reihe zeigen.");
            cfgFightGap = Config.Bind("General", "DpsFightGap", 5f, "Sekunden ohne Treffer, nach denen ein Kampf als beendet gilt.");
            cfgLogMigration = Config.Bind("General", "LogMigration", true, "Umzug alter Boards ausfuehrlich ins Log schreiben.");
            if (!cfgEnabled.Value) { log.LogWarning(PluginName + ": per Config aus, nichts gepatcht."); return; }

            string missing = Pov.Bind();
            if (missing != null) { log.LogWarning(PluginName + ": abgeschaltet, PoV passt nicht (fehlt: " + missing + "). PoVs Hex-Board bleibt."); return; }
            bool dedicated = UnityEngine.SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;
            Exception error;
            int n = RowPatches.InstallSafe(new Harmony(PluginGuid), dedicated, out error);
            if (n < 0) log.LogError(PluginName + ": Patchen fehlgeschlagen, alle Patches wieder entfernt (PoVs Hex-Board bleibt): " + error);
            else log.LogInfo(PluginName + " " + PluginVersion + ": " + n + " Patches, Server-Modus " + (dedicated ? "ja" : "nein"));
        }

        float nextPoll;

        // Kampfende auch bei geschlossenem Fenster erkennen (eine Log-Zeile je Kampf); ohne Kampf nur ein Zeitvergleich.
        void Update()
        {
            if (!DpsMeter.Active || UnityEngine.Time.time < nextPoll) return;
            nextPoll = UnityEngine.Time.time + 0.5f;
            DpsMeter.Poll();
        }
    }
}
