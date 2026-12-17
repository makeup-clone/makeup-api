using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SoftDeleteFilteredIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_tblProductVariants_ProductId_Sku",
                table: "tblProductVariants");

            migrationBuilder.DropIndex(
                name: "IX_tblFavorites_UserId_ProductId",
                table: "tblFavorites");

            migrationBuilder.DropIndex(
                name: "IX_tblCarts_UserId_ProductId",
                table: "tblCarts");

            migrationBuilder.CreateIndex(
                name: "IX_tblProductVariants_ProductId_Sku",
                table: "tblProductVariants",
                columns: new[] { "ProductId", "Sku" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_tblFavorites_UserId_ProductId",
                table: "tblFavorites",
                columns: new[] { "UserId", "ProductId" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_tblCarts_UserId_ProductId",
                table: "tblCarts",
                columns: new[] { "UserId", "ProductId" },
                unique: true,
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_tblProductVariants_ProductId_Sku",
                table: "tblProductVariants");

            migrationBuilder.DropIndex(
                name: "IX_tblFavorites_UserId_ProductId",
                table: "tblFavorites");

            migrationBuilder.DropIndex(
                name: "IX_tblCarts_UserId_ProductId",
                table: "tblCarts");

            migrationBuilder.CreateIndex(
                name: "IX_tblProductVariants_ProductId_Sku",
                table: "tblProductVariants",
                columns: new[] { "ProductId", "Sku" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tblFavorites_UserId_ProductId",
                table: "tblFavorites",
                columns: new[] { "UserId", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tblCarts_UserId_ProductId",
                table: "tblCarts",
                columns: new[] { "UserId", "ProductId" },
                unique: true);
        }
    }
}
