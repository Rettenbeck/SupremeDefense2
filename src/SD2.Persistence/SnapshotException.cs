// SPDX-License-Identifier: Apache-2.0
namespace SD2.Persistence;

public enum SnapshotError
{
    InvalidJson, DuplicateKey, LimitExceeded, InvalidShape, InvalidValue, UnknownField,
    UnsupportedFormat, IncompatibleSimulation, UnsupportedMods, RulesInvalid, RulesHashMismatch,
    UnknownComponent, InvalidState, StateHashMismatch, NoRules
}

public sealed class SnapshotException(SnapshotError error, string path, string message)
    : InvalidOperationException($"{error} at {(path.Length == 0 ? "/" : path)}: {message}")
{
    public SnapshotError Error { get; } = error;
    public string Path { get; } = path;
}
