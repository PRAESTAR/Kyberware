using FluentAssertions;
using Kyberware.Domain.Localization;
using Kyberware.Domain.System;
using Kyberware.Infrastructure.Persistence.Sql;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Kyberware.IntegrationTests.Persistence;

/// <summary>
/// Overuje úvodnú MS SQL schému a seed (init databázy) bez pripojenia k DB — inšpekciou EF modelu.
/// Kľúčové invarianty: verzia systému, default jazyk (sk), GA4 vypnuté (privacy by default).
/// </summary>
public sealed class InitialSchemaTests
{
    private static KyberwareDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<KyberwareDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=Kyberware;Trusted_Connection=True;")
            .Options;
        return new KyberwareDbContext(options);
    }

    private static IReadOnlyList<IDictionary<string, object?>> SeedOf<T>(KyberwareDbContext ctx)
        => ctx.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(T))!.GetSeedData().ToList();

    [Fact]
    public void Model_obsahuje_vsetky_systemove_tabulky()
    {
        using var ctx = CreateContext();

        var tables = ctx.GetService<IDesignTimeModel>().Model.GetEntityTypes().Select(e => e.GetTableName()).ToList();

        tables.Should().Contain(["SystemInfo", "Settings", "Languages", "LocalizedTexts", "Users"]);
    }

    [Fact]
    public void SystemInfo_seed_drzi_verziu_systemu()
    {
        using var ctx = CreateContext();

        var seed = SeedOf<SystemInfo>(ctx).Single();

        seed["Id"].Should().Be(1);
        seed["AppVersion"].Should().Be("1.0.0");
        seed["SchemaVersion"].Should().Be("3", "migrácia AddUserDisplayNameIndex zvýšila verziu schémy");
    }

    [Fact]
    public void Users_maju_index_na_DisplayName_pre_triedeny_vypis()
    {
        using var ctx = CreateContext();

        var indexes = ctx.GetService<IDesignTimeModel>().Model
            .FindEntityType(typeof(Kyberware.Domain.Identity.User))!
            .GetIndexes()
            .Select(i => string.Join("+", i.Properties.Select(p => p.Name)))
            .ToList();

        indexes.Should().Contain("DisplayName",
            "admin výpis triedi ORDER BY DisplayName — bez indexu by pri raste registrácií robil full sort (ADR-0008)");
        indexes.Should().Contain("EntraObjectId", "kotva identity musí ostať unikátne indexovaná");
    }

    [Fact]
    public void Languages_seed_ma_sk_default_a_en()
    {
        using var ctx = CreateContext();

        var seed = SeedOf<Language>(ctx);

        seed.Should().HaveCount(2);
        seed.Count(l => (bool)l["IsDefault"]!).Should().Be(1, "musí byť práve jeden default jazyk");
        seed.Single(l => (bool)l["IsDefault"]!)["Code"].Should().Be("sk");
        seed.Select(l => l["Code"]).Should().BeEquivalentTo(["sk", "en"]);
    }

    [Fact]
    public void Settings_seed_obsahuje_GA4_vypnute_a_meno_databazy()
    {
        using var ctx = CreateContext();

        var seed = SeedOf<Setting>(ctx).ToDictionary(s => (string)s["Key"]!, s => (string?)s["Value"]);

        seed["Application:Name"].Should().Be("Kyberware");
        seed["Localization:DefaultLanguage"].Should().Be("sk");
        seed["Analytics:Ga4:Enabled"].Should().Be("false", "GA4 je default vypnuté (privacy by default)");
        seed["Analytics:Ga4:MeasurementId"].Should().BeEmpty();
    }

    [Fact]
    public void LocalizedTexts_seed_ma_App_Title_v_oboch_jazykoch()
    {
        using var ctx = CreateContext();

        var titles = SeedOf<LocalizedText>(ctx)
            .Where(t => (string)t["ResourceKey"]! == "App.Title")
            .Select(t => t["LanguageCode"]);

        titles.Should().BeEquivalentTo(["sk", "en"]);
    }
}
