using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Learning.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLessonOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_lessons_course_slug",
                table: "lessons");

            migrationBuilder.AddColumn<int>(
                name: "order",
                table: "lessons",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE lessons AS lesson
                SET "order" = numbered.position
                FROM (
                    SELECT id, (ROW_NUMBER() OVER (PARTITION BY course_slug ORDER BY published_at, slug) - 1) AS position
                    FROM lessons
                ) AS numbered
                WHERE lesson.id = numbered.id
                """);

            migrationBuilder.AlterColumn<int>(
                name: "order",
                table: "lessons",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_lessons_course_slug_order",
                table: "lessons",
                columns: new[] { "course_slug", "order" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_lessons_course_slug_order",
                table: "lessons");

            migrationBuilder.DropColumn(
                name: "order",
                table: "lessons");

            migrationBuilder.CreateIndex(
                name: "ix_lessons_course_slug",
                table: "lessons",
                column: "course_slug");
        }
    }
}