using Cv.Application;
using Cv.Application.ReadModels;

using Dapper;

using Npgsql;

namespace Cv.Infrastructure.Read
{
    public sealed class DapperCvQueries(NpgsqlDataSource dataSource) : ICvQueries
    {
        private const string SectionSql =
            """
            SELECT id AS "Id",
                   payload::text AS "Payload",
                   version AS "Version",
                   hidden AS "Hidden"
            FROM section_document
            WHERE kind = @kind AND removed = false AND (@includeHidden OR hidden = false)
            ORDER BY id;
            """;

        private const string ProfileSql =
            """
            SELECT id AS "Id",
                   payload::text AS "Payload",
                   version AS "Version",
                   hidden AS "Hidden"
            FROM section_document
            WHERE kind = @kind AND removed = false AND (@includeHidden OR hidden = false)
            ORDER BY id
            LIMIT 1;
            """;

        private const string SkillSql =
            """
            SELECT s.id AS "Id",
                   s.payload::text AS "Payload",
                   s.version AS "Version",
                   s.hidden AS "Hidden",
                   c.slug AS "CopySlug",
                   c.name_pl AS "NamePl",
                   c.name_en AS "NameEn",
                   c.deleted AS "Deleted"
            FROM section_document s
            LEFT JOIN technology_copy c ON c.slug = s.payload->>'technologySlug'
            WHERE s.kind = @kind AND s.removed = false AND (@includeHidden OR s.hidden = false)
            ORDER BY s.id;
            """;

        public async Task<PublicCv> ReadPublicAsync(CancellationToken cancellationToken)
        {
            PageRows rows = await LoadAsync(false, cancellationToken);
            return new PublicCv(
                PublicProfileOf(rows.Profile),
                Texts(rows.Positions, PublicText),
                Projects(rows.Projects, PublicProjectOf),
                Texts(rows.Educations, PublicText),
                Texts(rows.Activities, PublicText),
                Texts(rows.Languages, PublicText),
                Skills(rows.Skills, PublicSkillOf));
        }

        public async Task<ManagedCv> ReadManagedAsync(CancellationToken cancellationToken)
        {
            PageRows rows = await LoadAsync(true, cancellationToken);
            return new ManagedCv(
                ManagedProfileOf(rows.Profile),
                Texts(rows.Positions, ManagedText),
                Projects(rows.Projects, ManagedProjectOf),
                Texts(rows.Educations, ManagedText),
                Texts(rows.Activities, ManagedText),
                Texts(rows.Languages, ManagedText),
                Skills(rows.Skills, ManagedSkillOf));
        }

        private async Task<PageRows> LoadAsync(bool includeHidden, CancellationToken cancellationToken)
        {
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            DocumentRow? profile = await OneAsync(connection, SectionKinds.Profile, includeHidden, cancellationToken);
            IReadOnlyList<DocumentRow> positions = await ManyAsync(connection, SectionKinds.Position, includeHidden, cancellationToken);
            IReadOnlyList<DocumentRow> projects = await ManyAsync(connection, SectionKinds.Project, includeHidden, cancellationToken);
            IReadOnlyList<DocumentRow> educations = await ManyAsync(connection, SectionKinds.Education, includeHidden, cancellationToken);
            IReadOnlyList<DocumentRow> activities = await ManyAsync(connection, SectionKinds.Activity, includeHidden, cancellationToken);
            IReadOnlyList<DocumentRow> languages = await ManyAsync(connection, SectionKinds.Language, includeHidden, cancellationToken);
            IReadOnlyList<SkillRow> skills = await SkillsAsync(connection, includeHidden, cancellationToken);
            return new PageRows(profile, positions, projects, educations, activities, languages, skills);
        }

        private static async Task<DocumentRow?> OneAsync(
            NpgsqlConnection connection,
            string kind,
            bool includeHidden,
            CancellationToken cancellationToken)
        {
            var definition = new CommandDefinition(ProfileSql, new { kind, includeHidden }, cancellationToken: cancellationToken);
            return await connection.QuerySingleOrDefaultAsync<DocumentRow>(definition);
        }

        private static async Task<IReadOnlyList<DocumentRow>> ManyAsync(
            NpgsqlConnection connection,
            string kind,
            bool includeHidden,
            CancellationToken cancellationToken)
        {
            var definition = new CommandDefinition(SectionSql, new { kind, includeHidden }, cancellationToken: cancellationToken);
            IEnumerable<DocumentRow> rows = await connection.QueryAsync<DocumentRow>(definition);
            return rows.ToArray();
        }

        private static async Task<IReadOnlyList<SkillRow>> SkillsAsync(
            NpgsqlConnection connection,
            bool includeHidden,
            CancellationToken cancellationToken)
        {
            var definition = new CommandDefinition(
                SkillSql,
                new { kind = SectionKinds.Skill, includeHidden },
                cancellationToken: cancellationToken);
            IEnumerable<SkillRow> rows = await connection.QueryAsync<SkillRow>(definition);
            return rows.ToArray();
        }

        private static List<TSection> Texts<TSection>(IReadOnlyList<DocumentRow> rows, Func<DocumentRow, TSection> map)
        {
            var sections = new List<TSection>(rows.Count);
            foreach (DocumentRow row in rows)
            {
                sections.Add(map(row));
            }

            return sections;
        }

        private static List<TProject> Projects<TProject>(IReadOnlyList<DocumentRow> rows, Func<DocumentRow, TProject> map)
        {
            var sections = new List<TProject>(rows.Count);
            foreach (DocumentRow row in rows)
            {
                sections.Add(map(row));
            }

            return sections;
        }

        private static List<TSkill> Skills<TSkill>(IReadOnlyList<SkillRow> rows, Func<SkillRow, TSkill> map)
        {
            var sections = new List<TSkill>(rows.Count);
            foreach (SkillRow row in rows)
            {
                sections.Add(map(row));
            }

            return sections;
        }

        private static PublicProfile? PublicProfileOf(DocumentRow? row)
        {
            if (row is null)
            {
                return null;
            }

            SectionBody body = SectionFold.Read(row.Payload);
            return new PublicProfile(row.Id, TextOf(body.HeadlinePl), TextOf(body.HeadlineEn), row.Version);
        }

        private static ManagedProfile? ManagedProfileOf(DocumentRow? row)
        {
            if (row is null)
            {
                return null;
            }

            SectionBody body = SectionFold.Read(row.Payload);
            return new ManagedProfile(row.Id, TextOf(body.HeadlinePl), TextOf(body.HeadlineEn), row.Version, row.Hidden);
        }

        private static PublicTextSection PublicText(DocumentRow row)
        {
            SectionBody body = SectionFold.Read(row.Payload);
            return new PublicTextSection(row.Id, TextOf(body.TextPl), TextOf(body.TextEn), row.Version);
        }

        private static ManagedTextSection ManagedText(DocumentRow row)
        {
            SectionBody body = SectionFold.Read(row.Payload);
            return new ManagedTextSection(row.Id, TextOf(body.TextPl), TextOf(body.TextEn), row.Version, row.Hidden);
        }

        private static PublicProject PublicProjectOf(DocumentRow row)
        {
            SectionBody body = SectionFold.Read(row.Payload);
            return new PublicProject(row.Id, TextOf(body.TextPl), TextOf(body.TextEn), Slugs(body.TechnologySlugs), row.Version);
        }

        private static ManagedProject ManagedProjectOf(DocumentRow row)
        {
            SectionBody body = SectionFold.Read(row.Payload);
            return new ManagedProject(row.Id, TextOf(body.TextPl), TextOf(body.TextEn), Slugs(body.TechnologySlugs), row.Version, row.Hidden);
        }

        private static PublicSkill PublicSkillOf(SkillRow row)
        {
            SectionBody body = SectionFold.Read(row.Payload);
            return new PublicSkill(
                row.Id,
                TextOf(body.TechnologySlug),
                TextOf(body.Level),
                Name(row.CopySlug, row.NamePl),
                Name(row.CopySlug, row.NameEn),
                Missing(row),
                row.Version);
        }

        private static ManagedSkill ManagedSkillOf(SkillRow row)
        {
            SectionBody body = SectionFold.Read(row.Payload);
            return new ManagedSkill(
                row.Id,
                TextOf(body.TechnologySlug),
                TextOf(body.Level),
                Name(row.CopySlug, row.NamePl),
                Name(row.CopySlug, row.NameEn),
                Missing(row),
                row.Version,
                row.Hidden);
        }

        private static bool Missing(SkillRow row)
        {
            return row.CopySlug is null || row.Deleted == true;
        }

        private static string Name(string? copySlug, string? name)
        {
            if (copySlug is null)
            {
                return "";
            }

            return TextOf(name);
        }

        private static string TextOf(string? value)
        {
            if (value is null)
            {
                return "";
            }

            return value;
        }

        private static string[] Slugs(string[]? values)
        {
            if (values is null)
            {
                return [];
            }

            return values;
        }

        private sealed record PageRows(
            DocumentRow? Profile,
            IReadOnlyList<DocumentRow> Positions,
            IReadOnlyList<DocumentRow> Projects,
            IReadOnlyList<DocumentRow> Educations,
            IReadOnlyList<DocumentRow> Activities,
            IReadOnlyList<DocumentRow> Languages,
            IReadOnlyList<SkillRow> Skills);

        private sealed record DocumentRow(Guid Id, string Payload, int Version, bool Hidden);

        private sealed record SkillRow(
            Guid Id,
            string Payload,
            int Version,
            bool Hidden,
            string? CopySlug,
            string? NamePl,
            string? NameEn,
            bool? Deleted);
    }
}