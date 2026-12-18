using SD2.Experiments.Runtime;
string pure = Probe.Fingerprint(), ecs = Probe.ArchFingerprint();
Console.WriteLine($"SD2_PROBE_HASH={pure}");
Console.WriteLine($"SD2_ARCH_HASH={ecs}");
if (pure != ecs) throw new InvalidOperationException("ECS hash mismatch");
