// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using System.Security.Cryptography;

namespace SD2.Tests;

public sealed class FoundationValidationTests
{
    [Theory]
    [InlineData("42", "149b932646a6ab2319d2d5c89b185668212ac53067380ec03709d194fa2ec5ff")]
    [InlineData("99", "0cf3a7fcd27a19bbb566e8d7841d4a8683726c363c5988cde700e84e348c561b")]
    public void Full600TickChainMatchesIndependentOracleInBothInsertionOrders(string seed, string expected)
    {
        var forward = Invoke("--chain", "--seed", seed);
        Assert.Equal(0, forward.Exit);
        Assert.Empty(forward.Error);
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal(forward, Invoke("--chain", "--seed", seed, "--reverse"));
        }
        finally { CultureInfo.CurrentCulture = previous; }

        string[] lines = forward.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(606, lines.Length); // heading, seed, metadata, S0..S600, digest, marker
        using var chain = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int tick = 0; tick <= 600; tick++)
        {
            var fields = lines[tick + 3].Split('=');
            Assert.Equal(tick.ToString(CultureInfo.InvariantCulture), fields[0]);
            Assert.Equal(64, fields[1].Length);
            chain.AppendData(Convert.FromHexString(fields[1]));
        }
        Assert.Equal(expected, Convert.ToHexStringLower(chain.GetHashAndReset()));
        Assert.Equal("chain_sha256=" + expected, lines[^2]);
        Assert.Equal("SD2_CHAIN_PASS", lines[^1]);
    }

    [Fact]
    public void InterleavedWorldsAndExactFirstDivergentTickAreChecked()
    {
        var first = Invoke("--verify");
        Assert.Equal(0, first.Exit);
        Assert.Empty(first.Error);
        Assert.Equal(first, Invoke("--verify"));
        Assert.Contains("hashes_compared=601", first.Output);
        Assert.Contains("insertion_order=forward_vs_reverse,identical", first.Output);
        Assert.Contains("different_seed=all_boundaries_differ", first.Output);
        Assert.Contains("first_divergent_tick=31", first.Output);
        Assert.Contains("field_diff=entities[74].sd2.position.x.raw:101033334->101033335", first.Output);
        Assert.EndsWith("SD2_VERIFY_PASS" + Environment.NewLine, first.Output);
    }

    [Fact]
    public void ChainAcceptsFullUnsignedSeedRange()
    {
        var a = Invoke("--chain", "--seed", "18446744073709551615");
        Assert.Equal(0, a.Exit);
        Assert.Empty(a.Error);
        Assert.Equal(a, Invoke("--chain", "--seed", "18446744073709551615", "--reverse"));
        Assert.NotEqual(a.Output, Invoke("--chain", "--seed", "0").Output);
    }

    [Theory]
    [InlineData("--chain --seed")]
    [InlineData("--chain --seed -1")]
    [InlineData("--chain --seed 18446744073709551616")]
    [InlineData("--chain --reverse --reverse")]
    [InlineData("--chain --reverse --seed 42")]
    [InlineData("--chain --foo")]
    [InlineData("--verify --reverse")]
    [InlineData("--validate --json")]
    [InlineData("--bench --json --json")]
    [InlineData("--bench --reverse --json")]
    public void InvalidDiagnosticArgumentsFailBeforeAnySimulation(string args)
    {
        var result = Invoke(args.Split(' '));
        Assert.Equal(2, result.Exit);
        Assert.NotEmpty(result.Error);
        Assert.Empty(result.Output);
    }

    private static (int Exit, string Output, string Error) Invoke(params string[] args)
    {
        using var output = new StringWriter(CultureInfo.InvariantCulture);
        using var error = new StringWriter(CultureInfo.InvariantCulture);
        return (Headless.Program.Run(args, output, error), output.ToString(), error.ToString());
    }
}
