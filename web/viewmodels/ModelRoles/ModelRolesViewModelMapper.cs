using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using web.Extensions;
using web.Services.AssistantApi.Dtos.ModelRoles;

namespace web.ViewModels.ModelRoles;

public static class ModelRolesViewModelMapper
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    /// <summary>Hold indlæst i Ollamas format med danske navne.</summary>
    private static readonly (string Value, string Label)[] KeepAliveChoices =
    [
        ("", "Serverens standard"), ("5m", "5 minutter"), ("30m", "30 minutter"), ("2h", "2 timer"), ("24h", "1 døgn"), ("-1", "Altid"), ("0", "Fjern straks")
    ];

    /// <summary>Siden ud fra api's oversigt. Med posted vises formularens værdier og fejlene igen (Post/Redirect/Get ved fejl).</summary>
    /// <summary>Linjen under rollen Embeddings: uden model, serveren kan ikke bruges, alt er klar, eller hvor mange der mangler (step 25).</summary>
    public static EmbeddingStatusViewModel ToEmbeddingStatusViewModel(this EmbeddingStatusDto status)
    {
        if (!status.HasRole)
        {
            return new EmbeddingStatusViewModel
            {
                Text = "Rollen har ingen model, så søgningen finder kun de ord, der står i teksten.",
                Complete = true
            };
        }

        var detail = string.Join(" · ", status.Types.Select(x => $"{TypeName(x.Type)} {x.Done.ToString("N0", Danish)} af {x.Total.ToString("N0", Danish)}"));
        var text = !status.Available
            ? $"Serveren til {status.ModelName} er slået fra, nede eller kan ikke lave embeddings, så søgningen finder kun ord lige nu."
            : status.Total == 0 ? $"Søgeindeks med {status.ModelName}: der er ingen tekster endnu."
            : status.Done >= status.Total ? $"Søgeindeks med {status.ModelName}: alle {status.Total.ToString("N0", Danish)} tekster er klar."
            : $"Søgeindeks med {status.ModelName}: {status.Done.ToString("N0", Danish)} af {status.Total.ToString("N0", Danish)} tekster er klar. Resten beregnes i baggrunden.";
        return new EmbeddingStatusViewModel { Text = text, Detail = detail, Complete = status.Available && status.Done >= status.Total };
    }

    private static string TypeName(string type) => type switch
    {
        "Memory" => "hukommelse",
        "People" => "personoplysninger",
        "Conversations" => "samtaler",
        "Documents" => "afsnit",
        "Mails" => "mails",
        _ => type
    };

    public static IndexModelRolesViewModel ToIndexModelRolesViewModel(this ModelRolesOverviewDto overview, IndexModelRolesViewModel? posted = null,
        Dictionary<string, string[]>? errors = null)
    {
        var model = new IndexModelRolesViewModel
        {
            Roles = ToRoleForms(overview, posted, errors),
            Budgets = overview.Budgets.Select(ToBudgetViewModel).ToList(),
            HasModels = overview.Models.Count > 0,
            AnyRoleAssigned = overview.Roles.Any(x => x.AiServerModelId is not null)
        };
        model.TestRoles = ToTestRoleViewModels(model.Roles, overview.Models);
        return model;
    }

    /// <summary>
    /// Rollerne, Test modeller kører, samlet efter model i den rækkefølge, modellerne først ses. En server med lidt VRAM kan ikke
    /// holde to modeller indlæst, så testede Samtale, Embeddings og Tale ind i rollernes rækkefølge, skiftede serveren modellen to gange
    /// (en kold indlæsning kan tage et minut). Roller med samme model testes derfor lige efter hinanden.
    /// </summary>
    private static List<TestRoleViewModel> ToTestRoleViewModels(List<RoleFormViewModel> roles, List<RoleModelDto> models)
    {
        var tested = roles.Where(x => x.AiServerModelId is not null && x.Errors.Count == 0).ToList();
        var modelOrder = tested.Select(x => x.AiServerModelId).Distinct().ToList();
        return tested
            .OrderBy(x => modelOrder.IndexOf(x.AiServerModelId))
            .Select(x => new TestRoleViewModel
            {
                Role = x.Role,
                DisplayName = x.DisplayName,
                ModelName = models.FirstOrDefault(m => m.Id == x.AiServerModelId)?.Name ?? string.Empty
            })
            .ToList();
    }

    private static List<RoleFormViewModel> ToRoleForms(ModelRolesOverviewDto overview, IndexModelRolesViewModel? posted, Dictionary<string, string[]>? errors) =>
        overview.Roles.Select(role =>
        {
            var input = posted?.Roles.FirstOrDefault(x => x.Role == role.Role);
            var selected = input is null ? role.AiServerModelId : input.AiServerModelId;
            var form = new RoleFormViewModel
            {
                Role = role.Role,
                AiServerModelId = selected,
                ContextLength = input is null ? role.ContextLength : input.ContextLength,
                KeepAlive = input is null ? role.KeepAlive : input.KeepAlive,
                DisplayName = role.DisplayName,
                Description = role.Description,
                ServerName = role.ServerName,
                MaxContextLength = role.MaxContextLength,
                ModelMaxContextLength = role.ModelMaxContextLength,
                FixedContext = role.FixedContext,
                UsesContextWindow = role.UsesContextWindow,
                Warnings = role.Warnings,
                Errors = errors?.GetValueOrDefault(role.Role)?.ToList() ?? []
            };
            form.ModelOptions = ModelOptions(overview.Models, role.RequiredCapability, selected);
            form.KeepAliveOptions = KeepAliveOptions(form.KeepAlive);
            (form.StatusLabel, form.BadgeClass) = role switch
            {
                { AiServerModelId: null } => ("Ikke valgt", string.Empty),
                { Fits: true, SwapsInVram: true } => ("Skiftes ud", "badge-warning"),
                { Fits: true } => ("Passer", "badge-success"),
                { Fits: false } => ("Passer ikke", "badge-danger"),
                // Tale ud (Piper) kører på processoren og har intet kontekstvindue, så der er intet VRAM at beregne.
                { UsesContextWindow: false } => ("Valgt", "badge-success"),
                _ => ("Ikke beregnet", "badge-warning")
            };
            return form;
        }).ToList();

    /// <summary>
    /// Rollerne med en valgt model. Uden kontekstvindue bruges 8192 eller modellens maksimum, hvis det er mindre.
    /// Roller, der ikke bruger et kontekstvindue (Tale ud), får 0.
    /// </summary>
    public static SaveModelRolesRequestDto ToSaveModelRolesRequestDto(this IndexModelRolesViewModel model, ModelRolesOverviewDto overview) => new()
    {
        Roles = model.Roles
            .Where(x => x.AiServerModelId is not null)
            .Select(x => new RoleAssignmentDto
            {
                Role = x.Role,
                AiServerModelId = x.AiServerModelId!.Value,
                ContextLength = overview.Roles.FirstOrDefault(r => r.Role == x.Role)?.UsesContextWindow == false
                    ? 0
                    : x.ContextLength ?? Math.Min(8192, overview.Models.FirstOrDefault(m => m.Id == x.AiServerModelId)?.ContextLength ?? 8192),
                KeepAlive = string.IsNullOrWhiteSpace(x.KeepAlive) ? null : x.KeepAlive
            })
            .ToList()
    };

    public static List<RoleTestResultViewModel> ToRoleTestResultViewModels(this List<RoleTestResultDto> results) =>
        results.Select(ToRoleTestResultViewModel).ToList();

    public static RoleTestResultViewModel ToRoleTestResultViewModel(this RoleTestResultDto result) => new()
    {
        Role = result.Role,
        DisplayName = result.DisplayName,
        ModelName = result.ModelName,
        Ok = result.Ok,
        Error = result.Error,
        SecondsText = $"{result.Seconds.ToString("0.0", Danish)} s",
        LoadText = result.LoadSeconds is > 0.05 ? $"{result.LoadSeconds.Value.ToString("0.0", Danish)} s" : null,
        TokensPerSecondText = result.TokensPerSecond?.ToString("0.0", Danish),
        ContextText = result.ContextLength is { } context ? ContextText(context) : null,
        VramText = result.MeasuredVramBytes is { } vram
            ? $"{vram.ToByteSizeDisplay()} målt" + (result.EstimatedVramBytes is { } estimate ? $", {estimate.ToByteSizeDisplay()} beregnet" : string.Empty)
            : null,
        FullyInVram = result.FullyInVram,
        ToolsOk = result.ToolsOk,
        ToolsText = result.ToolsOk switch
        {
            true => "Kalder værktøjer",
            false => "Kaldte ikke værktøjet" + (result.ToolsError is null ? "." : $": {result.ToolsError}"),
            null => null
        },
        TranscriptText = string.IsNullOrEmpty(result.Transcript) ? null : $"Hørte: »{result.Transcript}«"
    };

    /// <summary>Valgene til Hold indlæst. En værdi, der er sat på anden måde (fx "1m" via api), vises også, så den ikke går tabt ved næste gem.</summary>
    private static List<SelectListItem> KeepAliveOptions(string? current)
    {
        var value = current ?? string.Empty;
        var options = KeepAliveChoices.Select(x => new SelectListItem(x.Label, x.Value, x.Value == value)).ToList();
        if (options.All(x => x.Value != value))
        {
            options.Add(new SelectListItem(value, value, true));
        }

        return options;
    }

    private static List<SelectListItem> ModelOptions(List<RoleModelDto> models, string requiredCapability, Guid? selected)
    {
        var options = new List<SelectListItem> { new("Ingen", string.Empty, selected is null) };
        foreach (var server in models.Where(x => x.Capabilities.Contains(requiredCapability) || x.Id == selected).GroupBy(x => x.ServerName))
        {
            var group = new SelectListGroup { Name = server.Key };
            options.AddRange(server.Select(x => new SelectListItem(x.Name, x.Id.ToString(), x.Id == selected) { Group = group }));
        }

        return options;
    }

    private static BudgetViewModel ToBudgetViewModel(BudgetDto budget)
    {
        var view = new BudgetViewModel
        {
            ServerId = budget.AiServerId,
            ServerName = budget.ServerName,
            HasGpuProfile = budget.HasGpuProfile,
            GpuSummary = budget.GpuSummary,
            Fits = budget.Fits,
            SwapRequired = budget.SwapRequired,
            Incomplete = budget.Incomplete,
            Summary = budget.HasGpuProfile
                ? $"{budget.UsedBytes.ToByteSizeDisplay()} af {budget.UsableBytes.ToByteSizeDisplay()} til rådighed"
                : "Ingen GPU-profil",
            ReservedText = budget.ReservedVramBytes > 0 ? $"Reserveret til andre opgaver: {budget.ReservedVramBytes.ToByteSizeDisplay()}" : null,
            MarginText = $"Sikkerhedsmargen: {budget.SafetyMarginPercent} %",
            FreeText = budget.HasGpuProfile ? $"Ledigt: {Math.Max(0, budget.UsableBytes - budget.UsedBytes).ToByteSizeDisplay()}" : null,
            Models = budget.Models.Select(x => new BudgetModelViewModel
            {
                ModelName = x.ModelName,
                RolesText = string.Join(", ", x.Roles) + (x.Swappable && !budget.Fits ? " (skiftes ud)" : string.Empty),
                ContextText = ContextText(x.ContextLength),
                TotalText = x.TotalBytes?.ToByteSizeDisplay() ?? "Ukendt",
                PartsText = x.BaseBytes is { } baseBytes && x.KvBytes is { } kv ? $"{baseBytes.ToByteSizeDisplay()} + {kv.ToByteSizeDisplay()} KV-cache" : null,
                SourceLabel = Source(x.Source).Label,
                SourceBadgeClass = Source(x.Source).BadgeClass,
                ComparisonText = x is { MeasuredVramBytes: { } measured, MeasuredContextLength: { } at }
                    ? $"Målt {measured.ToByteSizeDisplay()} ved {ContextText(at)}" +
                      (x.EstimatedAtMeasuredBytes is { } estimated ? $", beregnet uden måling {estimated.ToByteSizeDisplay()}" : string.Empty)
                    : null
            }).ToList()
        };

        if (budget.HasGpuProfile && budget.TotalVramBytes > 0)
        {
            view.Segments = Segments(budget);
        }

        return view;
    }

    /// <summary>
    /// Bjælken i enheder af 1/1000 af GPU'ernes VRAM: modellernes grundforbrug og KV-cache, det ledige, margenen og det reserverede.
    /// Bruger modellerne mere end det tilladte, vises overskridelsen som bar-over over margenen.
    /// </summary>
    private static List<BarSegmentViewModel> Segments(BudgetDto budget)
    {
        var scale = 1000d / budget.TotalVramBytes;
        var segments = new List<BarSegmentViewModel>();
        var x = 0d;
        void Add(long bytes, string css, string title)
        {
            var width = Math.Min(Math.Max(0, bytes) * scale, 1000 - x);
            if (width <= 0)
            {
                return;
            }

            segments.Add(new BarSegmentViewModel
            {
                X = Math.Round(x, 2).ToString(CultureInfo.InvariantCulture),
                Width = Math.Round(width, 2).ToString(CultureInfo.InvariantCulture),
                CssClass = css,
                Title = title
            });
            x += width;
        }

        foreach (var model in budget.Models)
        {
            Add(model.BaseBytes ?? 0, "bar-base", $"{model.ModelName}: {(model.BaseBytes ?? 0).ToByteSizeDisplay()}");
            Add(model.KvBytes ?? 0, "bar-kv", $"{model.ModelName}: KV-cache {(model.KvBytes ?? 0).ToByteSizeDisplay()}");
        }

        var margin = Math.Max(0, budget.TotalVramBytes - budget.ReservedVramBytes - budget.UsableBytes);
        if (budget.UsedBytes > budget.UsableBytes)
        {
            Add(Math.Min(budget.UsedBytes - budget.UsableBytes, margin), "bar-over", "Mere end til rådighed");
        }
        else
        {
            Add(budget.UsableBytes - budget.UsedBytes, "bar-free", $"Ledigt: {(budget.UsableBytes - budget.UsedBytes).ToByteSizeDisplay()}");
            Add(margin, "bar-margin", $"Sikkerhedsmargen: {margin.ToByteSizeDisplay()}");
        }

        Add(budget.ReservedVramBytes, "bar-reserved", $"Reserveret: {budget.ReservedVramBytes.ToByteSizeDisplay()}");
        return segments;
    }

    private static (string Label, string BadgeClass) Source(string source) => source switch
    {
        "Measured" => ("Målt", "badge-success"),
        "Manual" => ("Angivet", "badge-primary"),
        "Estimated" => ("Estimat", "badge-warning"),
        _ => ("Ukendt", "badge-danger")
    };

    /// <summary>"16k" for 16384 og "131k" for 131072, ellers tallet.</summary>
    public static string ContextText(int tokens) =>
        tokens >= 1024 && tokens % 1024 == 0 ? $"{tokens / 1024}k" : tokens.ToString("N0", Danish);
}
