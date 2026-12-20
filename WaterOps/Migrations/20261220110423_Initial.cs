using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WaterOps.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Adopt the legacy EnsureCreated schema without replacing existing rows.
            migrationBuilder.Sql("""
CREATE TABLE IF NOT EXISTS "Equipment" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Equipment" PRIMARY KEY AUTOINCREMENT,
    "Code" TEXT NOT NULL,
    "Name" TEXT NOT NULL,
    "Type" TEXT NOT NULL,
    "Location" TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS "Incidents" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Incidents" PRIMARY KEY AUTOINCREMENT,
    "EquipmentId" INTEGER NOT NULL,
    "Title" TEXT NOT NULL,
    "Description" TEXT NOT NULL,
    "Priority" INTEGER NOT NULL,
    "Status" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "ResolvedAt" TEXT NULL,
    CONSTRAINT "FK_Incidents_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES "Equipment" ("Id") ON DELETE CASCADE
);
CREATE TABLE IF NOT EXISTS "IncidentStatusChange" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_IncidentStatusChange" PRIMARY KEY AUTOINCREMENT,
    "IncidentId" INTEGER NOT NULL,
    "From" INTEGER NOT NULL,
    "To" INTEGER NOT NULL,
    "ChangedAt" TEXT NOT NULL,
    "Note" TEXT NULL,
    CONSTRAINT "FK_IncidentStatusChange_Incidents_IncidentId" FOREIGN KEY ("IncidentId") REFERENCES "Incidents" ("Id") ON DELETE CASCADE
);
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Equipment_Code" ON "Equipment" ("Code");
CREATE INDEX IF NOT EXISTS "IX_Incidents_EquipmentId" ON "Incidents" ("EquipmentId");
CREATE INDEX IF NOT EXISTS "IX_IncidentStatusChange_IncidentId" ON "IncidentStatusChange" ("IncidentId");
INSERT OR IGNORE INTO Equipment(Id, Code, Name, Type, Location) VALUES
(1,'P-003','پمپ شمارهٔ ۳','پمپ','ایستگاه شمالی'),
(2,'V-012','شیر قطع جریان','شیر','مخزن غربی'),
(3,'M-007','کنتور ورودی','کنتور','ایستگاه جنوبی');
""");
        }
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IncidentStatusChange");

            migrationBuilder.DropTable(
                name: "Incidents");

            migrationBuilder.DropTable(
                name: "Equipment");
        }
    }
}
