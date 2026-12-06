using System.Globalization;
using System.Text;
using api.Data.Models;
using api.Extensions;
using api.Managers.Documents.Dtos;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFolders.Dtos;
using api.Repositories.DocumentFolders.Interfaces;

namespace api.Managers.Documents;

/// <summary>
/// Titeltræet og navnesøgningen i brugerens dokumenter (step 62). LoadAsync henter navnene på mapperne og Markdown-dokumenterne uden for
/// papirkurven (aldrig indholdet), og de rene metoder Resolve, Find, ResolveFolder og Overview arbejder på dem. Bruges af DocumentManager og
/// ReadAloudManager, der kalder den med deres egne repositories, fordi managers ikke kalder hinanden (managers.md regel 6), ligesom SpeechTargets.
/// </summary>
public static class DocumentLookup
{
    /// <summary>Højst så mange forslag gives, når navnet ikke passer.</summary>
    public const int MaxSuggestions = 5;

    /// <summary>Så mange forslag nævnes i spørgsmålet til brugeren.</summary>
    public const int QuestionSuggestions = 3;

    public const string TruncatedNote = "… (titeltræet er forkortet: brug find_document med navnet eller list_folder med en mappe)";

    private static readonly StringComparer NameOrder = StringComparer.Create(CultureInfo.GetCultureInfo("da-DK"), CompareOptions.IgnoreCase);

    /// <summary>Navnene på brugerens mapper og Markdown-dokumenter uden for papirkurven med stierne. Rødderne oprettes, hvis de mangler.</summary>
    public static async Task<DocumentCatalogDto> LoadAsync(Guid userId, IDocumentFolderRepository folders, IDocumentFileRepository files,
        CancellationToken cancellationToken = default)
    {
        await folders.EnsureRootsAsync(userId, cancellationToken);
        var all = await folders.GetAllAsync(userId, cancellationToken);
        var byId = all.ToDictionary(x => x.Id);
        var paths = new Dictionary<Guid, string>();

        // En mappe, hvis overmappe er i papirkurven, når ikke frem til en rod og kommer ikke med.
        string? PathOf(DocumentFolderDto folder, int depth)
        {
            if (paths.TryGetValue(folder.Id, out var known))
            {
                return known;
            }

            if (depth > 100)
            {
                return null;
            }

            string? path = folder.ParentId is not { } parentId
                ? folder.Name
                : byId.TryGetValue(parentId, out var parent) && PathOf(parent, depth + 1) is { } parentPath
                    ? DocumentPathOf(parentPath, folder.Name)
                    : null;
            if (path is not null)
            {
                paths[folder.Id] = path;
            }

            return path;
        }

        var catalog = new DocumentCatalogDto();
        foreach (var folder in all)
        {
            if (PathOf(folder, 0) is { } path)
            {
                catalog.Folders.Add(new DocumentCatalogFolderDto { Id = folder.Id, ParentId = folder.ParentId, Name = folder.Name, Path = path });
            }
        }

        foreach (var file in await files.GetNamesAsync(userId, cancellationToken))
        {
            if (paths.TryGetValue(file.FolderId, out var folderPath) && DocumentFileHelper.IsMarkdown(DocumentFileHelper.ExtensionOf(file.Name)))
            {
                catalog.Files.Add(new DocumentCatalogFileDto
                {
                    Id = file.Id,
                    FolderId = file.FolderId,
                    Name = file.Name,
                    FolderPath = folderPath,
                    Path = DocumentPathOf(folderPath, file.Name),
                    ContentUpdatedAt = file.ContentUpdatedAt
                });
            }
        }

        return catalog;
    }

    /// <summary>
    /// Den fil, query (en sti eller bare et navn) fører til: den præcise sti, ellers den samme sti eller det samme navn uden forskel på store og
    /// små bogstaver, mellemrum, bindestreger, tegn og endelse (Exact). Med allowSimilar også det navn, der ligner så meget og klart mere end
    /// de andre, at det er sikkert (Sure). Ellers forslag.
    /// </summary>
    public static DocumentFileResolutionDto Resolve(DocumentCatalogDto catalog, string query, bool allowSimilar)
    {
        var text = Clean(query);
        if (text.Length == 0)
        {
            return new DocumentFileResolutionDto();
        }

        var literal = catalog.Files.Where(x => string.Equals(x.Path, text, StringComparison.OrdinalIgnoreCase)).ToList();
        if (literal.Count == 1)
        {
            return new DocumentFileResolutionDto { File = Match(literal[0], DocumentMatchKind.Exact, 1) };
        }

        var same = SamePath(catalog.Files, text, x => x.Path).ToList();
        if (same.Count == 1)
        {
            return new DocumentFileResolutionDto { File = Match(same[0], DocumentMatchKind.Exact, 1) };
        }

        if (same.Count > 1)
        {
            // Samme navn i flere mapper: brugeren skal vælge.
            return new DocumentFileResolutionDto
            {
                Suggestions = [.. same.OrderByDescending(x => x.ContentUpdatedAt).Take(MaxSuggestions).Select(x => Match(x, DocumentMatchKind.Exact, 1))]
            };
        }

        var found = Find(catalog, text, MaxSuggestions);
        if (allowSimilar && found.Count > 0 && found[0].Kind == DocumentMatchKind.Sure)
        {
            return new DocumentFileResolutionDto { File = found[0] };
        }

        return new DocumentFileResolutionDto { Suggestions = found };
    }

    /// <summary>
    /// Som Resolve, men filerne i de foretrukne mapper går først (step 69: samtalens projekt med undermapper). Den præcise sti gælder altid. Så
    /// findes filen blandt filerne i de foretrukne mapper med de samme regler (det samme navn, eller et, der sikkert ligner), og ellers blandt alle
    /// filerne. Det samme navn uden for mapperne går dog før et navn, der kun ligner, i mapperne. Ligner flere, kommer forslagene fra de foretrukne
    /// mapper først. Uden foretrukne mapper er det Resolve.
    /// </summary>
    public static DocumentFileResolutionDto Resolve(DocumentCatalogDto catalog, string query, bool allowSimilar, IReadOnlyCollection<Guid>? preferFolderIds)
    {
        if (preferFolderIds is not { Count: > 0 })
        {
            return Resolve(catalog, query, allowSimilar);
        }

        var text = Clean(query);
        var literal = catalog.Files.Where(x => string.Equals(x.Path, text, StringComparison.OrdinalIgnoreCase)).ToList();
        if (literal.Count == 1)
        {
            return new DocumentFileResolutionDto { File = Match(literal[0], DocumentMatchKind.Exact, 1) };
        }

        var preferred = preferFolderIds.ToHashSet();
        var inside = Resolve(new DocumentCatalogDto { Folders = catalog.Folders, Files = [.. catalog.Files.Where(x => preferred.Contains(x.FolderId))] },
            query, allowSimilar);
        if (inside.File is { Kind: DocumentMatchKind.Exact })
        {
            return inside;
        }

        // Det samme navn uden for mapperne går før et navn, der kun ligner, i mapperne.
        var everywhere = Resolve(catalog, query, allowSimilar);
        if (everywhere.File is { Kind: DocumentMatchKind.Exact } || (everywhere.File is not null && inside.File is null))
        {
            return everywhere;
        }

        if (inside.File is not null)
        {
            return inside;
        }

        return new DocumentFileResolutionDto
        {
            Suggestions = [.. inside.Suggestions.Concat(everywhere.Suggestions).DistinctBy(x => x.FileId).Take(MaxSuggestions)]
        };
    }

    /// <summary>
    /// De dokumenter, hvis navn passer til eller ligner query, det bedste først (højst take). Det bedste er Sure, når det har en høj score og er
    /// klart bedre end det næste (DocumentNameMatcher.SureScore og SureGap). Navne under SimilarScore kommer ikke med.
    /// </summary>
    public static List<DocumentNameMatchDto> Find(DocumentCatalogDto catalog, string query, int take)
    {
        var text = Clean(query);
        if (text.Length == 0)
        {
            return [];
        }

        var exact = SamePath(catalog.Files, text, x => x.Path).Select(x => x.Id).ToHashSet();
        var scored = catalog.Files
            .Select(file => (File: file, Score: exact.Contains(file.Id) ? 1 : DocumentNameMatcher.Score(text, file.Name, file.FolderPath)))
            .Where(x => x.Score >= DocumentNameMatcher.SimilarScore)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.File.ContentUpdatedAt)
            .Take(Math.Max(1, take))
            .ToList();

        var result = scored.Select(x => Match(x.File, x.Score >= 1 ? DocumentMatchKind.Exact : DocumentMatchKind.Similar, x.Score)).ToList();
        if (result.Count > 0 && result[0].Kind == DocumentMatchKind.Similar && result[0].Score >= DocumentNameMatcher.SureScore &&
            (result.Count == 1 || result[0].Score - result[1].Score >= DocumentNameMatcher.SureGap))
        {
            result[0].Kind = DocumentMatchKind.Sure;
        }

        return result;
    }

    /// <summary>
    /// De dokumenter, hvis navn står i beskeden (step 64), også delt, bøjet og med stavefejl (DocumentNameMatcher.Mentioned), det bedste først:
    /// flest af navnets ord, så det længste navn og så det nyeste. Højst take. Med minChars 8 (MentionMinChars) tæller kun tydelige navne.
    /// </summary>
    public static List<DocumentNameMatchDto> Mentioned(DocumentCatalogDto catalog, string text, int take, int minChars)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        return catalog.Files
            .Select(file => (File: file, Score: DocumentNameMatcher.Mentioned(text, file.Name, minChars)))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => DocumentNameMatcher.Compact(x.File.Name).Length)
            .ThenByDescending(x => x.File.ContentUpdatedAt)
            .Take(Math.Max(1, take))
            .Select(x => Match(x.File, x.Score >= 1 ? DocumentMatchKind.Exact : DocumentMatchKind.Similar, x.Score))
            .ToList();
    }

    /// <summary>Mappen med samme sti uden forskel på store og små bogstaver, mellemrum, bindestreger og tegn, når der kun er én.</summary>
    public static DocumentCatalogFolderDto? ResolveFolder(DocumentCatalogDto catalog, string path)
    {
        var text = Clean(path);
        if (text.Length == 0)
        {
            return null;
        }

        var literal = catalog.Folders.Where(x => string.Equals(x.Path, text, StringComparison.OrdinalIgnoreCase)).ToList();
        if (literal.Count == 1)
        {
            return literal[0];
        }

        var same = SamePath(catalog.Folders, text, x => x.Path).ToList();
        return same.Count == 1 ? same[0] : null;
    }

    /// <summary>Spørgsmålet til brugeren om forslagene, fx »Mente du »Rabarbertærte« i Dokumenthotel/Opskrifter?«.</summary>
    public static string Question(IReadOnlyList<DocumentNameMatchDto> suggestions)
    {
        var names = suggestions.Take(QuestionSuggestions).Select(x => $"»{Path.GetFileNameWithoutExtension(x.Name)}« i {x.FolderPath}").ToList();
        return names.Count switch
        {
            0 => string.Empty,
            1 => $"Mente du {names[0]}?",
            _ => $"Mente du {string.Join(", ", names.Take(names.Count - 1))} eller {names[^1]}?"
        };
    }

    /// <summary>Forslagenes stier adskilt af semikolon, til beskeden til modellen.</summary>
    public static string Paths(IEnumerable<DocumentNameMatchDto> suggestions) => string.Join("; ", suggestions.Select(x => x.Path));

    /// <summary>
    /// Titeltræet: mapperne og dokumenterne under rødderne som en indrykket tekst på højst maxChars tegn. Mapper slutter med "/". Er der for
    /// mange, vises de nyeste dokumenter i hver mappe og antallet af de andre, og til sidst kun mapperne med antal dokumenter.
    /// </summary>
    public static string Overview(DocumentCatalogDto catalog, int maxChars)
    {
        foreach (var perFolder in new int?[] { null, 20, 10, 5, 2, 0 })
        {
            var text = Render(catalog, perFolder);
            if (text.Length <= maxChars)
            {
                return text;
            }
        }

        var folders = Render(catalog, 0);
        var room = Math.Max(0, maxChars - TruncatedNote.Length - 1);
        var cut = folders.LastIndexOf('\n', Math.Min(room, folders.Length - 1));
        return (cut > 0 ? folders[..cut] + "\n" : string.Empty) + TruncatedNote;
    }

    private static string Render(DocumentCatalogDto catalog, int? perFolder)
    {
        var children = catalog.Folders.Where(x => x.ParentId is not null).ToLookup(x => x.ParentId!.Value);
        var files = catalog.Files.ToLookup(x => x.FolderId);
        var builder = new StringBuilder();

        void Write(DocumentCatalogFolderDto folder, int depth)
        {
            var indent = new string(' ', depth * 2);
            var subfolders = children[folder.Id].OrderBy(x => x.Name, NameOrder).ToList();
            var inFolder = files[folder.Id].ToList();
            var suffix = inFolder.Count == 0 && subfolders.Count == 0
                ? " (tom)"
                : perFolder == 0 && inFolder.Count > 0 ? $" ({Count(inFolder.Count)})" : string.Empty;
            builder.Append(indent).Append(folder.Name).Append('/').Append(suffix).Append('\n');

            foreach (var subfolder in subfolders)
            {
                Write(subfolder, depth + 1);
            }

            if (perFolder == 0)
            {
                return;
            }

            var shown = perFolder is { } limit
                ? inFolder.OrderByDescending(x => x.ContentUpdatedAt).Take(limit).ToList()
                : inFolder.OrderBy(x => x.Name, NameOrder).ToList();
            foreach (var file in shown)
            {
                builder.Append(indent).Append("  ").Append(file.Name).Append('\n');
            }

            if (inFolder.Count > shown.Count)
            {
                builder.Append(indent).Append("  … og ").Append(Count(inFolder.Count - shown.Count)).Append(" mere\n");
            }
        }

        var roots = catalog.Folders.Where(x => x.ParentId is null)
            .OrderBy(x => DocumentRoots.TryParse(x.Name, out var root) ? DocumentRoots.All.ToList().IndexOf(root) : int.MaxValue)
            .ThenBy(x => x.Name, NameOrder);
        foreach (var root in roots)
        {
            Write(root, 0);
        }

        return builder.ToString().TrimEnd('\n');
    }

    private static string Count(int count) => count == 1 ? "1 dokument" : $"{count} dokumenter";

    /// <summary>
    /// Stier, der er de samme som query uden forskel på store og små bogstaver, mellemrum, bindestreger, tegn og endelse. Starter query ikke
    /// med en rod, sammenlignes med slutningen af stien, så "Opskrifter/Rabarber tærte" og "rabarbertærte" finder
    /// "Dokumenthotel/Opskrifter/Rabarbertærte.md".
    /// </summary>
    private static IEnumerable<T> SamePath<T>(IEnumerable<T> items, string query, Func<T, string> path)
    {
        var wanted = Segments(query);
        if (wanted.Count == 0)
        {
            return [];
        }

        var fromRoot = DocumentRoots.All.Any(root => DocumentNameMatcher.Compact(DocumentRoots.Name(root)) == wanted[0]);
        return items.Where(item =>
        {
            var segments = Segments(path(item));
            if (segments.Count < wanted.Count || (fromRoot && segments.Count != wanted.Count))
            {
                return false;
            }

            return segments.Skip(segments.Count - wanted.Count).SequenceEqual(wanted);
        });
    }

    private static List<string> Segments(string path) =>
        path.Split('/', '\\').Select(DocumentNameMatcher.Compact).Where(x => x.Length > 0).ToList();

    /// <summary>Uden mellemrum og anførselstegn omkring og uden skråstreger i enderne.</summary>
    private static string Clean(string query) => query.Trim().Trim('"', '\'', '»', '«', '“', '”', '`').Trim().Trim('/', '\\').Trim();

    private static string DocumentPathOf(string folderPath, string name) => folderPath + "/" + name;

    private static DocumentNameMatchDto Match(DocumentCatalogFileDto file, DocumentMatchKind kind, double score) => new()
    {
        FileId = file.Id,
        Path = file.Path,
        Name = file.Name,
        FolderPath = file.FolderPath,
        Kind = kind,
        Score = score
    };
}
