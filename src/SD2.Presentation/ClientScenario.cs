// SPDX-License-Identifier: Apache-2.0
using System.Security.Cryptography;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Rules;
using SD2.Session;
using SD2.Simulation;

namespace SD2.Presentation;

/// <summary>Temporary integration scenario, not gameplay or a map format.
/// The spatial entities and all movement/costs belong to the production ECS.</summary>
public static class ClientScenario
{
    public const int Extent = 4096;
    public const int LastTick = 600;
    public const int AgentCount = 1024;
    public const ulong Seed = 42;
    public static EntityId Player => new(2);
    public static ParticipantId Participant => new(1);
    private static Vec2 At(long x,long y) => new(Fixed6.FromInt64(x),Fixed6.FromInt64(y));
    private static DefinitionId D(string id) => DefinitionId.Parse(id);

    public static RulesPackage Rules() => RulesLoader.LoadDefault("""
    {"entities":{
      "view:controller":{"components":{"core:kind":{"value":"player"},"core:wallet":{"balances":{"core:gold":"120","core:energy":"9"}}},"children":[]},
      "view:gate":{"components":{"core:kind":{"value":"tower"},"core:position":{"x":"0","y":"0"},"core:deploy":{"definition":"core:fixture_tower","permission":"owner","costs":{"core:gold":"40","core:energy":"3"}}},"children":[]},
      "view:east":{"components":{"core:kind":{"value":"generic"},"core:position":{"x":"0","y":"0"},"core:motion":{"velocityX":"24.000001","velocityY":"1.000001"}},"children":[]},
      "view:west":{"components":{"core:kind":{"value":"generic"},"core:position":{"x":"0","y":"0"},"core:motion":{"velocityX":"-24.000001","velocityY":"-1.000001"}},"children":[]}
    }}
    """u8.ToArray());

    public static DefinitionSpawn[] Roots()
    {
        var roots = new List<DefinitionSpawn>
        {
            new(D("core:team")), new(D("view:controller"), Team:new EntityId(1)),
            new(D("view:gate"),At(512,512),Player), new(D("view:gate"),At(3584,3584),Player)
        };
        for(int sy=0; sy<4; sy++)
        for(int sx=0; sx<4; sx++)
        {
            int ox=sx*1024, oy=sy*1024;
            roots.Add(new(D("core:fixture_tower"),At(ox+512,oy+720),Player));
            bool east=sx%2==0;
            for(int y=0;y<8;y++)
            for(int x=0;x<8;x++)
                roots.Add(new(D(east?"view:east":"view:west"),At(ox+(east?210:814)+(east?1:-1)*x*22,oy+220+y*22)));
        }
        return roots.ToArray();
    }

    public static DeployDefinitionCommand? CommandAt(ulong tick) => tick switch
    {
        30 => new(Player,new EntityId(3),At(120,72)),
        180 => new(Player,new EntityId(4),At(-120,-72)),
        300 => new(Player,new EntityId(3),At(120,144)),
        450 => new(Player,new EntityId(4),At(-120,-144)),
        _ => null
    };
    public static CommandError ExpectedError(ulong tick) => tick==450?CommandError.InsufficientResources:CommandError.None;
    public static LocalSession Start() => LocalSession.Start(Seed,Rules(),Roots(),[new(Participant,Player)],Participant);
    public static SimulationMatch StartReference() => SimulationMatch.StartCommandMatch(Seed,Rules(),Roots());

    public static void CheckStep(StepResult step)
    {
        if(!step.Committed) throw new InvalidOperationException("Integration tick not committed.");
        var tick=step.Frame.Tick.Value;
        if(CommandAt(tick) is null)
        {
            if(step.Commands.Count!=0) throw new InvalidOperationException("Unexpected receipt.");
        }
        else if(step.Commands.Count!=1 || step.Commands[0].Error!=ExpectedError(tick))
            throw new InvalidOperationException("Unexpected integration command receipt.");
    }

    // Independent adapter: headless sends canonical typed batches directly to
    // SimulationMatch, while graphical client sends requests through LocalSession.
    public static void WriteReference(TextWriter output)
    {
        using var match=StartReference();
        using var chain=new BoundaryChain(output);
        chain.Add(match.CurrentFrame);
        for(ulong t=1;t<=LastTick;t++)
        {
            var tick=new Tick(t);
            var step=match.Step(CommandAt(t) is { } c
                ?new CommandBatch(tick,[new(1,c)]):CommandBatch.Empty(tick));
            CheckStep(step);
            chain.Add(step.Frame);
        }
        chain.Finish();
    }
}

/// <summary>One committed boundary at a time; hash stream is diagnostic only.</summary>
public sealed class BoundaryChain(TextWriter output) : IDisposable
{
    private readonly IncrementalHash hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private ulong next;
    private bool finished;
    public void Add(SimulationFrame frame)
    {
        if(finished||frame.Tick.Value!=next) throw new InvalidOperationException("Nonconsecutive diagnostic boundary.");
        output.WriteLine(frame.Tick+"="+frame.StateHash);
        hash.AppendData(Convert.FromHexString(frame.StateHash)); next++;
    }
    public void Finish()
    {
        if(finished||next!=ClientScenario.LastTick+1UL) throw new InvalidOperationException("Incomplete diagnostic chain.");
        finished=true;
        output.WriteLine("chain_sha256="+Convert.ToHexStringLower(hash.GetHashAndReset()));
        output.WriteLine("SD2_CLIENT_CHAIN_PASS");
    }
    public void Dispose()=>hash.Dispose();
}

/// <summary>Owns the local session; UI gets committed frames only. No Godot dependencies.</summary>
public sealed class ClientScenarioSession : IDisposable
{
    private readonly LocalSession session=ClientScenario.Start();
    private ulong sequence;
    public SimulationFrame Current => session.CurrentFrame;
    public SimulationFrame Previous { get; private set; }
    public bool Paused => session.IsPaused;
    public bool Complete => Current.Tick.Value>=ClientScenario.LastTick;
    public CommandReceipt? LastReceipt { get; private set; }
    public ClientScenarioSession()=>Previous=Current;
    public bool SetPaused(bool paused)=>session.SetPaused(ClientScenario.Participant,paused)==SessionError.None;
    public bool Advance()
    {
        if(Paused||Complete)return false;
        var before=Current;
        var next=before.Tick.Next();
        if(ClientScenario.CommandAt(next.Value) is {} c)
        {
            var r=session.Submit(ClientScenario.Participant,new DeployRequest(++sequence,next,c.ActingPlayer,c.Source,c.Offset));
            if(!r.Accepted)throw new InvalidOperationException("Integration request not admitted: "+r.Error);
        }
        var result=session.Advance();
        if(!result.Committed)throw new InvalidOperationException("Integration session step failed.");
        ClientScenario.CheckStep(result.Result!);
        Previous=before;
        if(result.Result!.Commands.Count>0)LastReceipt=result.Result.Commands[0];
        return true;
    }
    public void Dispose()=>session.Dispose();
}
