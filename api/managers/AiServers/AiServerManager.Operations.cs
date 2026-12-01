using System.Text.RegularExpressions;
using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Managers.AiServers.Dtos;
using api.Managers.Notifications;
using api.Repositories.ModelOperations.Dtos;

namespace api.Managers.AiServers;

public partial class AiServerManager
{
    /// <summary>Modelnavne som "gemma4:12b", "library/qwen3.5:9b" og "hf.co/bruger/model:Q4_K_M".</summary>
    private static readonly Regex ModelNamePattern = new(@"^[A-Za-z0-9][A-Za-z0-9._:/@+-]{0,299}$", RegexOptions.Compiled);

    /// <summary>Fremdriften gemmes højst så ofte, medmindre statusteksten skifter.</summary>
    private static readonly TimeSpan ProgressInterval = TimeSpan.FromMilliseconds(500);

    private const int RecentOperations = 20;

    public async Task<StartOperationResultDto> StartOperationAsync(Guid serverId, StartModelOperationDto dto, CancellationToken cancellationToken = default)
    {
        var target = await ConnectAsync(serverId, cancellationToken);
        if (target is null)
        {
            return Started(StartOperationOutcome.ServerNotFound);
        }

        // Modeladministration kræver flaget på serveren og en adapter, der kan handlingen (aiservers.md regel 10).
        if (!target.AllowModelManagement)
        {
            return Started(StartOperationOutcome.ManagementDisabled);
        }

        var required = dto.Kind switch
        {
            ModelOperationKind.Download => AiServerCapabilities.PullModel,
            ModelOperationKind.Update => AiServerCapabilities.UpdateModel,
            _ => AiServerCapabilities.DeleteModel
        };
        if (!target.Can(required))
        {
            return Started(StartOperationOutcome.NotSupported);
        }

        var name = dto.ModelName.Trim();
        if (!ModelNamePattern.IsMatch(name))
        {
            return Started(StartOperationOutcome.InvalidModelName);
        }

        if (dto.Kind == ModelOperationKind.Delete)
        {
            if (!string.Equals(dto.ConfirmModelName?.Trim(), name, StringComparison.Ordinal))
            {
                return Started(StartOperationOutcome.ConfirmationMismatch);
            }

            if (await aiServerModels.FindAsync(serverId, name, cancellationToken) is not null)
            {
                return Started(StartOperationOutcome.ModelEnabled);
            }
        }

        if (dto.Kind != ModelOperationKind.Download && target.Can(AiServerCapabilities.ListModels))
        {
            var models = await target.Adapter.ListModelsAsync(target.Connection, cancellationToken);
            if (models.All(x => x.Name != name))
            {
                return Started(StartOperationOutcome.ModelNotOnServer);
            }
        }

        if (await modelOperations.HasActiveAsync(serverId, name, cancellationToken))
        {
            return Started(StartOperationOutcome.AlreadyActive);
        }

        var operation = await modelOperations.CreateAsync(new CreateModelOperationDto
        {
            AiServerId = serverId,
            Kind = dto.Kind,
            ModelName = name,
            RequestedByUserId = dto.RequestedByUserId
        }, cancellationToken);
        return new StartOperationResultDto { Outcome = StartOperationOutcome.Success, Operation = operation };
    }

    public async Task<List<ModelOperationDto>?> GetOperationsAsync(Guid serverId, CancellationToken cancellationToken = default) =>
        await aiServers.GetByIdAsync(serverId, cancellationToken) is null
            ? null
            : await modelOperations.GetForServerAsync(serverId, RecentOperations, cancellationToken);

    public Task<bool> CancelOperationAsync(Guid operationId, CancellationToken cancellationToken = default) =>
        modelOperations.RequestCancelAsync(operationId, cancellationToken);

    public Task<int> FailInterruptedOperationsAsync(CancellationToken cancellationToken = default) =>
        modelOperations.FailInterruptedAsync("api blev stoppet, mens operationen kørte. Start den igen.", cancellationToken);

    public Task<List<ModelOperationDto>> GetQueuedOperationsAsync(CancellationToken cancellationToken = default) =>
        modelOperations.GetQueuedAsync(cancellationToken);

    public Task<List<Guid>> GetCancelRequestedOperationIdsAsync(CancellationToken cancellationToken = default) =>
        modelOperations.GetCancelRequestedRunningIdsAsync(cancellationToken);

    public async Task RunOperationAsync(Guid operationId, CancellationToken cancellationToken = default)
    {
        var operation = await modelOperations.GetByIdAsync(operationId, cancellationToken);
        if (operation is null || !await modelOperations.MarkRunningAsync(operationId, cancellationToken))
        {
            return;
        }

        var target = await ConnectAsync(operation.AiServerId, cancellationToken);
        if (target is null)
        {
            await FinishAsync(operation, ModelOperationStatus.Failed, "Serveren findes ikke længere.", cancellationToken);
            return;
        }

        // Flaget kan være slået fra, mens operationen stod i kø.
        if (!target.AllowModelManagement)
        {
            await FinishAsync(operation, ModelOperationStatus.Failed, "Tillad modeladministration er slået fra på serveren.", cancellationToken);
            return;
        }

        if (operation.Kind == ModelOperationKind.Delete)
        {
            // Modellen kan være aktiveret, mens operationen stod i kø (aiservers.md regel 10).
            if (await aiServerModels.FindAsync(operation.AiServerId, operation.ModelName, cancellationToken) is not null)
            {
                await modelOperations.FinishAsync(operationId, ModelOperationStatus.Failed,
                    "Modellen er aktiveret i appen. Deaktivér den, før den slettes.", cancellationToken);
                return;
            }

            await target.Adapter.DeleteModelAsync(target.Connection, operation.ModelName, cancellationToken);
            await modelOperations.FinishAsync(operationId, ModelOperationStatus.Completed, null, cancellationToken);
            return;
        }

        // Download og opdatering: samme kald. Fremdriften gemmes løbende, så siden kan vise den.
        var done = false;
        string? lastStatus = null;
        var lastWrite = DateTime.MinValue;
        await foreach (var progress in target.Adapter.PullModelAsync(target.Connection, operation.ModelName, cancellationToken))
        {
            done |= progress.Done;
            var now = DateTime.UtcNow;
            if (progress.Status != lastStatus || progress.Done || now - lastWrite >= ProgressInterval)
            {
                await modelOperations.UpdateProgressAsync(operationId, progress.Status, progress.CompletedBytes, progress.TotalBytes, cancellationToken);
                lastStatus = progress.Status;
                lastWrite = now;
            }
        }

        await FinishAsync(operation,
            done ? ModelOperationStatus.Completed : ModelOperationStatus.Failed,
            done ? null : "Serveren afsluttede overførslen, før modellen var hentet.",
            cancellationToken);
    }

    public async Task MarkOperationFailedAsync(Guid operationId, string error, CancellationToken cancellationToken = default)
    {
        var operation = await modelOperations.GetByIdAsync(operationId, cancellationToken);
        if (operation is null)
        {
            await modelOperations.FinishAsync(operationId, ModelOperationStatus.Failed, error, cancellationToken);
            return;
        }

        await FinishAsync(operation, ModelOperationStatus.Failed, error, cancellationToken);
    }

    public Task MarkOperationCancelledAsync(Guid operationId, CancellationToken cancellationToken = default) =>
        modelOperations.FinishAsync(operationId, ModelOperationStatus.Cancelled, null, cancellationToken);

    private static StartOperationResultDto Started(StartOperationOutcome outcome) => new() { Outcome = outcome };

    /// <summary>
    /// Afslutter operationen. En hentning eller opdatering, der er færdig eller fejlet, giver en notifikation (step 19) til administratoren, der
    /// startede den, ellers til alle administratorer. Sletninger og annulleringer giver ingen.
    /// </summary>
    private async Task FinishAsync(ModelOperationDto operation, ModelOperationStatus status, string? error, CancellationToken cancellationToken)
    {
        // Notifikationen før status, så den findes, når siden ser operationen som færdig. Nøglen mod dubletter gør det sikkert at prøve igen.
        if (operation.Kind != ModelOperationKind.Delete && status is ModelOperationStatus.Completed or ModelOperationStatus.Failed)
        {
            var server = await aiServers.GetByIdAsync(operation.AiServerId, cancellationToken);
            await notifications.CreateAsync(NotificationTexts.ModelOperation(operation.Id, operation.AiServerId, server?.Name ?? "serveren", operation.ModelName,
                operation.Kind, status == ModelOperationStatus.Completed, error, operation.RequestedByUserId), cancellationToken);
        }

        await modelOperations.FinishAsync(operation.Id, status, error, cancellationToken);
    }
}
