using Godot;
using SD2.Experiments.Runtime;
using System;

public partial class Main : Node
{
    public override void _Ready()
    {
        string fingerprint = Probe.Fingerprint();
        string ecsHash = Probe.ArchFingerprint();
        GD.Print($"SD2_PROBE_HASH={fingerprint}");
        GD.Print($"SD2_ARCH_HASH={ecsHash}");
        if (fingerprint != ecsHash)
        {
            GD.PushError("ECS hash mismatch");
            GetTree().Quit(1);
            return;
        }
        if (Array.Exists(OS.GetCmdlineUserArgs(), arg => arg == "--smoke"))
        {
            GetTree().Quit();
            return;
        }

        var label = new Label
        {
            Text = $"SD2 – T01 Runtime Proof\n\nIndependent .NET assembly + Arch + embedded Rules\n\nSHA-256:\n{fingerprint}\n\nThis is a technical probe, not the game.",
            Position = new Vector2(30, 30)
        };
        AddChild(label);
    }
}
