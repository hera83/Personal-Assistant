using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.UserSettings.Dtos;

namespace api.Repositories.UserSettings.Mappers;

public static class UserSettingMapper
{
    public static readonly Expression<Func<UserSetting, UserSettingDto>> ToDtoExpression = x => new UserSettingDto
    {
        UserId = x.UserId,
        AssistantName = x.AssistantName,
        WakeWord = x.WakeWord,
        Soul = x.Soul,
        SaveConversationHistory = x.SaveConversationHistory,
        LearningAndMemory = x.LearningAndMemory,
        UseDocumentsInAnswers = x.UseDocumentsInAnswers,
        Theme = x.Theme,
        Voice = x.Voice,
        SpeechRate = x.SpeechRate,
        RetranscribeMode = x.RetranscribeMode,
        LiveSuggestionMinutes = x.LiveSuggestionMinutes,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<UserSetting, UserSettingDto> CompiledToDto = ToDtoExpression.Compile();

    public static UserSettingDto ToDto(this UserSetting entity) => CompiledToDto(entity);

    /// <summary>Standardværdierne for en bruger, der ikke har gemt nogen indstillinger.</summary>
    public static UserSettingDto Defaults(Guid userId) => new()
    {
        UserId = userId,
        AssistantName = UserSettingDefaults.AssistantName,
        Soul = UserSettingDefaults.Soul,
        SaveConversationHistory = true,
        LearningAndMemory = true,
        UseDocumentsInAnswers = true,
        Theme = UserSettingDefaults.Theme,
        SpeechRate = UserSettingDefaults.SpeechRate,
        RetranscribeMode = UserSettingDefaults.RetranscribeMode,
        LiveSuggestionMinutes = UserSettingDefaults.LiveSuggestionMinutes
    };

    public static UserSetting ToEntity(this SaveUserSettingDto dto, Guid userId)
    {
        var entity = new UserSetting { UserId = userId };
        dto.ApplyTo(entity);
        return entity;
    }

    public static void ApplyTo(this SaveUserSettingDto dto, UserSetting entity)
    {
        entity.AssistantName = dto.AssistantName;
        entity.WakeWord = dto.WakeWord;
        entity.Soul = dto.Soul;
        entity.SaveConversationHistory = dto.SaveConversationHistory;
        entity.LearningAndMemory = dto.LearningAndMemory;
        entity.UseDocumentsInAnswers = dto.UseDocumentsInAnswers;
        entity.Theme = dto.Theme;
        entity.Voice = dto.Voice;
        entity.SpeechRate = dto.SpeechRate;
        entity.RetranscribeMode = dto.RetranscribeMode;
        entity.LiveSuggestionMinutes = dto.LiveSuggestionMinutes;
    }
}
