using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Who.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompletedEntities",
                columns: table => new
                {
                    ExternalId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    InCompleteParentsCount = table.Column<int>(type: "int", nullable: false),
                    DescendantsCount = table.Column<int>(type: "int", nullable: false),
                    Stage = table.Column<int>(type: "int", nullable: false),
                    ReleaseId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompletedEntities", x => x.ExternalId);
                });

            migrationBuilder.CreateTable(
                name: "FoundationEntities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExternalId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    FullySpecifiedName = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Definition = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LongDefinition = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FoundationEntities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Exclusion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FoundationEntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    FoundationReferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FoundationReferenceExternalId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Deprecated = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Exclusion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Exclusion_FoundationEntities_FoundationEntityId",
                        column: x => x.FoundationEntityId,
                        principalTable: "FoundationEntities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Exclusion_FoundationEntities_FoundationReferenceId",
                        column: x => x.FoundationReferenceId,
                        principalTable: "FoundationEntities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Inclusion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FoundationEntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Deprecated = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inclusion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Inclusion_FoundationEntities_FoundationEntityId",
                        column: x => x.FoundationEntityId,
                        principalTable: "FoundationEntities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MasterData_FoundationEntityHierarchy",
                columns: table => new
                {
                    ParentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChildId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MasterData_FoundationEntityHierarchy", x => new { x.ParentId, x.ChildId });
                    table.ForeignKey(
                        name: "FK_MasterData_FoundationEntityHierarchy_FoundationEntities_ChildId",
                        column: x => x.ChildId,
                        principalTable: "FoundationEntities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MasterData_FoundationEntityHierarchy_FoundationEntities_ParentId",
                        column: x => x.ParentId,
                        principalTable: "FoundationEntities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Synonym",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    FoundationEntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Deprecated = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Synonym", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Synonym_FoundationEntities_FoundationEntityId",
                        column: x => x.FoundationEntityId,
                        principalTable: "FoundationEntities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Exclusion_FoundationEntityId",
                table: "Exclusion",
                column: "FoundationEntityId");

            migrationBuilder.CreateIndex(
                name: "IX_Exclusion_FoundationReferenceId",
                table: "Exclusion",
                column: "FoundationReferenceId");

            migrationBuilder.CreateIndex(
                name: "IX_FoundationEntities_ExternalId",
                table: "FoundationEntities",
                column: "ExternalId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Inclusion_FoundationEntityId",
                table: "Inclusion",
                column: "FoundationEntityId");

            migrationBuilder.CreateIndex(
                name: "IX_MasterData_FoundationEntityHierarchy_ChildId",
                table: "MasterData_FoundationEntityHierarchy",
                column: "ChildId");

            migrationBuilder.CreateIndex(
                name: "IX_Synonym_FoundationEntityId",
                table: "Synonym",
                column: "FoundationEntityId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompletedEntities");

            migrationBuilder.DropTable(
                name: "Exclusion");

            migrationBuilder.DropTable(
                name: "Inclusion");

            migrationBuilder.DropTable(
                name: "MasterData_FoundationEntityHierarchy");

            migrationBuilder.DropTable(
                name: "Synonym");

            migrationBuilder.DropTable(
                name: "FoundationEntities");
        }
    }
}
