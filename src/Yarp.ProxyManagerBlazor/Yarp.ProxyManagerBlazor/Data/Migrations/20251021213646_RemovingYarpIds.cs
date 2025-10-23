using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Yarp.ProxyManagerBlazor.Migrations
{
    /// <inheritdoc />
    public partial class RemovingYarpIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "YarpCluster",
                columns: table => new
                {
                    ClusterId = table.Column<string>(type: "TEXT", nullable: false),
                    JsonConfig = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YarpCluster", x => x.ClusterId);
                });

            migrationBuilder.CreateTable(
                name: "YarpRoute",
                columns: table => new
                {
                    RouteId = table.Column<string>(type: "TEXT", nullable: false),
                    JsonConfig = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YarpRoute", x => x.RouteId);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "YarpCluster");

            migrationBuilder.DropTable(
                name: "YarpRoute");
        }
    }
}
