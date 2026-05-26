using FluentMigrator;
using Nop.Data.Migrations;

namespace Nop.Plugin.Misc.RiderManagement.Data.Migrations;

/// <summary>
/// Adds rider-portal fields required by the customer-to-rider onboarding flow.
/// This migration is idempotent and safe for already-installed environments.
/// </summary>
[NopMigration("2026/05/25 00:00:00:0000003", "Nop.Plugin.Misc.RiderManagement - add rider portal fields", MigrationProcessType.NoMatter)]
public class AddRiderPortalFieldsMigration : Migration
{
    public override void Up()
    {
        if (!Schema.Table("RiderManagement_Rider").Column("RiderStatus").Exists())
        {
            Alter.Table("RiderManagement_Rider")
                .AddColumn("RiderStatus").AsString(50).NotNullable().WithDefaultValue("Offline");
        }

        if (!Schema.Table("RiderManagement_Rider").Column("Availability").Exists())
        {
            Alter.Table("RiderManagement_Rider")
                .AddColumn("Availability").AsBoolean().NotNullable().WithDefaultValue(true);
        }

        if (!Schema.Table("RiderManagement_Rider").Column("VehicleType").Exists())
        {
            Alter.Table("RiderManagement_Rider")
                .AddColumn("VehicleType").AsString(100).Nullable();
        }

        if (!Schema.Table("RiderManagement_Rider").Column("LicenseNumber").Exists())
        {
            Alter.Table("RiderManagement_Rider")
                .AddColumn("LicenseNumber").AsString(100).Nullable();
        }

        if (!Schema.Table("RiderManagement_Rider").Column("CurrentLocation").Exists())
        {
            Alter.Table("RiderManagement_Rider")
                .AddColumn("CurrentLocation").AsString(400).Nullable();
        }

        if (!Schema.Table("RiderManagement_Rider").Column("IsApproved").Exists())
        {
            Alter.Table("RiderManagement_Rider")
                .AddColumn("IsApproved").AsBoolean().NotNullable().WithDefaultValue(false);
        }

        if (!Schema.Table("RiderManagement_Rider").Column("CreatedAtUtc").Exists())
        {
            Alter.Table("RiderManagement_Rider")
                .AddColumn("CreatedAtUtc").AsDateTime2().NotNullable().WithDefault(SystemMethods.CurrentUTCDateTime);
        }

        if (!Schema.Table("RiderManagement_Rider").Column("UpdatedAtUtc").Exists())
        {
            Alter.Table("RiderManagement_Rider")
                .AddColumn("UpdatedAtUtc").AsDateTime2().NotNullable().WithDefault(SystemMethods.CurrentUTCDateTime);
        }
    }

    public override void Down()
    {
        if (Schema.Table("RiderManagement_Rider").Column("UpdatedAtUtc").Exists())
            Delete.Column("UpdatedAtUtc").FromTable("RiderManagement_Rider");

        if (Schema.Table("RiderManagement_Rider").Column("CreatedAtUtc").Exists())
            Delete.Column("CreatedAtUtc").FromTable("RiderManagement_Rider");

        if (Schema.Table("RiderManagement_Rider").Column("IsApproved").Exists())
            Delete.Column("IsApproved").FromTable("RiderManagement_Rider");

        if (Schema.Table("RiderManagement_Rider").Column("CurrentLocation").Exists())
            Delete.Column("CurrentLocation").FromTable("RiderManagement_Rider");

        if (Schema.Table("RiderManagement_Rider").Column("LicenseNumber").Exists())
            Delete.Column("LicenseNumber").FromTable("RiderManagement_Rider");

        if (Schema.Table("RiderManagement_Rider").Column("VehicleType").Exists())
            Delete.Column("VehicleType").FromTable("RiderManagement_Rider");

        if (Schema.Table("RiderManagement_Rider").Column("Availability").Exists())
            Delete.Column("Availability").FromTable("RiderManagement_Rider");

        if (Schema.Table("RiderManagement_Rider").Column("RiderStatus").Exists())
            Delete.Column("RiderStatus").FromTable("RiderManagement_Rider");
    }
}
