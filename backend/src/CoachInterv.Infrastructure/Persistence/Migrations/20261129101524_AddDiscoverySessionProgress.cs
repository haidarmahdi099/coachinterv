using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoachInterv.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDiscoverySessionProgress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CompletedFields",
                table: "DiscoverySessions",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "MissingFields",
                table: "DiscoverySessions",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "NotApplicableFields",
                table: "DiscoverySessions",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompletedFields",
                table: "DiscoverySessions");

            migrationBuilder.DropColumn(
                name: "MissingFields",
                table: "DiscoverySessions");

            migrationBuilder.DropColumn(
                name: "NotApplicableFields",
                table: "DiscoverySessions");
        }
    }
}
