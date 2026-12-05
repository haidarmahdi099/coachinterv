using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoachInterv.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInterviewEvaluations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InterviewEvaluations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InterviewSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    OverallScore = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    OverallFeedback = table.Column<string>(type: "text", nullable: false),
                    Strengths = table.Column<string>(type: "jsonb", nullable: false),
                    AreasForImprovement = table.Column<string>(type: "jsonb", nullable: false),
                    Recommendations = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterviewEvaluations", x => x.Id);
                    table.CheckConstraint("CK_InterviewEvaluations_OverallScore", "\"OverallScore\" >= 0 AND \"OverallScore\" <= 100");
                    table.ForeignKey(
                        name: "FK_InterviewEvaluations_InterviewSessions_InterviewSessionId",
                        column: x => x.InterviewSessionId,
                        principalTable: "InterviewSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InterviewAnswerEvaluations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InterviewEvaluationId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestionMessageId = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidateMessageId = table.Column<Guid>(type: "uuid", nullable: false),
                    InterviewPlanTopicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Score = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    Feedback = table.Column<string>(type: "text", nullable: false),
                    Strengths = table.Column<string>(type: "jsonb", nullable: false),
                    MissingConcepts = table.Column<string>(type: "jsonb", nullable: false),
                    Recommendations = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterviewAnswerEvaluations", x => x.Id);
                    table.CheckConstraint("CK_InterviewAnswerEvaluations_Score", "\"Score\" >= 0 AND \"Score\" <= 100");
                    table.ForeignKey(
                        name: "FK_InterviewAnswerEvaluations_InterviewEvaluations_InterviewEv~",
                        column: x => x.InterviewEvaluationId,
                        principalTable: "InterviewEvaluations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InterviewAnswerEvaluations_InterviewMessages_CandidateMessa~",
                        column: x => x.CandidateMessageId,
                        principalTable: "InterviewMessages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InterviewAnswerEvaluations_InterviewMessages_QuestionMessag~",
                        column: x => x.QuestionMessageId,
                        principalTable: "InterviewMessages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InterviewAnswerEvaluations_InterviewPlanTopics_InterviewPla~",
                        column: x => x.InterviewPlanTopicId,
                        principalTable: "InterviewPlanTopics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InterviewTopicEvaluations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InterviewEvaluationId = table.Column<Guid>(type: "uuid", nullable: false),
                    InterviewPlanTopicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Score = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    Feedback = table.Column<string>(type: "text", nullable: false),
                    Strengths = table.Column<string>(type: "jsonb", nullable: false),
                    KnowledgeGaps = table.Column<string>(type: "jsonb", nullable: false),
                    Recommendations = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterviewTopicEvaluations", x => x.Id);
                    table.CheckConstraint("CK_InterviewTopicEvaluations_Score", "\"Score\" >= 0 AND \"Score\" <= 100");
                    table.ForeignKey(
                        name: "FK_InterviewTopicEvaluations_InterviewEvaluations_InterviewEva~",
                        column: x => x.InterviewEvaluationId,
                        principalTable: "InterviewEvaluations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InterviewTopicEvaluations_InterviewPlanTopics_InterviewPlan~",
                        column: x => x.InterviewPlanTopicId,
                        principalTable: "InterviewPlanTopics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InterviewAnswerEvaluations_CandidateMessageId",
                table: "InterviewAnswerEvaluations",
                column: "CandidateMessageId");

            migrationBuilder.CreateIndex(
                name: "IX_InterviewAnswerEvaluations_InterviewEvaluationId_CandidateM~",
                table: "InterviewAnswerEvaluations",
                columns: new[] { "InterviewEvaluationId", "CandidateMessageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InterviewAnswerEvaluations_InterviewPlanTopicId",
                table: "InterviewAnswerEvaluations",
                column: "InterviewPlanTopicId");

            migrationBuilder.CreateIndex(
                name: "IX_InterviewAnswerEvaluations_QuestionMessageId",
                table: "InterviewAnswerEvaluations",
                column: "QuestionMessageId");

            migrationBuilder.CreateIndex(
                name: "IX_InterviewEvaluations_InterviewSessionId",
                table: "InterviewEvaluations",
                column: "InterviewSessionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InterviewTopicEvaluations_InterviewEvaluationId_InterviewPl~",
                table: "InterviewTopicEvaluations",
                columns: new[] { "InterviewEvaluationId", "InterviewPlanTopicId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InterviewTopicEvaluations_InterviewPlanTopicId",
                table: "InterviewTopicEvaluations",
                column: "InterviewPlanTopicId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InterviewAnswerEvaluations");

            migrationBuilder.DropTable(
                name: "InterviewTopicEvaluations");

            migrationBuilder.DropTable(
                name: "InterviewEvaluations");
        }
    }
}
