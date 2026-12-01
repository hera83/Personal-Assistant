using Microsoft.AspNetCore.Mvc.Rendering;
using web.Extensions;
using web.Services.AssistantApi.Dtos.AiServers;

namespace web.ViewModels.AiServers;

public static class AiServersViewModelMapper
{
    /// <summary>Modellernes evner med dansk navn og forklaring, i den rækkefølge de vises.</summary>
    private static readonly (string Value, string Label, string Hint)[] KnownCapabilities =
    [
        ("completion", "Tekst", "Kan skrive svar og føre en samtale."),
        ("tools", "Værktøjer", "Kan kalde værktøjer, fx tid og dato eller søgning."),
        ("vision", "Billeder", "Kan læse billeder."),
        ("audio", "Lyd ind", "Kan lytte til lyd, fx tale."),
        ("speech", "Tale ud", "Kan lave tale."),
        ("thinking", "Tænkning", "Kan tænke, før den svarer."),
        ("embedding", "Embeddings", "Laver vektorer til søgning i dokumenter og hukommelse.")
    ];

    // Serverliste og formularer
    public static IndexAiServersViewModel ToIndexAiServersViewModel(this List<AiServerDto> servers, string? message, string? error) => new()
    {
        Servers = servers.Select(x => new AiServerListItemViewModel
        {
            Id = x.Id,
            Name = x.Name,
            TypeDisplayName = x.TypeDisplayName,
            BaseUrl = x.BaseUrl,
            IsActive = x.IsActive,
            AllowModelManagement = x.AllowModelManagement,
            Status = x.ToServerStatusViewModel()
        }).ToList(),
        Message = message,
        Error = error
    };

    public static ServerStatusViewModel ToServerStatusViewModel(this AiServerDto server) => new()
    {
        Label = server.LastStatus switch
        {
            "Ok" => "Svarer",
            "Error" => "Fejl",
            _ => "Ikke tjekket"
        },
        BadgeClass = server.LastStatus switch
        {
            "Ok" => "badge-success",
            "Error" => "badge-danger",
            _ => string.Empty
        },
        Message = server.LastStatusMessage,
        CheckedText = server.LastCheckedAt?.ToLocalDisplay(),
        Version = server.Version
    };

    public static List<SelectListItem> ToServerTypeItems(this List<AiServerTypeDto> types, string? selected) =>
        types.Select(x => new SelectListItem(x.DisplayName, x.ServerType, x.ServerType == selected)).ToList();

    /// <summary>Typerne, der er bygget ind i api og ingen adresse har, kommasepareret til formularen.</summary>
    public static string ToAddresslessTypes(this List<AiServerTypeDto> types) =>
        string.Join(",", types.Where(x => !x.RequiresAddress).Select(x => x.ServerType));

    /// <summary>Kræver typen en adresse? En ukendt type gør (api siger det samme).</summary>
    public static bool RequiresAddress(this List<AiServerTypeDto> types, string? serverType) =>
        types.FirstOrDefault(x => x.ServerType == serverType)?.RequiresAddress ?? true;

    public static CreateAiServerRequestDto ToCreateAiServerRequestDto(this CreateAiServersViewModel model) => new()
    {
        Name = model.Name,
        ServerType = model.ServerType,
        BaseUrl = model.BaseUrl ?? string.Empty,
        ApiKey = string.IsNullOrWhiteSpace(model.ApiKey) ? null : model.ApiKey,
        RequestTimeoutSeconds = model.RequestTimeoutSeconds,
        IsActive = model.IsActive,
        AllowModelManagement = model.AllowModelManagement
    };

    public static DetectAiServerRequestDto ToDetectAiServerRequestDto(this CreateAiServersViewModel model) => new()
    {
        BaseUrl = model.BaseUrl ?? string.Empty,
        ApiKey = string.IsNullOrWhiteSpace(model.ApiKey) ? null : model.ApiKey
    };

    public static List<DetectedServerViewModel> ToDetectedServerViewModels(this DetectAiServerResponseDto response) =>
        response.Suggestions.Select(x => new DetectedServerViewModel
        {
            ServerType = x.ServerType,
            DisplayName = x.DisplayName,
            BaseUrl = x.BaseUrl,
            Version = x.Version,
            ModelCount = x.ModelCount
        }).ToList();

    public static EditAiServersViewModel ToEditAiServersViewModel(this AiServerDto server) => new()
    {
        Id = server.Id,
        Name = server.Name,
        ServerType = server.ServerType,
        BaseUrl = server.BaseUrl,
        HasApiKey = server.HasApiKey,
        RequestTimeoutSeconds = server.RequestTimeoutSeconds,
        IsActive = server.IsActive,
        AllowModelManagement = server.AllowModelManagement,
        TypeDisplayName = server.TypeDisplayName,
        Status = server.ToServerStatusViewModel()
    };

    /// <summary>Et tomt felt beholder den gemte nøgle, en ny nøgle erstatter den, og afkrydsningen rydder den (connections.md regel 3).</summary>
    public static UpdateAiServerRequestDto ToUpdateAiServerRequestDto(this EditAiServersViewModel model) => new()
    {
        Name = model.Name,
        ServerType = model.ServerType,
        BaseUrl = model.BaseUrl ?? string.Empty,
        RequestTimeoutSeconds = model.RequestTimeoutSeconds,
        IsActive = model.IsActive,
        AllowModelManagement = model.AllowModelManagement,
        ApiKeyChange = model.ClearApiKey ? "Clear" : string.IsNullOrWhiteSpace(model.NewApiKey) ? "Keep" : "Replace",
        NewApiKey = model.ClearApiKey || string.IsNullOrWhiteSpace(model.NewApiKey) ? null : model.NewApiKey
    };

    public static DeleteAiServersViewModel ToDeleteAiServersViewModel(this AiServerDto server, string? error = null) => new()
    {
        Id = server.Id,
        Name = server.Name,
        TypeDisplayName = server.TypeDisplayName,
        BaseUrl = server.BaseUrl,
        Error = error
    };

    // GPU-profil. VRAM skrives i GB som på kortet (fx 16 for en V100 16 GB) og regnes som GiB, ligesom nvidia-smi.
    private const decimal Gib = 1024m * 1024 * 1024;

    private static readonly GpuPresetViewModel[] GpuPresets =
    [
        new() { Name = "NVIDIA V100", VramGb = 16 }, new() { Name = "NVIDIA V100 32GB", VramGb = 32 }, new() { Name = "NVIDIA T4", VramGb = 16 },
        new() { Name = "NVIDIA L4", VramGb = 24 }, new() { Name = "NVIDIA RTX 3060", VramGb = 12 }, new() { Name = "NVIDIA RTX 3090", VramGb = 24 },
        new() { Name = "NVIDIA RTX 4090", VramGb = 24 }, new() { Name = "NVIDIA RTX 5090", VramGb = 32 }, new() { Name = "NVIDIA RTX A6000", VramGb = 48 },
        new() { Name = "NVIDIA L40S", VramGb = 48 }, new() { Name = "NVIDIA A100 40GB", VramGb = 40 }, new() { Name = "NVIDIA A100 80GB", VramGb = 80 },
        new() { Name = "NVIDIA H100", VramGb = 80 }
    ];

    public static GpuAiServersViewModel ToGpuAiServersViewModel(this GpuProfileDto profile, AiServerDto server)
    {
        var model = new GpuAiServersViewModel
        {
            Id = server.Id,
            Gpus = profile.Gpus.Select(x => new GpuRowViewModel { Name = x.Name, VramGb = Math.Round(x.VramBytes / Gib, 2) }).ToList(),
            ReservedVramGb = Math.Round(profile.ReservedVramBytes / Gib, 2),
            KvCacheType = profile.KvCacheType,
            ParallelRequests = profile.ParallelRequests,
            SafetyMarginPercent = profile.SafetyMarginPercent
        };
        model.FillGpuOptions(server);
        return model;
    }

    /// <summary>Visningsfelterne og mindst to tomme rækker, så der kan tilføjes kort uden JavaScript.</summary>
    public static void FillGpuOptions(this GpuAiServersViewModel model, AiServerDto server)
    {
        model.ServerName = server.Name;
        model.TypeDisplayName = server.TypeDisplayName;
        model.Status = server.ToServerStatusViewModel();
        model.Presets = GpuPresets.ToList();
        model.KvCacheTypes =
        [
            new SelectListItem("f16 (standard)", "f16", model.KvCacheType == "f16"),
            new SelectListItem("q8_0 (halv størrelse)", "q8_0", model.KvCacheType == "q8_0"),
            new SelectListItem("q4_0 (en fjerdedel)", "q4_0", model.KvCacheType == "q4_0")
        ];
        while (model.Gpus.Count < 2 || !string.IsNullOrWhiteSpace(model.Gpus[^1].Name))
        {
            model.Gpus.Add(new GpuRowViewModel());
        }
    }

    public static UpdateGpuProfileRequestDto ToUpdateGpuProfileRequestDto(this GpuAiServersViewModel model) => new()
    {
        Gpus = model.Gpus
            .Where(x => !string.IsNullOrWhiteSpace(x.Name) && x.VramGb is > 0)
            .Select(x => new GpuDto { Name = x.Name!.Trim(), VramBytes = (long)(x.VramGb!.Value * Gib) })
            .ToList(),
        ReservedVramBytes = (long)(model.ReservedVramGb * Gib),
        KvCacheType = model.KvCacheType,
        ParallelRequests = model.ParallelRequests,
        SafetyMarginPercent = model.SafetyMarginPercent
    };

    // Modeller
    public static ModelsAiServersViewModel ToModelsAiServersViewModel(this ModelOverviewResponseDto overview, List<ModelOperationDto> operations,
        string? message, string? error)
    {
        var model = overview.Server.ToModelsAiServersViewModel(operations, message, error);
        var busy = operations.Where(IsActive).Select(x => x.ModelName).ToHashSet(StringComparer.Ordinal);
        model.LoadedModelsKnown = overview.LoadedModelsKnown;
        model.Models = overview.Models.Select(x =>
        {
            var capabilities = x.EnabledModel is { CapabilitiesSetManually: true } ? x.EnabledModel.Capabilities : x.ServerCapabilities;
            if (capabilities.Count == 0 && x.EnabledModel is not null)
            {
                capabilities = x.EnabledModel.Capabilities;
            }

            return new ServerModelViewModel
            {
                Name = x.Name,
                Details = string.Join(" · ", new[] { x.ParameterSize, x.Quantization, x.Family }.Where(y => !string.IsNullOrWhiteSpace(y))),
                SizeText = x.SizeBytes?.ToByteSizeDisplay() ?? "–",
                ContextText = ContextText(x.ContextLength),
                Capabilities = capabilities.Select(ToCapabilityViewModel).ToList(),
                CapabilitiesUnknown = capabilities.Count == 0,
                CapabilitiesSetManually = x.EnabledModel?.CapabilitiesSetManually == true,
                IsLoaded = x.IsLoaded,
                VramText = x.IsLoaded ? VramText(x.SizeVramBytes, x.LoadedSizeBytes) : null,
                EnabledModelId = x.EnabledModel?.Id,
                Busy = busy.Contains(x.Name)
            };
        }).ToList();
        model.OtherEnabledModels = overview.MissingEnabledModels.Select(ToEnabledModelViewModel).ToList();
        return model;
    }

    /// <summary>Siden, når serveren ikke svarer: kun de aktiverede modeller og operationerne.</summary>
    public static ModelsAiServersViewModel ToUnavailableModelsAiServersViewModel(this AiServerDto server, List<EnabledModelDto> enabled,
        List<ModelOperationDto> operations, string unavailable, string? message, string? error)
    {
        var model = server.ToModelsAiServersViewModel(operations, message, error);
        model.Unavailable = unavailable;
        model.OtherEnabledModels = enabled.Select(ToEnabledModelViewModel).ToList();
        return model;
    }

    private static ModelsAiServersViewModel ToModelsAiServersViewModel(this AiServerDto server, List<ModelOperationDto> operations, string? message, string? error) => new()
    {
        ServerId = server.Id,
        ServerName = server.Name,
        TypeDisplayName = server.TypeDisplayName,
        BaseUrl = server.BaseUrl,
        Status = server.ToServerStatusViewModel(),
        AllowModelManagement = server.AllowModelManagement,
        CanPull = server.Capabilities.Contains("PullModel"),
        CanUpdate = server.Capabilities.Contains("UpdateModel"),
        CanDelete = server.Capabilities.Contains("DeleteModel"),
        CanUnload = server.Capabilities.Contains("UnloadModel"),
        DownloadPlaceholder = DownloadHelp(server.ServerType).Placeholder,
        DownloadHint = DownloadHelp(server.ServerType).Hint,
        Operations = operations.Select(ToOperationViewModel).ToList(),
        AnyActiveOperation = operations.Any(IsActive),
        Message = message,
        Error = error
    };

    public static EnabledModelViewModel ToEnabledModelViewModel(this EnabledModelDto model) => new()
    {
        Id = model.Id,
        Name = model.Name,
        Capabilities = model.Capabilities.Select(ToCapabilityViewModel).ToList(),
        ContextText = ContextText(model.ContextLength)
    };

    public static EditModelAiServersViewModel ToEditModelAiServersViewModel(this EnabledModelDto model, AiServerDto server) => new()
    {
        Id = model.Id,
        ServerId = server.Id,
        ServerName = server.Name,
        ModelName = model.Name,
        ServerProvidesCapabilities = server.Capabilities.Contains("ModelDetails"),
        UseServerCapabilities = !model.CapabilitiesSetManually && server.Capabilities.Contains("ModelDetails"),
        SelectedCapabilities = model.Capabilities,
        ManualVramGb = model.ManualVramBytes is null ? null : Math.Round(model.ManualVramBytes.Value / 1_000_000_000m, 2),
        ManualKvKbPerToken = model.ManualKvBytesPerToken is null ? null : Math.Round(model.ManualKvBytesPerToken.Value / 1000m, 2),
        Options = CapabilityOptions(model.Capabilities),
        HasKvLayout = model.HasKvLayout,
        MeasuredText = MeasuredText(model)
    };

    private static string? MeasuredText(EnabledModelDto model) =>
        model is { MeasuredVramBytes: { } vram, MeasuredContextLength: { } context }
            ? $"{vram.ToByteSizeDisplay()} ved {ContextText(context)} tokens" + (model.MeasuredAt is { } at ? $" ({at.ToLocalDisplay()})" : string.Empty)
            : null;

    /// <summary>Fylder visningsfelterne igen, når formularen vises igen efter en fejl.</summary>
    public static void FillOptions(this EditModelAiServersViewModel model, EnabledModelDto enabled, AiServerDto server)
    {
        model.ServerId = server.Id;
        model.ServerName = server.Name;
        model.ModelName = enabled.Name;
        model.ServerProvidesCapabilities = server.Capabilities.Contains("ModelDetails");
        model.Options = CapabilityOptions(model.SelectedCapabilities);
        model.HasKvLayout = enabled.HasKvLayout;
        model.MeasuredText = MeasuredText(enabled);
    }

    public static UpdateEnabledModelRequestDto ToUpdateEnabledModelRequestDto(this EditModelAiServersViewModel model) => new()
    {
        UseServerCapabilities = model.UseServerCapabilities && model.ServerProvidesCapabilities,
        Capabilities = model.SelectedCapabilities,
        ManualVramBytes = model.ManualVramGb is null ? null : (long)(model.ManualVramGb.Value * 1_000_000_000m),
        ManualKvBytesPerToken = model.ManualKvKbPerToken is null ? null : (long)(model.ManualKvKbPerToken.Value * 1000m)
    };

    public static DeleteModelAiServersViewModel ToDeleteModelAiServersViewModel(this AiServerDto server, string modelName) => new()
    {
        ServerId = server.Id,
        ServerName = server.Name,
        ModelName = modelName
    };

    // Operationer
    public static OperationsAiServersViewModel ToOperationsAiServersViewModel(this List<ModelOperationDto> operations) => new()
    {
        Operations = operations.Select(ToOperationViewModel).ToList(),
        AnyActive = operations.Any(IsActive)
    };

    public static OperationViewModel ToOperationViewModel(this ModelOperationDto operation)
    {
        var active = IsActive(operation);
        int? percent = operation is { TotalBytes: > 0, CompletedBytes: not null }
            ? (int)Math.Clamp(Math.Round(operation.CompletedBytes.Value * 100.0 / operation.TotalBytes.Value), 0, 100)
            : null;
        return new OperationViewModel
        {
            Id = operation.Id,
            KindLabel = operation.Kind switch
            {
                "Download" => "Download",
                "Update" => "Opdatering",
                _ => "Sletning"
            },
            ModelName = operation.ModelName,
            StatusLabel = operation.CancelRequested && active ? "Annullerer" : operation.Status switch
            {
                "Queued" => "I kø",
                "Running" => "I gang",
                "Completed" => "Færdig",
                "Failed" => "Fejlet",
                _ => "Annulleret"
            },
            BadgeClass = operation.Status switch
            {
                "Running" or "Queued" => "badge-primary",
                "Completed" => "badge-success",
                "Failed" => "badge-danger",
                _ => string.Empty
            },
            StatusText = active ? StatusText(operation.StatusText) : null,
            Percent = active || operation.Status == "Completed" ? percent : null,
            ProgressText = active && operation is { TotalBytes: > 0, CompletedBytes: not null }
                ? $"{operation.CompletedBytes.Value.ToByteSizeDisplay()} af {operation.TotalBytes.Value.ToByteSizeDisplay()}"
                : null,
            IsActive = active,
            CanCancel = active && !operation.CancelRequested,
            Error = operation.Error,
            TimeText = (operation.FinishedAt ?? operation.StartedAt ?? operation.CreatedAt).ToLocalDisplay()
        };
    }

    private static bool IsActive(ModelOperationDto operation) => operation.Status is "Queued" or "Running";

    /// <summary>Eksempel og hjælp til download pr. servertype (værdien fra api's AiServerTypes).</summary>
    private static (string Placeholder, string Hint) DownloadHelp(string serverType) => serverType switch
    {
        "Ollama" => ("fx smollm2:135m eller hf.co/bruger/model:Q4_K_M",
            "Navnet står på modellens side på ollama.com/library eller Hugging Face. Fremdriften vises herunder."),
        "LmStudio" => ("fx ibm/granite-4-micro eller https://huggingface.co/bruger/model",
            "Navnet fra LM Studio's katalog eller et link til Hugging Face. Fremdriften vises herunder."),
        "LlamaCpp" => ("fx ggml-org/gemma-3-4b-it-GGUF:Q4_K_M",
            "Et repository med GGUF-filer på Hugging Face, evt. med kvantiseringen efter kolon. Fremdriften vises herunder."),
        "LocalAi" => ("fx localai@bert-embeddings eller huggingface://bruger/model",
            "Navnet fra LocalAI's galleri eller en adresse med ://. Fremdriften vises herunder."),
        "TabbyApi" => ("fx turboderp/Qwen2.5-VL-7B-Instruct-exl3:4.0bpw",
            "Et repository på Hugging Face, evt. med branchen efter kolon. TabbyAPI melder ingen fremdrift, så operationen står som i gang, til downloaden er færdig."),
        "Piper" => ("fx da_DK-talesyntese-medium",
            "Stemmens navn fra Pipers liste over stemmer: sprog, navn og kvalitet (x_low, low, medium eller high). Stemmen hentes fra sherpa-onnx på GitHub og pakkes ud i appen. Fremdriften vises herunder."),
        "SherpaAsr" => ("fx sherpa-onnx-whisper-turbo",
            "Modellens navn i sherpa-onnx' udgivelse asr-models, uden .tar.bz2, fx sherpa-onnx-whisper-turbo (hurtig nok til en samtale på en server med mange kerner), sherpa-onnx-whisper-large-v3 (mest præcis, til mødernes Transskription) eller sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8 (hurtig, også på en svag processor). Modellen hentes fra GitHub (flere hundrede MB) og pakkes ud i appen sammen med Silero VAD. Fremdriften vises herunder."),
        _ => ("Modellens navn", "Navnet, som serveren kender modellen under. Fremdriften vises herunder.")
    };

    /// <summary>Statustekster fra servernes downloads på dansk (Ollama har sine egne trin).</summary>
    private static string? StatusText(string? status) => status switch
    {
        null or "" => null,
        "downloading" => "Henter filer",
        "extracting" => "Pakker ud",
        "paused" => "Sat på pause",
        "pulling manifest" => "Henter manifest",
        "verifying sha256 digest" => "Kontrollerer filerne",
        "writing manifest" => "Skriver manifest",
        "removing any unused layers" => "Rydder op",
        "success" => "Færdig",
        _ when status.StartsWith("pulling ", StringComparison.Ordinal) => "Henter filer",
        _ => status
    };

    private static CapabilityViewModel ToCapabilityViewModel(string value)
    {
        var known = KnownCapabilities.FirstOrDefault(x => x.Value == value);
        return new CapabilityViewModel { Value = value, Label = known.Label ?? value };
    }

    private static List<CapabilityOptionViewModel> CapabilityOptions(List<string> selected) =>
        KnownCapabilities.Select(x => new CapabilityOptionViewModel { Value = x.Value, Label = x.Label, Hint = x.Hint, Selected = selected.Contains(x.Value) })
            .ToList();

    /// <summary>Kontekstvinduet i tokens, fx "256 k" (262.144) eller "512".</summary>
    private static string? ContextText(int? tokens) =>
        tokens is null ? null : tokens.Value >= 1024 ? $"{tokens.Value / 1024} k" : tokens.Value.ToString();

    /// <summary>"515,8 MB i VRAM", eller "4,1 GB i VRAM, 1,2 GB i RAM", når en del ligger i RAM.</summary>
    private static string VramText(long? vram, long? size)
    {
        if (vram is null)
        {
            return "Indlæst";
        }

        var text = $"{vram.Value.ToByteSizeDisplay()} i VRAM";
        return size is not null && size > vram ? $"{text}, {(size.Value - vram.Value).ToByteSizeDisplay()} i RAM" : text;
    }
}
