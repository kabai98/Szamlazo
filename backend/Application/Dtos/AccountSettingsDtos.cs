using Szamlazo.Domain.Enums;

namespace Szamlazo.Application.Dtos;

public sealed record AccountSettingsDto(string DefaultCategory, StartPage StartPage, bool KeepOriginalFiles = false);
public sealed record AccountSettingsInput(string? DefaultCategory, StartPage? StartPage, bool? KeepOriginalFiles = null);
