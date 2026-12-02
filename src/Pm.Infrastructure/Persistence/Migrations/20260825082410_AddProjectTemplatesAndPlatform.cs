using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectTemplatesAndPlatform : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalId",
                table: "tasks",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ErpMetadataJson",
                table: "projects",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalId",
                table: "projects",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "project_templates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_templates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "webhook_subscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Url = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Secret = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    EventsJson = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_webhook_subscriptions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "project_template_nodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentNodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Purpose = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    DoneCriteria = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    DefaultDepartmentCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_template_nodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_project_template_nodes_project_template_nodes_ParentNodeId",
                        column: x => x.ParentNodeId,
                        principalTable: "project_template_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_project_template_nodes_project_templates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "project_templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tasks_ExternalId",
                table: "tasks",
                column: "ExternalId");

            migrationBuilder.CreateIndex(
                name: "IX_projects_ExternalId",
                table: "projects",
                column: "ExternalId");

            migrationBuilder.CreateIndex(
                name: "IX_project_template_nodes_ParentNodeId",
                table: "project_template_nodes",
                column: "ParentNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_project_template_nodes_TemplateId_SortOrder",
                table: "project_template_nodes",
                columns: new[] { "TemplateId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_project_templates_Code",
                table: "project_templates",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "project_template_nodes");

            migrationBuilder.DropTable(
                name: "webhook_subscriptions");

            migrationBuilder.DropTable(
                name: "project_templates");

            migrationBuilder.DropIndex(
                name: "IX_tasks_ExternalId",
                table: "tasks");

            migrationBuilder.DropIndex(
                name: "IX_projects_ExternalId",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "ExternalId",
                table: "tasks");

            migrationBuilder.DropColumn(
                name: "ErpMetadataJson",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "ExternalId",
                table: "projects");
        }
    }
}
