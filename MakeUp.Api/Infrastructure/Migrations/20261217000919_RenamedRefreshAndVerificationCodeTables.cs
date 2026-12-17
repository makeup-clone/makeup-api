using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenamedRefreshAndVerificationCodeTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tbl_RefreshToken_AspNetUsers_UserId",
                table: "tbl_RefreshToken");

            migrationBuilder.DropPrimaryKey(
                name: "PK_tbl_VerificationCodes",
                table: "tbl_VerificationCodes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_tbl_RefreshToken",
                table: "tbl_RefreshToken");

            migrationBuilder.RenameTable(
                name: "tbl_VerificationCodes",
                newName: "tblVerificationCodes");

            migrationBuilder.RenameTable(
                name: "tbl_RefreshToken",
                newName: "tblRefreshToken");

            migrationBuilder.RenameIndex(
                name: "IX_tbl_VerificationCodes_UserId_Purpose",
                table: "tblVerificationCodes",
                newName: "IX_tblVerificationCodes_UserId_Purpose");

            migrationBuilder.RenameIndex(
                name: "IX_tbl_RefreshToken_UserId_ExpirationDate",
                table: "tblRefreshToken",
                newName: "IX_tblRefreshToken_UserId_ExpirationDate");

            migrationBuilder.RenameIndex(
                name: "IX_tbl_RefreshToken_Token",
                table: "tblRefreshToken",
                newName: "IX_tblRefreshToken_Token");

            migrationBuilder.AddPrimaryKey(
                name: "PK_tblVerificationCodes",
                table: "tblVerificationCodes",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_tblRefreshToken",
                table: "tblRefreshToken",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_tblRefreshToken_AspNetUsers_UserId",
                table: "tblRefreshToken",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tblRefreshToken_AspNetUsers_UserId",
                table: "tblRefreshToken");

            migrationBuilder.DropPrimaryKey(
                name: "PK_tblVerificationCodes",
                table: "tblVerificationCodes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_tblRefreshToken",
                table: "tblRefreshToken");

            migrationBuilder.RenameTable(
                name: "tblVerificationCodes",
                newName: "tbl_VerificationCodes");

            migrationBuilder.RenameTable(
                name: "tblRefreshToken",
                newName: "tbl_RefreshToken");

            migrationBuilder.RenameIndex(
                name: "IX_tblVerificationCodes_UserId_Purpose",
                table: "tbl_VerificationCodes",
                newName: "IX_tbl_VerificationCodes_UserId_Purpose");

            migrationBuilder.RenameIndex(
                name: "IX_tblRefreshToken_UserId_ExpirationDate",
                table: "tbl_RefreshToken",
                newName: "IX_tbl_RefreshToken_UserId_ExpirationDate");

            migrationBuilder.RenameIndex(
                name: "IX_tblRefreshToken_Token",
                table: "tbl_RefreshToken",
                newName: "IX_tbl_RefreshToken_Token");

            migrationBuilder.AddPrimaryKey(
                name: "PK_tbl_VerificationCodes",
                table: "tbl_VerificationCodes",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_tbl_RefreshToken",
                table: "tbl_RefreshToken",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_tbl_RefreshToken_AspNetUsers_UserId",
                table: "tbl_RefreshToken",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
