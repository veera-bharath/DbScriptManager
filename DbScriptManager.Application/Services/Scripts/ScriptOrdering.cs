using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;

namespace DbScriptManager.Application.Services.Scripts;

/// <summary>Keeps a database's scripts numbered 1..n in execution order.</summary>
internal static class ScriptOrdering
{
    /// <summary>Inserts at a 1-based position (appends when null or past the end) and renumbers.</summary>
    public static void Insert(List<Script> orderedScripts, Script script, int? position)
    {
        var index = position is null
            ? orderedScripts.Count
            : Math.Clamp(position.Value - 1, 0, orderedScripts.Count);

        orderedScripts.Insert(index, script);
        Renumber(orderedScripts);
    }

    public static void Renumber(IReadOnlyList<Script> orderedScripts)
    {
        for (var i = 0; i < orderedScripts.Count; i++)
        {
            orderedScripts[i].SortOrder = i + 1;
        }
    }

    /// <summary>
    /// Orders <paramref name="scripts"/> as listed in <paramref name="orderedIds"/>.
    /// The list must name every script exactly once, so nothing is silently dropped.
    /// </summary>
    public static void ApplyOrder(IReadOnlyCollection<Script> scripts, IReadOnlyList<Guid> orderedIds)
    {
        var byId = scripts.ToDictionary(s => s.ID);
        var namesEveryScriptOnce =
            orderedIds.Count == byId.Count
            && orderedIds.Distinct().Count() == orderedIds.Count
            && orderedIds.All(byId.ContainsKey);

        if (!namesEveryScriptOnce)
        {
            throw DomainBadRequestsException.ForField(
                "ScriptIds", "ScriptIds must list every script of the database exactly once.");
        }

        Renumber(orderedIds.Select(id => byId[id]).ToList());
    }
}
