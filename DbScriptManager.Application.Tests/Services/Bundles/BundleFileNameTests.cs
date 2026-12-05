using DbScriptManager.Application.Services.Bundles;

namespace DbScriptManager.Application.Tests.Services.Bundles;

public class BundleFileNameTests
{
    [Fact]
    public void Joins_project_release_database_and_environment()
    {
        Assert.Equal("Shop R2.4 AuthDB PROD.sql", BundleFileName.Create("Shop", "R2.4", "AuthDB", "PROD"));
    }

    [Fact]
    public void Skips_missing_parts()
    {
        Assert.Equal("Shop R2.4 AuthDB.sql", BundleFileName.Create("Shop", "R2.4", "AuthDB", "  "));
    }

    [Fact]
    public void Replaces_characters_that_are_invalid_in_file_names()
    {
        Assert.Equal("Shop R2_4 Auth_DB.sql", BundleFileName.Create("Shop", "R2/4", "Auth:DB", null));
    }

    [Fact]
    public void Falls_back_to_a_default_name()
    {
        Assert.Equal("scripts.sql", BundleFileName.Create(null, "", " "));
    }
}
