using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddArtVoiceChatFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ArtVoiceChannelId",
                table: "RepairRequests",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ArtVoiceGuestUserId",
                table: "RepairRequests",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ArtVoiceMechanicUserId",
                table: "RepairRequests",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ArtVoiceChannelId",
                table: "RepairRequests");

            migrationBuilder.DropColumn(
                name: "ArtVoiceGuestUserId",
                table: "RepairRequests");

            migrationBuilder.DropColumn(
                name: "ArtVoiceMechanicUserId",
                table: "RepairRequests");
        }
    }
}
