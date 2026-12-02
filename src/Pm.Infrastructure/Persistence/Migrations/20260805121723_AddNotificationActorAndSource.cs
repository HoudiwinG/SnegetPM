using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationActorAndSource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ActorDisplayName",
                table: "notifications",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ActorUserId",
                table: "notifications",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceKind",
                table: "notifications",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_notifications_ActorUserId",
                table: "notifications",
                column: "ActorUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_notifications_users_ActorUserId",
                table: "notifications",
                column: "ActorUserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_notifications_users_ActorUserId",
                table: "notifications");

            migrationBuilder.DropIndex(
                name: "IX_notifications_ActorUserId",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "ActorDisplayName",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "ActorUserId",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "SourceKind",
                table: "notifications");
        }
    }
}
