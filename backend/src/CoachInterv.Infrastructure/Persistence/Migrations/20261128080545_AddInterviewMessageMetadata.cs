using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoachInterv.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInterviewMessageMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Action",
                table: "InterviewMessages",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InterviewPlanTopicId",
                table: "InterviewMessages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReplyToMessageId",
                table: "InterviewMessages",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_InterviewMessages_InterviewPlanTopicId",
                table: "InterviewMessages",
                column: "InterviewPlanTopicId");

            migrationBuilder.CreateIndex(
                name: "IX_InterviewMessages_ReplyToMessageId",
                table: "InterviewMessages",
                column: "ReplyToMessageId");

            migrationBuilder.AddForeignKey(
                name: "FK_InterviewMessages_InterviewMessages_ReplyToMessageId",
                table: "InterviewMessages",
                column: "ReplyToMessageId",
                principalTable: "InterviewMessages",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_InterviewMessages_InterviewPlanTopics_InterviewPlanTopicId",
                table: "InterviewMessages",
                column: "InterviewPlanTopicId",
                principalTable: "InterviewPlanTopics",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InterviewMessages_InterviewMessages_ReplyToMessageId",
                table: "InterviewMessages");

            migrationBuilder.DropForeignKey(
                name: "FK_InterviewMessages_InterviewPlanTopics_InterviewPlanTopicId",
                table: "InterviewMessages");

            migrationBuilder.DropIndex(
                name: "IX_InterviewMessages_InterviewPlanTopicId",
                table: "InterviewMessages");

            migrationBuilder.DropIndex(
                name: "IX_InterviewMessages_ReplyToMessageId",
                table: "InterviewMessages");

            migrationBuilder.DropColumn(
                name: "Action",
                table: "InterviewMessages");

            migrationBuilder.DropColumn(
                name: "InterviewPlanTopicId",
                table: "InterviewMessages");

            migrationBuilder.DropColumn(
                name: "ReplyToMessageId",
                table: "InterviewMessages");
        }
    }
}
