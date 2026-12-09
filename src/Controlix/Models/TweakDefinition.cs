namespace Controlix.Models;

public sealed record TweakDefinition(
    string Id,
    string Name,
    string Description,
    string RegistryPath,
    string ValueName,
    object EnabledValue,
    object DisabledValue,
    string ValueKind,
    string RestartNote);

public sealed record TweakSnapshot(
    bool Existed,
    string ValueKind,
    string? Value);
