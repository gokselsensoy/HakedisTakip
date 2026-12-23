using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modules.Takeoff.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "takeoff");

            migrationBuilder.CreateTable(
                name: "IfcModels",
                schema: "takeoff",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IfcModels", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MappingRules",
                schema: "takeoff",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IfcClass = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PredefinedType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    MaterialContains = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ConcreteClass = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    TypeName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    PozCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Basis = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Factor = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MappingRules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OutboxMessages",
                schema: "takeoff",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Payload = table.Column<string>(type: "jsonb", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NextAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    LastError = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ModelRevisions",
                schema: "takeoff",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ModelId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Label = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    StorageKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Error = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    ReadingStartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IfcSchema = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ElementCount = table.Column<int>(type: "integer", nullable: false),
                    GeometryStatus = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    GeometryError = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Readiness = table.Column<string>(type: "jsonb", nullable: true),
                    Approval = table.Column<string>(type: "jsonb", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModelRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ModelRevisions_IfcModels_ModelId",
                        column: x => x.ModelId,
                        principalSchema: "takeoff",
                        principalTable: "IfcModels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MatchDecisions",
                schema: "takeoff",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BaseRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    BaseGlobalId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TargetGlobalId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IsSame = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchDecisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MatchDecisions_ModelRevisions_BaseRevisionId",
                        column: x => x.BaseRevisionId,
                        principalSchema: "takeoff",
                        principalTable: "ModelRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MatchDecisions_ModelRevisions_TargetRevisionId",
                        column: x => x.TargetRevisionId,
                        principalSchema: "takeoff",
                        principalTable: "ModelRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ModelElements",
                schema: "takeoff",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    GlobalId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IfcClass = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PredefinedType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TypeName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Storey = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    StoreyElevation = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true),
                    Materials = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ConcreteClass = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ClassificationCode = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Quantities = table.Column<string>(type: "jsonb", nullable: false),
                    Geometry = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModelElements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ModelElements_ModelRevisions_RevisionId",
                        column: x => x.RevisionId,
                        principalSchema: "takeoff",
                        principalTable: "ModelRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IfcModels_TenantId",
                schema: "takeoff",
                table: "IfcModels",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_IfcModels_TenantId_ProjectId_Name",
                schema: "takeoff",
                table: "IfcModels",
                columns: new[] { "TenantId", "ProjectId", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_MappingRules_TenantId",
                schema: "takeoff",
                table: "MappingRules",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MatchDecisions_BaseRevisionId_TargetRevisionId_BaseGlobalId~",
                schema: "takeoff",
                table: "MatchDecisions",
                columns: new[] { "BaseRevisionId", "TargetRevisionId", "BaseGlobalId", "TargetGlobalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MatchDecisions_TargetRevisionId",
                schema: "takeoff",
                table: "MatchDecisions",
                column: "TargetRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_MatchDecisions_TenantId",
                schema: "takeoff",
                table: "MatchDecisions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ModelElements_RevisionId_GlobalId",
                schema: "takeoff",
                table: "ModelElements",
                columns: new[] { "RevisionId", "GlobalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ModelRevisions_CreatedAt",
                schema: "takeoff",
                table: "ModelRevisions",
                column: "CreatedAt",
                filter: "\"Status\" IN ('Queued', 'Reading')");

            migrationBuilder.CreateIndex(
                name: "IX_ModelRevisions_ModelId_Number",
                schema: "takeoff",
                table: "ModelRevisions",
                columns: new[] { "ModelId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ModelRevisions_TenantId",
                schema: "takeoff",
                table: "ModelRevisions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_OccurredAt",
                schema: "takeoff",
                table: "OutboxMessages",
                column: "OccurredAt",
                filter: "\"ProcessedAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MappingRules",
                schema: "takeoff");

            migrationBuilder.DropTable(
                name: "MatchDecisions",
                schema: "takeoff");

            migrationBuilder.DropTable(
                name: "ModelElements",
                schema: "takeoff");

            migrationBuilder.DropTable(
                name: "OutboxMessages",
                schema: "takeoff");

            migrationBuilder.DropTable(
                name: "ModelRevisions",
                schema: "takeoff");

            migrationBuilder.DropTable(
                name: "IfcModels",
                schema: "takeoff");
        }
    }
}
