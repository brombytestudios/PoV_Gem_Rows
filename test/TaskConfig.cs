// Aufgabe 9 des 2.0-Plans: Freischalt-Kosten, Stufen und Aura-Aufschlag aus der Config (Standardwerte ohne Config).
using System;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskConfig()
    {
        System.Console.WriteLine("Config 2.0");
        Cost d = UnlockConfig.CostOf(Step.Col5);
        Ok(!UnlockConfig.Bound && d.Level == 130 && d.Items.Count == 4 && d.Items[1].Key == "PT_BrandQueen", "Config_DefaultsWithoutBind");

        string path = Path.Combine(Path.GetTempPath(), "gemrows-test-" + Guid.NewGuid().ToString("N") + ".cfg");
        try
        {
            var cfg = new ConfigFile(path, true);
            UnlockConfig.Bind(cfg, text => new ConfigDescription(text));
            Cost bound = UnlockConfig.CostOf(Step.Rows78);
            Ok(UnlockConfig.Bound && bound.Level == 190 && bound.Items.Any(i => i.Key == "PT_BrandKall") && Math.Abs(AuraCost.Pct - 0.10f) < 0.0001f,
                "Config_BindsDefaults");
            cfg[UnlockConfig.Section, "Col5 level"].BoxedValue = 120;
            cfg[UnlockConfig.Section, "Col5 cost"].BoxedValue = "TrophySeekerQueen:2,Eitr:20";
            cfg[UnlockConfig.AuraSection, UnlockConfig.AuraPctKey].BoxedValue = 15f;
            Cost changed = UnlockConfig.CostOf(Step.Col5);
            Ok(changed.Level == 120 && changed.Items.Count == 2 && changed.Items[0].Value == 2 && Math.Abs(AuraCost.Pct - 0.15f) < 0.0001f,
                "Config_ChangesApply (" + changed.Level + ", " + AuraCost.Pct + ")");
        }
        finally
        {
            UnlockConfig.Unbind();
            AuraCost.Pct = 0.10f;
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
