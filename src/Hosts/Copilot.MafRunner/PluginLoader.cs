using System.Reflection;
using Copilot.Maf.Sdk;
using Copilot.Maf.Sdk.Runner;
using Microsoft.Agents.AI;

namespace Copilot.MafRunner;

/// <summary>Loads every *.dll of the plugins folder and finds public static `AIAgent X(MafAgentContext)` methods marked
/// [CopilotAgent]; Copilot.Maf.Sdk and MAF come from the runner, so plugins and runner share them.</summary>
public static class PluginLoader
{
    public static List<RunnerAgent> Load(string folder, ILogger log)
    {
        var agents = new List<RunnerAgent>();
        if (!Directory.Exists(folder)) { log.LogWarning("plugins folder {Folder} not found", folder); return agents; }
        foreach (var path in Directory.EnumerateFiles(folder, "*.dll"))
        {
            Assembly assembly;
            try { assembly = Assembly.LoadFrom(path); }
            catch (BadImageFormatException) { continue; }
            foreach (var method in Factories(assembly))
            {
                var a = method.GetCustomAttribute<CopilotAgentAttribute>()!;
                var create = method.CreateDelegate<Func<MafAgentContext, AIAgent>>();
                agents.Add(new RunnerAgent(a.Key, a.Version, a.Name ?? a.Key, a.Tools, create));
                log.LogInformation("agent {Key}@{Version} from {Assembly}", a.Key, a.Version, assembly.GetName().Name);
            }
        }
        return agents;
    }

    private static IEnumerable<MethodInfo> Factories(Assembly assembly)
    {
        Type[] types;
        try { types = assembly.GetExportedTypes(); }
        catch (ReflectionTypeLoadException e) { types = [.. e.Types.OfType<Type>()]; }
        return types.SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(m => m.GetCustomAttribute<CopilotAgentAttribute>() is not null && m.ReturnType == typeof(AIAgent)
                && m.GetParameters() is [{ ParameterType: var p }] && p == typeof(MafAgentContext));
    }
}
