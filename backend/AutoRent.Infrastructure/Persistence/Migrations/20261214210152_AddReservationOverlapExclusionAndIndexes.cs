using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoRent.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationOverlapExclusionAndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_CarModelId",
                table: "Reviews");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.Sql("""
                ALTER TABLE "Reservations"
                ADD CONSTRAINT "EX_Reservations_NoOverlap"
                EXCLUDE USING gist (
                    "CarId" WITH =,
                    tstzrange("StartDate", "EndDate", '[)') WITH &&
                )
                WHERE ("Status" IN ('PendingPayment', 'Confirmed', 'Active'));
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_CarModelId_IsHidden",
                table: "Reviews",
                columns: new[] { "CarModelId", "IsHidden" });

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_ExpiresAt_PendingPayment",
                table: "Reservations",
                column: "ExpiresAt",
                filter: "\"Status\" = 'PendingPayment'");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_PaymentStatus_CreatedAt",
                table: "Orders",
                columns: new[] { "PaymentStatus", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_CarModelImages_CarModelId_Primary",
                table: "CarModelImages",
                column: "CarModelId",
                unique: true,
                filter: "\"IsPrimary\" = true");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_CarModelId_IsHidden",
                table: "Reviews");

            migrationBuilder.DropIndex(
                name: "IX_Reservations_ExpiresAt_PendingPayment",
                table: "Reservations");

            migrationBuilder.DropIndex(
                name: "IX_Orders_PaymentStatus_CreatedAt",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "UX_CarModelImages_CarModelId_Primary",
                table: "CarModelImages");

            migrationBuilder.Sql("""
                ALTER TABLE "Reservations"
                DROP CONSTRAINT IF EXISTS "EX_Reservations_NoOverlap";
                """);

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_CarModelId",
                table: "Reviews",
                column: "CarModelId");
        }
    }
}
