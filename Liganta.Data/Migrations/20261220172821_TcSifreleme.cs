using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liganta.Data.Migrations
{
    public partial class TcSifreleme : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_hastalar_tc_kimlik_no",
                schema: "cari",
                table: "hastalar");

            migrationBuilder.DropCheckConstraint(
                name: "ck_hastalar_tc_kimlik_no_bicimi",
                schema: "cari",
                table: "hastalar");

            migrationBuilder.DropColumn(
                name: "tc_kimlik_no",
                schema: "cari",
                table: "hastalar");

            migrationBuilder.AddColumn<string>(
                name: "tc_ozeti",
                schema: "cari",
                table: "hastalar",
                type: "character(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tc_sifreli",
                schema: "cari",
                table: "hastalar",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_hastalar_tc_ozeti",
                schema: "cari",
                table: "hastalar",
                column: "tc_ozeti",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_hastalar_tc_ozeti_bicimi",
                schema: "cari",
                table: "hastalar",
                sql: "(tc_ozeti IS NULL AND tc_sifreli IS NULL) OR (tc_ozeti ~ '^[0-9a-f]{64}$' AND tc_sifreli IS NOT NULL)");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_hastalar_tc_ozeti",
                schema: "cari",
                table: "hastalar");

            migrationBuilder.DropCheckConstraint(
                name: "ck_hastalar_tc_ozeti_bicimi",
                schema: "cari",
                table: "hastalar");

            migrationBuilder.DropColumn(
                name: "tc_ozeti",
                schema: "cari",
                table: "hastalar");

            migrationBuilder.DropColumn(
                name: "tc_sifreli",
                schema: "cari",
                table: "hastalar");

            migrationBuilder.AddColumn<string>(
                name: "tc_kimlik_no",
                schema: "cari",
                table: "hastalar",
                type: "character(11)",
                fixedLength: true,
                maxLength: 11,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_hastalar_tc_kimlik_no",
                schema: "cari",
                table: "hastalar",
                column: "tc_kimlik_no",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_hastalar_tc_kimlik_no_bicimi",
                schema: "cari",
                table: "hastalar",
                sql: "tc_kimlik_no ~ '^[1-9][0-9]{10}$'");
        }
    }
}
