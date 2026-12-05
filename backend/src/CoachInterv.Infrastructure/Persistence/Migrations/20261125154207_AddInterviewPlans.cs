using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoachInterv.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInterviewPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InterviewPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TargetRole = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ExperienceLevel = table.Column<int>(type: "integer", nullable: false),
                    Overview = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    EstimatedDurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterviewPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InterviewPlans_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InterviewPlanTopics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InterviewPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Objective = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    ExpectedProficiencyLevel = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterviewPlanTopics", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InterviewPlanTopics_InterviewPlans_InterviewPlanId",
                        column: x => x.InterviewPlanId,
                        principalTable: "InterviewPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InterviewPlans_CandidateProfileId",
                table: "InterviewPlans",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_InterviewPlanTopics_InterviewPlanId_Sequence",
                table: "InterviewPlanTopics",
                columns: new[] { "InterviewPlanId", "Sequence" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InterviewPlanTopics");

            migrationBuilder.DropTable(
                name: "InterviewPlans");
        }
    }
}
