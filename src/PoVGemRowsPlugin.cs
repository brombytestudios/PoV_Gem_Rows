// PoV Gem Rows: ersetzt das Hex-Board von Path of Valheiman 7 (Ausruestung -> Skills) durch Gem-Reihen (seit 2.0.0: 8 Reihen zu
// 1 Haupt- und 6 Support-Sockeln plus Aura-Bereich 6 + 6, freigeschaltet je Biom; Docs\GemRows-Freischaltung-Entwurf.md). Bis 1.x: 10 Reihen mit je
// 1 Haupt-Sockel und 5 Support-Sockeln, ein Gem-Inventar mit 32 Plaetzen (8 x 4, seit 1.0.5) und eine gemessene DPS-Anzeige.
// PoVs Board-Regeln (GemBoard.Resolve) bleiben unveraendert; "Nachbar" heisst "gleiche Reihe".
// 2.0.1 (Spieltest 05.12.): Zuruecklegen erst mit geladenen Charakterdaten, Aura-Rahmen am Board, Leiste mit Feldern, Fenster
// ohne Ablage-Zuschlag der Bridge (RowBox.Declared), Tooltip fuer unbekannte Gems. 2.0.2: Ueberschriften "Auras" und
// "Gem inventory" sichtbar (Beschriftungsart Name statt Accent), Kisten mit jedem Kisten-Talent. 2.0.3: Ueberschriften 18 hoch
// statt 16 (TMP-Truncate blendete sie aus), Freischaltung nur bei voller Zahlung, sonst Genommenes zurueck. 2.0.4: Fenster wie
// Entwurf A (Kosten-Fenster mit Unlock-Knopf, Haken/Schloss, verliehene Gems mittig oben, Auras/Supports links, Ueberschriften).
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
    [BepInDependency(JotunnGuid, BepInDependency.DependencyFlags.HardDependency)]   // 2.0.0: Config-Sync der Freischalt-Kosten
    public class PoVGemRowsPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "senfdeckel.povgemrows";
        public const string PluginName = "PoV Gem Rows";
        public const string PluginVersion = "2.0.4";
        public const string PovGuid = "treextr.pathofvalheiman", JotunnGuid = "com.jotunn.jotunn";

        public static ManualLogSource log;
        public static bool Dedicated;
        public static ConfigEntry<bool> cfgEnabled, cfgShowDps, cfgLogMigration;
        public static ConfigEntry<float> cfgFightGap;
        public static ConfigEntry<string> cfgWindow;

        void Awake()
        {
            log = Logger;
            cfgEnabled = Config.Bind("General", "Enabled", true,
                "An: Gem-Reihen statt Hex-Board. ACHTUNG: Aus heisst, PoV liest ein umgebautes Board nicht mehr und verwirft die Gems " +
                "in den Reihen beim naechsten Speichern (die Sicherung senfdeckel.gemrows.board bleibt, bis das Plugin wieder an ist).");
            cfgShowDps = Config.Bind("General", "ShowDps", true, "DPS der letzten Kaempfe rechts neben jeder Reihe zeigen.");
            cfgFightGap = Config.Bind("General", "DpsFightGap", 5f, "Sekunden ohne Treffer, nach denen ein Kampf als beendet gilt.");
            cfgLogMigration = Config.Bind("General", "LogMigration", true, "Umzug alter Boards ausfuehrlich ins Log schreiben.");
            cfgWindow = Config.Bind("Intern", "GemWindowMeasured", "", "Von Gem Rows gemessen (Gem-Fenster unter der SeneaL-Bridge: Leinwand, Platz, Rahmen, " +
                "Inventarzelle, Reiterbreite, letzte Groesse), damit das Fenster schon beim ersten Oeffnen seine feste Groesse hat. Nicht von Hand aendern; leer = neu messen.");
            UnlockConfig.Bind(Config, Synced);
            if (!cfgEnabled.Value) { log.LogWarning(PluginName + ": per Config aus, nichts gepatcht."); return; }

            string missing = Pov.Bind();
            if (missing != null) { log.LogWarning(PluginName + ": abgeschaltet, PoV passt nicht (fehlt: " + missing + "). PoVs Hex-Board bleibt."); return; }
            bool dedicated = UnityEngine.SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;
            Exception error;
            int n = RowPatches.InstallSafe(new Harmony(PluginGuid), dedicated, out error);
            if (n < 0) log.LogError(PluginName + ": Patchen fehlgeschlagen, alle Patches wieder entfernt (PoVs Hex-Board bleibt): " + error);
            else log.LogInfo(PluginName + " " + PluginVersion + ": " + n + " Patches, Server-Modus " + (dedicated ? "ja" : "nein"));
        }

        // 2.0.0: Jotunn schickt Eintraege mit seinen ConfigurationManagerAttributes { IsAdminOnly = true } vom Server (nur fuer
        // Plugins mit Jotunn-Abhaengigkeit). Jotunn-Typen nur in JotunnSync, damit ein Ladefehler hier im try/catch bleibt.
        static bool syncOn = true;

        static ConfigDescription Synced(string text)
        {
            object[] tags = new object[0];
            if (syncOn)
            {
                try { tags = new[] { JotunnAdminOnly() }; }
                catch (Exception e) { syncOn = false; if (log != null) log.LogWarning("Config-Sync aus (Jotunn): " + e.Message); }
            }
            return new ConfigDescription(text + " In multiplayer the server's value applies.", null, tags);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static object JotunnAdminOnly() { return JotunnSync.AdminOnly(); }

        static class JotunnSync
        {
            public static object AdminOnly() { return new global::ConfigurationManagerAttributes { IsAdminOnly = true }; }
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
