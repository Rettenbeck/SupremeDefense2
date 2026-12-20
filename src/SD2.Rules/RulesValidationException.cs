// SPDX-License-Identifier: Apache-2.0
namespace SD2.Rules;

public enum RulesError
{
    InvalidJson, DuplicateKey, InvalidNumber, LimitExceeded, InvalidShape,
    MissingField, UnknownField, InvalidId, UnsupportedSchema, ProtectedField,
    UnknownComponent, InvalidValue, UnknownDefinition, DefinitionCycle
}

/// <summary>Expected data errors include a stable code and JSON pointer.
/// Source is base, patch[n], or effective (after ordered merge).</summary>
public sealed class RulesValidationException(RulesError code, string source, string path, string detail)
    : Exception($"{code} at {source}{(path.Length == 0 ? "/" : path)}: {detail}")
{
    public RulesError Code { get; } = code;
    public string DocumentSource { get; } = source;
    public string Path { get; } = path;
}
