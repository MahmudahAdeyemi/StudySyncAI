using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudySyncAI.Migrations
{
    /// <inheritdoc />
    public partial class AddQuizAnswers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AnswersJson",
                table: "QuizSessions",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AnswersJson",
                table: "QuizSessions");
        }
    }
}
