// 2.0.1 (Nutzer ueber den Hauptchat 05.12.: "Du hast auch das skill inventar nicht an die chest craft reach angeschlossen"):
// Freischalt-Kosten (Spalten, Reihen 7+8, Ring-Zellen) zaehlen und verbrauchen wie PoVs Crafting auch aus Kisten in
// Reichweite, sobald der Charakter PoVs Talent "From Nearby Chests" (Stat CraftFromChests) hat. Gem Rows nutzt dafuer PoVs
// eigene Methoden (Reichweite, Karren, Verbrauch); hier wird geprueft, dass es sie in PoV und Valheim so gibt.
using System;
using System.Collections.Generic;
using System.IO;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static string Sig(Mono.Cecil.MethodDefinition md)
    {
        var ps = new string[md.Parameters.Count];
        for (int i = 0; i < ps.Length; i++) ps[i] = md.Parameters[i].ParameterType.FullName;
        return md.Name + "(" + string.Join(",", ps) + ")";
    }

    static bool HasStatic(Mono.Cecil.ModuleDefinition mod, string type, string name, string[] pars, string ret)
    {
        Mono.Cecil.TypeDefinition t = mod.GetType(type);
        if (t == null) return false;
        string want = name + "(" + string.Join(",", pars) + ")";
        foreach (Mono.Cecil.MethodDefinition md in t.Methods)
            if (md.IsStatic && Sig(md) == want && (ret == null || md.ReturnType.FullName == ret)) return true;
        return false;
    }

    static void TaskChests(string povPath, string managedDir)
    {
        System.Console.WriteLine("Freischalt-Kosten aus Kisten (2.0.1)");

        // Regel: nur mit dem Talent zaehlen die Kisten mit; ohne wird gar nicht in Kisten gesucht
        bool asked = false;
        Ok(UnlockShop.SourceCount(true, 2, () => 7) == 7 && UnlockShop.SourceCount(false, 2, () => { asked = true; return 7; }) == 2 && !asked,
            "Shop_ChestsCountOnlyWithTalent");
        string note = UnlockShop.SourceNote(true);
        Ok(note != null && note.ToLowerInvariant().Contains("chest") && UnlockShop.SourceNote(false) == null, "Shop_TipSaysChestsCount (" + note + ")");

        // 2.0.2 (Spieltest 2.0.1: "ging nicht mit craft aus kisten"): PoVs Verbrauch fragt ChestsNow (219 oder das Rezept im
        // Handwerksfenster). Waehrend Gem Rows selbst zahlt und ein Kisten-Talent da ist, sagt ChestsNow ja; sonst bleibt PoVs Wert.
        Ok(!ChestDraw.ForceChests(false, true, false) && ChestDraw.ForceChests(true, true, false)
            && !ChestDraw.ForceChests(true, false, false) && ChestDraw.ForceChests(false, false, true) && ChestDraw.ForceChests(true, false, true),
            "Chests_ForcedOnlyWhileGemRowsPays");
        string rep = ChestDraw.Report("Col1", true, false, 10f, 2, new[] { new[] { "Flint", "3", "10", "10" }, new[] { "Deer hide", "0", "5", "5" } });
        Ok(rep != null && rep.Contains("Col1") && rep.Contains("10 m") && rep.Contains("2 ") && rep.Contains("Flint 3/10/10") && rep.Contains("Deer hide 0/5/5"),
            "Chests_ReportNamesTalentReachChestsItems (" + rep + ")");

        // 2.0.3 (Spieltest 2.0.2, Col4: "PT_BrandYagluth 0/1 - weniger als noetig", trotzdem freigeschaltet): nur bei voller
        // Zahlung freischalten; sonst alles schon Genommene zurueck (je Item hoechstens die Kosten), nichts freischalten.
        var back = new List<string>();
        bool paid = UnlockShop.Settle(new[] { 1, 1, 10, 10 }, new[] { 1, 0, 10, 10 }, (i, n) => back.Add(i + ":" + n));
        Ok(!paid && string.Join(",", back.ToArray()) == "0:1,2:10,3:10", "Shop_ShortPaymentGivesBackAndStaysLocked (" + string.Join(",", back.ToArray()) + ")");
        back.Clear();
        paid = UnlockShop.Settle(new[] { 1, 10 }, new[] { 1, 10 }, (i, n) => back.Add(i + ":" + n));
        Ok(paid && back.Count == 0, "Shop_FullPaymentUnlocksWithoutGivingBack");
        back.Clear();
        paid = UnlockShop.Settle(new[] { 1, 5, 3 }, new[] { -2, 7, 0 }, (i, n) => back.Add(i + ":" + n));
        Ok(!paid && string.Join(",", back.ToArray()) == "1:5", "Shop_GiveBackNeverMoreThanCostOrNegative (" + string.Join(",", back.ToArray()) + ")");
        string holder = ChestDraw.HolderLine("piece_chest_wood", 6.4f, 3, false, true, false, 1, 2);
        Ok(holder.Contains("piece_chest_wood") && holder.Contains("6.4 m") && holder.Contains("3x") && holder.Contains("Besitzer nein")
            && holder.Contains("in Benutzung ja") && holder.Contains("Weltstufe 1/2"), "Chests_HolderLineNamesState (" + holder + ")");

        // Bindungen: jede PoV-Methode, die ChestDraw per Reflection nimmt, gibt es so (statisch, gleiche Parameter)
        Mono.Cecil.ModuleDefinition pov = Mono.Cecil.ModuleDefinition.ReadModule(povPath);
        string bad = "";
        foreach (string[] m in ChestDraw.Members)
        {
            var pars = new string[m.Length - 3];
            Array.Copy(m, 3, pars, 0, pars.Length);
            if (!HasStatic(pov, m[0], m[1], pars, m[2])) bad += " " + m[0] + "." + m[1];
        }
        // 2.0.2: Diagnose-Methoden (Werkbank, Reichweite) ebenso
        foreach (string[] m in ChestDraw.Diag)
        {
            var pars = new string[m.Length - 3];
            Array.Copy(m, 3, pars, 0, pars.Length);
            if (!HasStatic(pov, m[0], m[1], pars, m[2])) bad += " " + m[0] + "." + m[1];
        }
        string need = "";
        foreach (string[] m in ChestDraw.Members) need += " " + m[1];
        if (need.IndexOf(" get_AnyChests", StringComparison.Ordinal) < 0 || need.IndexOf(" ChestsNow", StringComparison.Ordinal) < 0) bad += " (AnyChests/ChestsNow nicht gebunden)";
        // PoVs Patch, der in Player.ConsumeResources aus Kisten nimmt (sonst verbraucht Valheim nur aus der Tasche)
        Mono.Cecil.TypeDefinition patch = pov.GetType(ChestDraw.ConsumePatch);
        bool patchOk = false;
        if (patch != null) foreach (Mono.Cecil.MethodDefinition md in patch.Methods) if (md.Name == "Prefix" && md.Parameters.Count > 0 && md.Parameters[0].ParameterType.FullName == "Player") patchOk = true;
        if (!patchOk) bad += " " + ChestDraw.ConsumePatch;
        Mono.Cecil.ModuleDefinition vh = Mono.Cecil.ModuleDefinition.ReadModule(Path.Combine(managedDir, "assembly_valheim.dll"));
        bool consumeOk = false;
        Mono.Cecil.TypeDefinition player = vh.GetType("Player");
        if (player != null)
            foreach (Mono.Cecil.MethodDefinition md in player.Methods)
                if (!md.IsStatic && md.IsPublic && Sig(md) == "ConsumeResources(Piece/Requirement[],System.Int32,System.Int32,System.Int32)") consumeOk = true;
        if (!consumeOk) bad += " Player.ConsumeResources";
        Ok(ChestDraw.Members.Length >= 3 && bad.Length == 0, "Pov_ChestDrawBindings (PoV " + pov.Assembly.Name.Version + ")" + bad);

        // 2.0.2: Rucksack-API (AdventureBackpacks) aus dem Download-Cache (downloads\Vapok-AdventureBackpacks-*), alle Versionen
        string downloads = argCore == null ? null : Path.GetFullPath(Path.Combine(argCore, "..", "..", "..", "..", ".."));
        int seen = 0;
        if (downloads != null && Directory.Exists(downloads))
            foreach (string dir in Directory.GetDirectories(downloads, "Vapok-AdventureBackpacks-*"))
            {
                string ab = Path.Combine(dir, Path.Combine("extracted", Path.Combine("plugins", "AdventureBackpacks.dll")));
                if (!File.Exists(ab)) continue;
                seen++;
                Ok(HasStatic(Mono.Cecil.ModuleDefinition.ReadModule(ab), Backpack.ApiType, Backpack.ApiMethod, new[] { "Player", "Inventory&" }, "System.Boolean"),
                    "AB_Rucksack_API (" + Path.GetFileName(dir) + ")");
            }
        Ok(seen > 0, "AB_Rucksack_API_gefunden (" + seen + ")");
    }
}
