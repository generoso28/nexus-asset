using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace NexusAsset.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPgVectorAndChunks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmbeddingData",
                table: "DocumentChunks");

            migrationBuilder.RenameColumn(
                name: "PaginaOrigem",
                table: "DocumentChunks",
                newName: "PageNumber");

            migrationBuilder.RenameColumn(
                name: "ConteudoTexto",
                table: "DocumentChunks",
                newName: "Content");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.AddColumn<Vector>(
                name: "Embedding",
                table: "DocumentChunks",
                type: "vector(384)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Embedding",
                table: "DocumentChunks");

            migrationBuilder.RenameColumn(
                name: "PageNumber",
                table: "DocumentChunks",
                newName: "PaginaOrigem");

            migrationBuilder.RenameColumn(
                name: "Content",
                table: "DocumentChunks",
                newName: "ConteudoTexto");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.AddColumn<string>(
                name: "EmbeddingData",
                table: "DocumentChunks",
                type: "text",
                nullable: true);
        }
    }
}
