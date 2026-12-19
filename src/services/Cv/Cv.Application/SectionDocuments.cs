using Cv.Domain;

using JJDevHub.Shared.Kernel;

namespace Cv.Application
{
    public static class SectionDocuments
    {
        public static string Describe(AggregateRoot section)
        {
            switch (section)
            {
                case Profile profile:
                    return Pair(profile.Headline);
                case Position position:
                    return Pair(position.Text);
                case Project project:
                    return Pair(project.Text) + " " + Join(project.TechnologySlugs);
                case Education education:
                    return Pair(education.Text);
                case Activity activity:
                    return Pair(activity.Text);
                case Language language:
                    return Pair(language.Text);
                case Skill skill:
                    string removed = skill.IsRemoved ? " removed" : "";
                    return skill.TechnologySlug.Value + " " + skill.Level.Value + removed;
                default:
                    throw new InvalidOperationException($"Section cannot describe {section.GetType().Name}.");
            }
        }

        private static string Pair(LocalizedText text)
        {
            return (text.Polish ?? "") + "|" + (text.English ?? "");
        }

        private static string Join(IReadOnlyList<Slug> slugs)
        {
            var values = new string[slugs.Count];
            for (int index = 0; index < slugs.Count; index++)
            {
                values[index] = slugs[index].Value;
            }

            return string.Join(',', values);
        }
    }
}