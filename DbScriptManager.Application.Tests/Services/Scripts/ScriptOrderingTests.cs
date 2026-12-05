using DbScriptManager.Domain.Exception;
using DbScriptManager.Application.Services.Scripts;
using DbScriptManager.Domain.Entities;

namespace DbScriptManager.Application.Tests.Services.Scripts;

public class ScriptOrderingTests
{
    private static List<Script> Scripts(params string[] names) =>
        names.Select((name, i) => new Script { Name = name, SortOrder = i + 1 }).ToList();

    private static IEnumerable<string> NamesInOrder(IEnumerable<Script> scripts) =>
        scripts.OrderBy(s => s.SortOrder).Select(s => s.Name);

    [Fact]
    public void Insert_without_position_appends()
    {
        var scripts = Scripts("a", "b");

        ScriptOrdering.Insert(scripts, new Script { Name = "c" }, position: null);

        Assert.Equal(["a", "b", "c"], NamesInOrder(scripts));
    }

    [Fact]
    public void Insert_at_position_one_goes_first_and_renumbers()
    {
        var scripts = Scripts("a", "b");

        ScriptOrdering.Insert(scripts, new Script { Name = "c" }, position: 1);

        Assert.Equal(["c", "a", "b"], NamesInOrder(scripts));
        Assert.Equal([1, 2, 3], scripts.Select(s => s.SortOrder));
    }

    [Fact]
    public void Insert_past_the_end_appends()
    {
        var scripts = Scripts("a");

        ScriptOrdering.Insert(scripts, new Script { Name = "b" }, position: 99);

        Assert.Equal(["a", "b"], NamesInOrder(scripts));
    }

    [Fact]
    public void ApplyOrder_renumbers_in_the_given_order()
    {
        var scripts = Scripts("a", "b", "c");

        ScriptOrdering.ApplyOrder(scripts, [scripts[2].ID, scripts[0].ID, scripts[1].ID]);

        Assert.Equal(["c", "a", "b"], NamesInOrder(scripts));
    }

    [Fact]
    public void ApplyOrder_rejects_a_list_missing_a_script()
    {
        var scripts = Scripts("a", "b");

        Assert.Throws<DomainBadRequestsException>(() => ScriptOrdering.ApplyOrder(scripts, [scripts[0].ID]));
    }

    [Fact]
    public void ApplyOrder_rejects_duplicates_and_unknown_ids()
    {
        var scripts = Scripts("a", "b");

        Assert.Throws<DomainBadRequestsException>(() =>
            ScriptOrdering.ApplyOrder(scripts, [scripts[0].ID, scripts[0].ID]));
        Assert.Throws<DomainBadRequestsException>(() =>
            ScriptOrdering.ApplyOrder(scripts, [scripts[0].ID, Guid.NewGuid()]));
    }
}
