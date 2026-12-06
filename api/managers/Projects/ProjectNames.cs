using System.Text.RegularExpressions;
using api.Data.Models;
using api.Managers.Documents;
using api.Managers.Projects.Dtos;
using api.Repositories.Projects.Dtos;

namespace api.Managers.Projects;

/// <summary>
/// Finder brugerens projekt ud fra navnet, som brugeren sagde det (step 68), med samme regler som dokumenternes navne (DocumentNameMatcher): det
/// samme navn uden forskel på store og små bogstaver, mellemrum og tegn (»vagt planlægning« er Vagtplanlægning), et navn, der sikkert ligner
/// (mindst SureScore og klart mere end det næste), eller forslag. Navnet fra en besked kan have resten af sætningen med ("Kundeportal og fortæl mig
/// status"), så begyndelsen af det prøves også. Et tal i projektets navn skal også stå i teksten, før navnet er sikkert, så »Budget 2027« ikke åbner
/// »Budget 2026«, men giver det som forslag. Ren hjælper, som både projekterne og samtalen bruger (managers.md regel 6).
/// </summary>
public static partial class ProjectNames
{
    public const int MaxSuggestions = 5;

    public static ProjectNameResolutionDto Resolve(IReadOnlyList<ProjectDto> projects, string? query)
    {
        var words = (query ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToList();
        if (words.Count == 0 || projects.Count == 0)
        {
            return new ProjectNameResolutionDto();
        }

        // Hele teksten og dens begyndelser, den længste først. Det samme navn i en begyndelse vinder over alt andet.
        var candidates = Enumerable.Range(1, words.Count).Reverse().Select(count => string.Join(' ', words.Take(count))).ToList();
        foreach (var candidate in candidates)
        {
            var key = DocumentNameMatcher.Key(candidate);
            var same = projects.Where(x => key.Length > 0 && DocumentNameMatcher.Key(x.Name) == key).ToList();
            if (same.Count == 1)
            {
                return new ProjectNameResolutionDto { Project = Match(same[0], ProjectMatchKind.Exact, 1) };
            }

            if (same.Count > 1)
            {
                return new ProjectNameResolutionDto { Suggestions = [.. same.Take(MaxSuggestions).Select(x => Match(x, ProjectMatchKind.Exact, 1))] };
            }
        }

        // Ellers den bedste score for hele teksten og dens begyndelser. En begyndelse tæller lidt mindre, så hele navnet vinder ved lige.
        var scored = projects
            .Select(project => (Project: project, Score: candidates
                .Select((candidate, index) => DocumentNameMatcher.Score(candidate, project.Name) * (index == 0 ? 1 : 0.97))
                .Max()))
            .Where(x => x.Score >= DocumentNameMatcher.SimilarScore)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Project.Status != ProjectStatus.Active)
            .ThenByDescending(x => x.Project.UpdatedAt)
            .Take(MaxSuggestions)
            .ToList();

        if (scored.Count > 0 && scored[0].Score >= DocumentNameMatcher.SureScore &&
            (scored.Count == 1 || scored[0].Score - scored[1].Score >= DocumentNameMatcher.SureGap) &&
            NumbersAgree(query!, scored[0].Project.Name))
        {
            return new ProjectNameResolutionDto { Project = Match(scored[0].Project, ProjectMatchKind.Sure, scored[0].Score) };
        }

        return new ProjectNameResolutionDto { Suggestions = [.. scored.Select(x => Match(x.Project, ProjectMatchKind.Similar, x.Score))] };
    }

    /// <summary>Spørgsmålet til brugeren, fx "Mente du projektet »Vagtplanlægning« eller »Vagtskema«?".</summary>
    public static string Question(IReadOnlyList<ProjectNameMatchDto> suggestions)
    {
        var names = suggestions.Take(3).Select(x => $"»{x.Project.Name}«").ToList();
        return names.Count switch
        {
            0 => string.Empty,
            1 => $"Mente du projektet {names[0]}?",
            _ => $"Mente du projektet {string.Join(", ", names.Take(names.Count - 1))} eller {names[^1]}?"
        };
    }

    /// <summary>Tallene i projektets navn står også i teksten (eller teksten har ingen tal), fx et årstal eller et versionsnummer.</summary>
    private static bool NumbersAgree(string query, string name)
    {
        var said = Number().Matches(query).Select(x => x.Value.TrimStart('0')).ToHashSet();
        return said.Count == 0 || Number().Matches(name).All(x => said.Contains(x.Value.TrimStart('0')));
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex Number();

    private static ProjectNameMatchDto Match(ProjectDto project, ProjectMatchKind kind, double score) =>
        new() { Project = project, Kind = kind, Score = Math.Round(score, 3) };
}
