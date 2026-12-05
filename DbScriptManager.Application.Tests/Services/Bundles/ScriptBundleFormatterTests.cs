using DbScriptManager.Application.Services.Bundles;

namespace DbScriptManager.Application.Tests.Services.Bundles;

public class ScriptBundleFormatterTests
{
    [Fact]
    public void Formats_scripts_in_order_with_the_legacy_delimiters()
    {
        var bundle = ScriptBundleFormatter.Format(
        [
            new BundleItem("Create table", "  CREATE TABLE A (Id INT);\n"),
            new BundleItem("Seed", "INSERT INTO A VALUES (1);")
        ]);

        const string expected =
            "------------------------\n1. Create table - Start\n------------------------\n\n" +
            "CREATE TABLE A (Id INT);\n\n" +
            "------------------------\nCreate table - End\n------------------------" +
            "\n\n\n" +
            "------------------------\n2. Seed - Start\n------------------------\n\n" +
            "INSERT INTO A VALUES (1);\n\n" +
            "------------------------\nSeed - End\n------------------------";
        Assert.Equal(expected, bundle);
    }

    [Fact]
    public void Uses_a_placeholder_for_blank_names()
    {
        var bundle = ScriptBundleFormatter.Format([new BundleItem(" ", "SELECT 1;")]);

        Assert.Contains("1. Untitled Script - Start", bundle);
    }

    [Fact]
    public void Returns_empty_text_when_there_are_no_scripts()
    {
        Assert.Equal(string.Empty, ScriptBundleFormatter.Format([]));
    }
}
