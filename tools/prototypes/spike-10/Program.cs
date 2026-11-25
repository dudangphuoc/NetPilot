using HandlebarsDotNet;

// S10: Handlebars.Net with dictionary-only data (no POCO reflection) rendering agentic-assistant templates in AOT.
var root = args[0];
var hbs = Handlebars.Create();
foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "base"), "*.hbs"))
    hbs.RegisterTemplate("base/" + Path.GetFileNameWithoutExtension(file), File.ReadAllText(file));
var data = new Dictionary<string, object?>
{
    ["task"] = new Dictionary<string, object?> { ["description"] = "Thêm API xuất báo cáo", ["title"] = "Báo cáo" },
    ["role"] = new Dictionary<string, object?> { ["name"] = "Architect" },
    ["retrieval"] = new Dictionary<string, object?> { ["items"] = new object[] { new Dictionary<string, object?> { ["text"] = "ADR-7: dùng Postgres" } } },
};
var ok = 0; var failed = new List<string>();
foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "roles"), "*.hbs"))
{
    try
    {
        var output = hbs.Compile(File.ReadAllText(file))(data);
        ok++;
        if (file.EndsWith("architect.hbs")) Console.WriteLine($"[architect] {output.Length} chars, has task={output.Contains("Thêm API xuất báo cáo")}");
    }
    catch (Exception e) { failed.Add($"{Path.GetFileName(file)}: {e.GetType().Name} {e.Message}"); }
}
Console.WriteLine($"[render] ok={ok} failed={failed.Count}");
foreach (var f in failed.Take(5)) Console.WriteLine("  " + f);
return failed.Count == 0 ? 0 : 1;
