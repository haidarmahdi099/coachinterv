using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoachInterv.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVoiceEventIdToMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "VoiceEventId",
                table: "InterviewMessages",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VoiceEventId",
                table: "DiscoveryMessages",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_InterviewMessages_InterviewSessionId_VoiceEventId",
                table: "InterviewMessages",
                columns: new[] { "InterviewSessionId", "VoiceEventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DiscoveryMessages_DiscoverySessionId_VoiceEventId",
                table: "DiscoveryMessages",
                columns: new[] { "DiscoverySessionId", "VoiceEventId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_InterviewMessages_InterviewSessionId_VoiceEventId",
                table: "InterviewMessages");

            migrationBuilder.DropIndex(
                name: "IX_DiscoveryMessages_DiscoverySessionId_VoiceEventId",
                table: "DiscoveryMessages");

            migrationBuilder.DropColumn(
                name: "VoiceEventId",
                table: "InterviewMessages");

            migrationBuilder.DropColumn(
                name: "VoiceEventId",
                table: "DiscoveryMessages");
        }
    }
}
