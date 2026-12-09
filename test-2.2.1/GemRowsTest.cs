// Offline-Pruefung von PoV Gem Rows gegen die echte PoV-DLL. Startet nichts vom Spiel.
// Bauen und Aufruf: Tools\PoVGemRows\Build-PoVGemRows.ps1 -Test
// Aufruf von Hand: GemRowsTest.exe <Plugin-DLL> <PoV-DLL> <Suchordner...>
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Senfdeckel.PoVGemRows;


public static partial class GemRowsTest
{
    static readonly List<string> dirs = new List<string>();
    internal const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    internal const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static int bad, cases;
    internal static Assembly pov;
    internal static Harmony harmony;

    static int Main(string[] args)
    {
        dirs.Add(Path.GetDirectoryName(Path.GetFullPath(args[0])));
        for (int i = 1; i < args.Length; i++) dirs.Add(Directory.Exists(args[i]) ? args[i] : Path.GetDirectoryName(Path.GetFullPath(args[i])));
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try { return Body(args); }
        catch (Exception e) { System.Console.WriteLine("  FALSCH Ausnahme: " + e); return 1; }
    }

    internal static void Ok(bool ok, string what) { cases++; if (!ok) bad++; System.Console.WriteLine((ok ? "  ok   " : "  FALSCH ") + what); }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        pov = Assembly.LoadFrom(args[1]);
        argPov = args[1];
        argManaged = args.Length > 3 ? args[3] : null;
        argCore = args.Length > 2 ? args[2] : null;
        PoVGemRowsPlugin.log = new BepInEx.Logging.ManualLogSource("test");
        BepInEx.Logging.Logger.Listeners.Add(new ConsoleListener());
        BepInEx.Logging.Logger.Sources.Add(PoVGemRowsPlugin.log);

        // 2.2.0: Fassung der geladenen PoV-DLL (Plugin.VERSION per Cecil). Gem Rows 2.2.0 ist nur fuer PoV 7.5.1; Tests mit
        // PoV-IL haben dafuer eigene Erwartungen (V751), gegen andere Fassungen pruefen sie wie bisher (Kontrolle).
        PovVer = ReadPovVersion(args[1]);
        System.Console.WriteLine("PoV-Fassung (Plugin.VERSION per Cecil): " + (PovVer ?? "keine (keine PoV-DLL?)"));
        Ok(V751, "Suite_PovIs751 (Gem Rows 2.2.0 nur fuer PoV 7.5.1; geladen: " + (PovVer ?? "keine PoV") + ")");

        System.Console.WriteLine("Aufgabe 1");
        string missing = Pov.Bind();
        Ok(missing == null, "Bind_FindsEverythingOnPov701" + (missing == null ? "" : ": fehlt " + missing));
        if (missing != null) return Done();
        harmony = new Harmony("test.povgemrows");
        Offline.Prepare(harmony);
        RowPatches.OfflineTest = true;
        int n = -1; Exception ex = null;
        try { n = RowPatches.Install(harmony, true); installed = n; } catch (Exception e) { ex = e; }
        Ok(ex == null && PoVGemRowsPlugin.Dedicated, "Install_DedicatedSkipsRuntime" + (ex == null ? " (" + n + " Patches)" : ": " + ex));
        if (ex != null) return Done();

        RunMore();
        return Done();
    }

    static partial void RunMore();

    /// <summary>2.2.0: Fassung der geladenen PoV-DLL (PassiveTree.Plugin.VERSION, Konstante), null = keine PoV-DLL.</summary>
    internal static string PovVer;
    internal static bool V751 { get { return PovVer == "7.5.1"; } }

    static string ReadPovVersion(string path)
    {
        try
        {
            var mod = Mono.Cecil.ModuleDefinition.ReadModule(path, new Mono.Cecil.ReaderParameters { ReadingMode = Mono.Cecil.ReadingMode.Deferred });
            Mono.Cecil.TypeDefinition t = mod.GetType("PassiveTree.Plugin");
            if (t == null) return null;
            foreach (Mono.Cecil.FieldDefinition f in t.Fields)
                if (f.Name == "VERSION" && f.HasConstant) return f.Constant as string;
            return null;
        }
        catch (Exception) { return null; }
    }

    static int Done()
    {
        System.Console.WriteLine(cases + " Faelle, " + bad + " FALSCH");
        return bad == 0 ? 0 : 1;
    }

    sealed class ConsoleListener : BepInEx.Logging.ILogListener
    {
        public void LogEvent(object sender, BepInEx.Logging.LogEventArgs e) { System.Console.WriteLine("    [log " + e.Level + "] " + e.Data); }
        public void Dispose() { }
    }

    static Assembly Resolve(object s, ResolveEventArgs e)
    {
        string name = new AssemblyName(e.Name).Name + ".dll";
        foreach (string d in dirs)
        {
            string hit = null;
            try { foreach (string f in Directory.GetFiles(d, name, SearchOption.AllDirectories)) { hit = f; break; } }
            catch (Exception) { }
            if (hit != null) return Assembly.LoadFrom(hit);
        }
        return null;
    }
}

// Ersatz fuer PoV-Teile, die ausserhalb des Spiels nicht laden (PassiveTree.Tunables). Nur im Test.
static class Offline
{
    internal static void Prepare(Harmony h)
    {
        h.Patch(AccessTools.Method(Pov.GemDefType, "P", new[] { typeof(string) }), new HarmonyMethod(typeof(Offline).GetMethod("PPrefix", GemRowsTest.S)));
        // Eitr-Reserve von Meta-Triggern und Auren braucht den Spielstand (Progress.Current): offline 0.
        var zero = new HarmonyMethod(typeof(Offline).GetMethod("ZeroPrefix", GemRowsTest.S));
        h.Patch(AccessTools.Method("PassiveTree.Gems.MetaEnergy:Reserve"), zero);
        // Auren: PoVs erster Term (reserve-share x volles Eitr) aus den Test-Parametern; ohne den Parameter wie bisher 0.
        h.Patch(AccessTools.Method(Pov.GemBoardType, "ReserveOf"), new HarmonyMethod(typeof(Offline).GetMethod("ReservePrefix", GemRowsTest.S)));
        // Support-Werte rechnet PoV ueber den Gem-Katalog (laedt offline nicht): leere SupportMods.
        h.Patch(AccessTools.Method(Pov.GemBoardType, "SupportOn"), new HarmonyMethod(typeof(Offline).GetMethod("NoModsPrefix", GemRowsTest.S)));
        // GemCatalog laedt offline nicht (statischer Konstruktor, laeuft schon beim Patchen von Find): GemInstance.Parse
        // liest offline die Test-Gems, sonst wie PoV (Id~Iid~Rank~Rev, unbekannte Id = null).
        h.Patch(AccessTools.Method(Pov.GemInstanceType, "Parse", new[] { typeof(string) }), new HarmonyMethod(typeof(Offline).GetMethod("ParsePrefix", GemRowsTest.S)));
        // PoV 7.1.x: GemBoard.Resolve ruft ItemGrants.Awake(b) und ItemGrants.Dormant(g, awake). ItemGrants hat seit 7.1.x statische
        // Felder vom Typ Player/ItemData und laedt ausserhalb von Unity nicht (TypeLoadException beim ersten Resolve). Offline gibt es
        // keine Hand-Items: Awake -> leer, Dormant -> null (wie ohne verleihende Items). Unter 7.0.2 findet der Transpiler nichts.
        h.Patch(AccessTools.Method(Pov.GemBoardType, "Resolve"), transpiler: new HarmonyMethod(typeof(Offline).GetMethod("NoHandsTranspiler", GemRowsTest.S)));
    }

    internal static int noHandsSites;

    static IEnumerable<CodeInstruction> NoHandsTranspiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction ci in instructions)
        {
            var m = ci.operand as MethodInfo;
            string stub = null;
            if (m != null && ci.opcode == System.Reflection.Emit.OpCodes.Call && m.DeclaringType != null && m.DeclaringType.FullName == "PassiveTree.Gems.ItemGrants")
            {
                if (m.Name == "Awake" && m.GetParameters().Length == 1) stub = "AwakeStub";
                else if (m.Name == "Dormant" && m.GetParameters().Length == 2) stub = "DormantStub";
            }
            if (stub == null) { yield return ci; continue; }
            noHandsSites++;
            var r = new CodeInstruction(System.Reflection.Emit.OpCodes.Call, typeof(Offline).GetMethod(stub, GemRowsTest.S));
            r.labels.AddRange(ci.labels);
            r.blocks.AddRange(ci.blocks);
            yield return r;
        }
    }

    static Dictionary<string, string> AwakeStub(object b) { return new Dictionary<string, string>(); }
    static string DormantStub(object g, Dictionary<string, string> awake) { return null; }

    static bool NoModsPrefix(ref object __result) { __result = Activator.CreateInstance(AccessTools.TypeByName("PassiveTree.Gems.SupportMods"), true); return false; }

    static bool ParsePrefix(string __0, ref object __result)
    {
        __result = null;
        string[] p = __0 == null ? new string[0] : __0.Split('~');
        object d;
        int rank, rev = 0;
        if (p.Length < 3 || !GemRowsTest.Defs.TryGetValue(p[0], out d) || !int.TryParse(p[2], out rank)) return false;
        if (p.Length > 3) int.TryParse(p[3], out rev);
        object gi = Activator.CreateInstance(Pov.GemInstanceType, true);
        Pov.GemInstanceType.GetField("Def").SetValue(gi, d);
        Pov.GemInstanceType.GetField("Iid").SetValue(gi, p[1]);
        Pov.GemInstanceType.GetField("Rank").SetValue(gi, rank);
        Pov.GemInstanceType.GetField("Rev").SetValue(gi, rev);
        __result = gi;
        return false;
    }

    static bool ZeroPrefix(ref float __result) { __result = 0f; return false; }

    static bool ReservePrefix(object __0, float __2, ref float __result)
    {
        object def = __0.GetType().GetProperty("Def").GetValue(__0, null);
        float share = 0f;
        PPrefix(def, "reserve-share", ref share);
        __result = share * Math.Max(0f, __2);
        return false;
    }

    // GemDef.P liest sonst PassiveTree.Tunables (laedt offline nicht): Wert aus GemDef.Params, sonst 0.
    static bool PPrefix(object __instance, string name, ref float __result)
    {
        var ps = (List<KeyValuePair<string, float>>)Pov.GemDefType.GetField("Params").GetValue(__instance);
        __result = 0f;
        foreach (var kv in ps) if (kv.Key == name) __result = kv.Value;
        return false;
    }
}
