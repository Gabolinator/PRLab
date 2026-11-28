using Microsoft.EntityFrameworkCore.Migrations;

namespace PRLab.Infrastructure.DB.Migrations;

public partial class AddMovementLoadTargetTypes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int[]>(
            name: "AllowedLoadTargetTypes",
            schema: "public",
            table: "Movement",
            type: "integer[]",
            nullable: false,
            defaultValue: Array.Empty<int>());

        // Built-in movements from a full reseed can have generated IDs.
        migrationBuilder.Sql(
            """
            UPDATE public."Movement" AS movement
            SET "AllowedLoadTargetTypes" = catalog.types
            FROM (VALUES
                ('6a1dddfa-2b8a-4492-9113-90edc6357003'::uuid, 'squat', ARRAY[2, 3, 4]),
                ('868f2020-a893-412a-b925-4d22b67e6bfc'::uuid, 'benchpress', ARRAY[3]),
                ('9b03fdfd-4b9b-446d-a133-71a703199740'::uuid, 'standingbentoverhamstringstretch', ARRAY[2, 3]),
                ('05aea9c9-b802-4680-86ad-6f00b5d95e36'::uuid, 'couchstretch', ARRAY[2]),
                ('486661cf-963a-4b86-8a55-517f47ec2169'::uuid, 'backsquat', ARRAY[3]),
                ('d2268e1a-b5e0-40c4-a70c-c290c7f9fb7c'::uuid, 'barbellbenchpress', ARRAY[3]),
                ('c5c039a1-2f0e-4d71-94fa-eda8b4211406'::uuid, 'doubledumbbellhangpowerclean', ARRAY[3]),
                ('052d6c02-a05d-4893-bb85-58f6f2ae54b5'::uuid, 'dumbbellshoulderpress', ARRAY[3]),
                ('933351fd-2dca-47ce-b8c4-c4d15744c6e8'::uuid, 'alternatingdumbbelldevilpress', ARRAY[3]),
                ('7527b0c9-3fb8-4d6b-a221-af33d9edc3ad'::uuid, 'dumbbelldeadlift', ARRAY[3]),
                ('4316dd12-67a5-4969-b8fe-78c1eeafa41f'::uuid, 'deadlift', ARRAY[3]),
                ('377eee1c-9cdf-44e5-adbd-4ede91d68ca1'::uuid, 'gobletsquat', ARRAY[3]),
                ('9faf5886-ada7-420a-8087-7ab740b89585'::uuid, 'frontracklunge', ARRAY[3]),
                ('e8ac3d51-028f-48b8-8296-0f20611380d3'::uuid, 'deeplateralboxstepup', ARRAY[2, 3]),
                ('919a29c7-53fe-441e-985f-6cda54e8cb33'::uuid, 'overheadsquat', ARRAY[3]),
                ('bbb4e80a-8908-4a6f-af2c-759bbd8d3e4e'::uuid, 'powerclean', ARRAY[3]),
                ('54edc0d0-cf57-4509-a1a4-58ca107e06d4'::uuid, 'powersnatch', ARRAY[3]),
                ('31eaae56-1179-4c03-9f6b-3be12cdbbf83'::uuid, 'sandbagcarry', ARRAY[3])
            ) AS catalog(id, name_key, types)
            WHERE movement."Id" = catalog.id
               OR (movement."DataOrigin" = 'BuiltIn' AND movement."NameKey" = catalog.name_key);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(
            name: "AllowedLoadTargetTypes",
            schema: "public",
            table: "Movement");
}
