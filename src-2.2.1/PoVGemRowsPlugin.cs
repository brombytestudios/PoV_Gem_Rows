// PoV Gem Rows: ersetzt das Hex-Board von Path of Valheiman 7 (Ausruestung -> Skills) durch Gem-Reihen (seit 2.0.0: 8 Reihen zu
// 1 Haupt- und 6 Support-Sockeln plus Aura-Bereich 6 + 6, freigeschaltet je Biom; Docs\GemRows-Freischaltung-Entwurf.md). Bis 1.x: 10 Reihen mit je
// 1 Haupt-Sockel und 5 Support-Sockeln, ein Gem-Inventar mit 32 Plaetzen (8 x 4, seit 1.0.5) und eine gemessene DPS-Anzeige.
// PoVs Board-Regeln (GemBoard.Resolve) bleiben unveraendert; "Nachbar" heisst "gleiche Reihe".
// 2.0.1 (Spieltest 05.12.): Zuruecklegen erst mit geladenen Charakterdaten, Aura-Rahmen am Board, Leiste mit Feldern, Fenster
// ohne Ablage-Zuschlag der Bridge (RowBox.Declared), Tooltip fuer unbekannte Gems. 2.0.2: Ueberschriften "Auras" und
// "Gem inventory" sichtbar (Beschriftungsart Name statt Accent), Kisten mit jedem Kisten-Talent. 2.0.3: Ueberschriften 18 hoch
// statt 16 (TMP-Truncate blendete sie aus), Freischaltung nur bei voller Zahlung, sonst Genommenes zurueck. 2.0.4: Fenster wie
// Entwurf A (Kosten-Fenster mit Unlock-Knopf, Haken/Schloss, verliehene Gems mittig oben, Auras/Supports links, Ueberschriften).
// 2.0.5 (PoV 7.1.2): PoVs Hotbar-Binds durch das Reihen-Fenster (Rechtsklick bricht die Bind-Auswahl ab, Klick ins Gem-Inventar
// beendet sie) und Diagnose-Zeilen fuer Auswahl, Platz, Angriff, Umzug gebundener Gems und PoVs Lektionen (HotbarBind.cs).
// Gebaut aus src-pov712\ (Build-PoVGemRows-pov712.ps1); laeuft auch unter PoV 7.0.2 (ohne Binds tut HotbarBind nichts).
// 2.0.6 (PoV 7.2.1): GemCast.Build hat zwei Ueberladungen - DpsMeter nimmt die mit 9 Parametern (2.0.5 schaltete sich unter
// 7.2.1 per AmbiguousMatchException ganz ab). PoVs Hotbar-Sockel (HotbarSocket.cs): Ziehen aus einer Reihe auf einen Sockel
// bindet, ohne dass der Gem danach in die Tasche geht; Gems im Gem-Inventar gehen nicht in Sockel; ein verliehener Gem nimmt den
// ersten freien Haupt-Sockel. Gebaut aus src-pov721\ (Build-PoVGemRows-pov721.ps1); laeuft unter 7.2.1, 7.1.2 und 7.0.2.
// 2.1.0 (Auftrag 06.12.2026, Docs\GemRows-AuraZiele-Entwurf.md): Ziele je Support im Aura-Bereich. Ohne Eintrag gilt ein Support
// wie bisher fuer jede Aura dort; Linksklick auf einen Support startet die Zielwahl, Klick auf eine Aura schaltet sie fuer ihn
// um. Die Zuordnung haengt am Gem (Iid), liegt je Charakter in m_customData (AuraTargets.cs) und wirkt ueber die Nachbarschaft
// waehrend GemBoard.Resolve (AuraLinks.cs, RowCells.cs). Punkte unter den Auren und der Rand der Supports zeigen, was wirkt. Der
// Eitr-Aufschlag je weiterer Aura bleibt wie er war (Entscheidung des Nutzers). Gebaut aus src-2.1\ (Build-PoVGemRows-2.1.ps1).
// 2.1.1 (Wunsch des Nutzers 06.12.2026: "das inventar etwas kleiner machen und dafuer das UI oben groesser, man erkennt oft die
// gems oben drin nicht richtig"; Auswahl: Inventar 12 breit): das Gem-Inventar steht in 4 Zeilen zu 12 statt 6 zu 8, die
// gesparte Hoehe geht an die Sockel oben (Leiste, Reihen, Aura-Bereich). Nur RowLayout.Fit und die Anordnung; Speicher,
// Reihenfolge und Extra-Reihen (zu 8) bleiben. Gebaut aus src-2.1.1\ (Build-PoVGemRows-2.1.1.ps1).
// 2.1.2 (Nutzer 06.12.2026: "der aura support der movement speed gibt soll nur einmal supporten koennen und nicht all"; Auswahl
// "Beide"): Battle Hymn (senf-battle-hymn) und Following Wind (support-aura-movement) unterstuetzen im Aura-Bereich hoechstens
// eine Aura (AuraLinks.SingleTarget, leicht zu ergaenzen). Standard ist die erste Aura der Reihe (eingeschaltete zuerst), ein
// Klick in der Zielwahl verlegt das Ziel. Ziel-Mengen aus 2.1.0/2.1.1 wirken als ein Ziel und werden beim Zeichnen des Fensters
// gekuerzt. Gebaut aus src-2.1.2\ (Build-PoVGemRows-2.1.2.ps1).
// 2.1.3 (Befund 07.12.2026, Docs\Hotbar-Sockel-Befund.md: ein Mitspieler zog Fan of Knives auf einen Hotbar-Sockel, danach war
// der Gem nicht mehr aktiv): Ein Gem, der ueber einem Hotbar-Sockel losgelassen wird, bleibt, wo er ist, und der Spieler liest,
// warum er nicht hineingeht (PoVs Sockel nimmt nur Gems des Erstangriffs; fuer alle anderen fiel der Gem bisher wortlos als Item
// in die Tasche). Kopfzeile und Tooltip sagen, was der Rechtsklick hier wirklich tut (ins Gem-Inventar, nicht "on the cursor");
// Skills auf einer anderen Taste (Zweitangriff, Block, ...) tragen den Hinweis "<Taste>: needs no hotbar socket", und ein Linksklick
// auf so einen Gem in der Reihe sagt es ebenfalls (RowHints.cs, HotbarSocket.cs). Nur Spieler-Seite.
// Fuer Version 2.1.0 (PoV 7.3.0, Nutzer 07.12.2026 "Lektions-Gem frueh zulassen"): PoVs erste Gem-Lektion laeuft unter Gem Rows
// durch - Aura-Platz 1 und sein Support-Platz nehmen vor dem ersten Spalten-Schritt die beiden Lektions-Gems (Lesson.cs); PoVs
// neue Gem-Karte zeigt keine Kapazitaet (RowHints.CardPostfix); Diagnosezeile fuer den Rechtsklick auf einen Sockel
// (HotbarBind.NoUsePostfix). Die Aura-Anzeige liest wie bisher PoVs berechnete Reserve (unter 7.3.0 +20 % je Support).
// Gebaut aus src-2.1.3\ (Build-PoVGemRows-2.1.3.ps1); laeuft unter PoV 7.3.0, 7.2.1, 7.1.2 und 7.0.2.
// 2.2.0 (PoV 7.5.1, fuer Version 3.0.0; Entscheidungen des Nutzers 09.12.2026): PoV 7.5.1 ersetzt die Hotbar-Binds und -Sockel
// durch drei Skill-Buttons und schaltet per Rechtsklick. HotbarBind.cs/HotbarSocket.cs sind entfallen. "Rechtsklick wie PoV":
// Rechtsklick schaltet Auren, Meta-Gems und Effekt-Eingaenge, jeden anderen Gem legt er ins Gem-Inventar; Strg+Klick legt ins
// Gem-Inventar; Linksklick nimmt auf den Zeiger (RowPanel.ClickRoute). "Eigener Platz": die Buttons stehen im Board rechts in der
// Zeile der Gem-Inventar-Ueberschrift, die Hoehe kommt aus dem Gem-Inventar (RowLayout.PlaceButtons, Buttons.cs); Gems aus dem
// Gem-Inventar gehen nicht auf einen Button. PoVs Off wird beim Umzug mit aufgeraeumt. "Sonderregel": vor Eikthyr nimmt der erste
// Support-Sockel der Reihe mit dem Lektions-Skill nur den Knockback der Lektion (Lesson.cs). Kopfzeile und Tooltip nach PoVs
// neuen Texten (RowHints.cs). Gebaut aus src-2.2.0\ (Build-PoVGemRows-2.2.0.ps1) nur fuer PoV 7.5.1.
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
        public const string PluginVersion = "2.2.1";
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
