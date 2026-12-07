using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.People;

namespace web.Services.AssistantApi;

/// <summary>Personregistret (api's PeopleController, step 73) til siden Personregister og sletningen under Indstillinger → Privatliv og data.</summary>
public partial class AssistantApiService
{
    public Task<ApiResult<PeopleOverviewDto>> GetPeopleAsync(CancellationToken cancellationToken = default) =>
        SendAsync<PeopleOverviewDto>(HttpMethod.Get, "People/GetAll", null, cancellationToken);

    public Task<ApiResult<PersonDetailsDto>> GetPersonAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<PersonDetailsDto>(HttpMethod.Get, $"People/GetById/{id}", null, cancellationToken);

    public Task<ApiResult<PersonDetailsDto>> CreatePersonAsync(CreatePersonRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<PersonDetailsDto>(HttpMethod.Post, "People/Create", request, cancellationToken);

    public Task<ApiResult<PersonDetailsDto>> UpdatePersonAsync(Guid id, UpdatePersonRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<PersonDetailsDto>(HttpMethod.Put, $"People/Update/{id}", request, cancellationToken);

    public async Task<ApiResult> DeletePersonAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"People/Delete/{id}", null, cancellationToken);

    public Task<ApiResult<PersonFactDto>> AddPersonFactAsync(Guid id, PersonFactRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<PersonFactDto>(HttpMethod.Post, $"People/AddFact/{id}", request, cancellationToken);

    public Task<ApiResult<PersonFactDto>> UpdatePersonFactAsync(Guid id, Guid factId, PersonFactRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<PersonFactDto>(HttpMethod.Put, $"People/UpdateFact/{id}/{factId}", request, cancellationToken);

    public async Task<ApiResult> DeletePersonFactAsync(Guid id, Guid factId, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"People/DeleteFact/{id}/{factId}", null, cancellationToken);

    public Task<ApiResult<PersonRelationDto>> AddPersonRelationAsync(Guid id, AddPersonRelationRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<PersonRelationDto>(HttpMethod.Post, $"People/AddRelation/{id}", request, cancellationToken);

    public async Task<ApiResult> DeletePersonRelationAsync(Guid id, Guid relationId, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"People/DeleteRelation/{id}/{relationId}", null, cancellationToken);

    public Task<ApiResult<DeleteAllPeopleResponseDto>> DeleteAllPeopleAsync(CancellationToken cancellationToken = default) =>
        SendAsync<DeleteAllPeopleResponseDto>(HttpMethod.Delete, "People/DeleteAll", null, cancellationToken);
}
