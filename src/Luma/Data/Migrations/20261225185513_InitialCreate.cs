using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Luma.Data.Migrations;

/// <inheritdoc />
public partial class _20261225185513_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "conversations",
            columns: table => new
            {
                id = table.Column<string>(type: "TEXT", nullable: false),
                subject = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                created_at = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_conversations", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "participants",
            columns: table => new
            {
                id = table.Column<string>(type: "TEXT", nullable: false),
                name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                address = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                model = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                kind = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_participants", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "messages",
            columns: table => new
            {
                id = table.Column<string>(type: "TEXT", nullable: false),
                conversation_id = table.Column<string>(type: "TEXT", nullable: false),
                sender_id = table.Column<string>(type: "TEXT", nullable: false),
                recipient_id = table.Column<string>(type: "TEXT", nullable: false),
                reply_to_id = table.Column<string>(type: "TEXT", nullable: true),
                status = table.Column<int>(type: "INTEGER", nullable: false),
                body = table.Column<string>(type: "TEXT", maxLength: 8192, nullable: false),
                created_at = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_messages", x => x.id);
                table.ForeignKey(
                    name: "FK_messages_conversations_conversation_id",
                    column: x => x.conversation_id,
                    principalTable: "conversations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_messages_messages_reply_to_id",
                    column: x => x.reply_to_id,
                    principalTable: "messages",
                    principalColumn: "id");
                table.ForeignKey(
                    name: "FK_messages_participants_recipient_id",
                    column: x => x.recipient_id,
                    principalTable: "participants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_messages_participants_sender_id",
                    column: x => x.sender_id,
                    principalTable: "participants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_messages_conversation_id",
            table: "messages",
            column: "conversation_id");

        migrationBuilder.CreateIndex(
            name: "IX_messages_recipient_id",
            table: "messages",
            column: "recipient_id");

        migrationBuilder.CreateIndex(
            name: "IX_messages_reply_to_id",
            table: "messages",
            column: "reply_to_id");

        migrationBuilder.CreateIndex(
            name: "IX_messages_sender_id",
            table: "messages",
            column: "sender_id");

        migrationBuilder.CreateIndex(
            name: "IX_participants_address",
            table: "participants",
            column: "address",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "messages");

        migrationBuilder.DropTable(
            name: "conversations");

        migrationBuilder.DropTable(
            name: "participants");
    }
}
