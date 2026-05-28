using FluentMigrator;
using Nop.Data;
using Nop.Data.Mapping;
using Nop.Data.Migrations;
using Nop.Plugin.Widgets.BannerManagement.Domain;

namespace Nop.Plugin.Widgets.BannerManagement.Data.Migrations;

[NopMigration("2026-05-27 10:00:00", "Widgets.BannerManagement 1.14. Add page and link type columns", MigrationProcessType.Update)]
public class BannerManagementPageAndLinkMigration : MigrationBase
{
    public override void Up()
    {
        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        var bannerTableName = NameCompatibilityManager.GetTableName(typeof(Banner));
        if (!Schema.Table(bannerTableName).Exists())
            return;

        if (!Schema.Table(bannerTableName).Column(nameof(Banner.PageName)).Exists())
        {
            Alter.Table(bannerTableName)
                .AddColumn(nameof(Banner.PageName)).AsInt32().NotNullable().SetExistingRowsTo((int)BannerPageName.Home);
        }

        if (!Schema.Table(bannerTableName).Column(nameof(Banner.LinkType)).Exists())
        {
            Alter.Table(bannerTableName)
                .AddColumn(nameof(Banner.LinkType)).AsInt32().NotNullable().SetExistingRowsTo((int)BannerLinkType.CustomUrl);
        }

        if (!Schema.Table(bannerTableName).Column(nameof(Banner.LinkEntityId)).Exists())
        {
            Alter.Table(bannerTableName)
                .AddColumn(nameof(Banner.LinkEntityId)).AsInt32().Nullable();
        }

        if (!Schema.Table(bannerTableName).Column(nameof(Banner.ProductId)).Exists())
        {
            Alter.Table(bannerTableName)
                .AddColumn(nameof(Banner.ProductId)).AsInt32().Nullable();
        }

    }

    public override void Down()
    {
    }
}
