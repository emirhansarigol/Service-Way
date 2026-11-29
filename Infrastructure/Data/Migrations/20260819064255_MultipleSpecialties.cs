using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class MultipleSpecialties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SpecialtyCategoryId",
                table: "AspNetUsers");

            migrationBuilder.CreateTable(
                name: "MechanicSpecialties",
                columns: table => new
                {
                    MechanicsId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    SpecialtiesId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MechanicSpecialties", x => new { x.MechanicsId, x.SpecialtiesId });
                    table.ForeignKey(
                        name: "FK_MechanicSpecialties_AspNetUsers_MechanicsId",
                        column: x => x.MechanicsId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MechanicSpecialties_Categories_SpecialtiesId",
                        column: x => x.SpecialtiesId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MechanicSpecialties_SpecialtiesId",
                table: "MechanicSpecialties",
                column: "SpecialtiesId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MechanicSpecialties");

            migrationBuilder.AddColumn<int>(
                name: "SpecialtyCategoryId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);
        }
    }
}
