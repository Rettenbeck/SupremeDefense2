// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using System.Text;
using SD2.Rules;

namespace SD2.Tests;

public sealed class RulesCliTests
{
    [Fact]
    public void DemoUsesEmbeddedRulesAndRoundtripIsRepeatable()
    {
        var a = Invoke("--rules-demo");
        Assert.Equal(0,a.Exit);
        Assert.Empty(a.Error);
        Assert.EndsWith("SD2_RULES_PASS"+Environment.NewLine,a.Output);
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal(a,Invoke("--rules-demo"));
        }
        finally { CultureInfo.CurrentCulture = previous; }
        Assert.Contains("roundtrip_tick_hashes=31/31",a.Output);
        // Independently calculated from the source fixtures by rules-oracle.py.
        Assert.Contains("default_rules_sha256=da0e91b36c534228a4527af473ceeb9b2723065c04b298196b17028787d4664d",a.Output);
        Assert.Contains("patch_AB_rules_sha256=eb0ada4f49dd3871ed1be638b7064e63c1920440afe10ec07cfde26e6619c239",a.Output);
        Assert.Contains("patch_BA_rules_sha256=b291a4b2bbdda1215b3a03c34e4773dda7412dd8830a9a03ee9ebdb803f6ddc6",a.Output);
        Assert.Contains("rules_state_hash_0=8d183c33ee82b4034e0dcf4eb3c095044e4dcda51ebbf9b1f97c469d04603690",a.Output);
        Assert.Contains("rules_state_hash_30=af3785c119497df49ad2971a4e6d8a8c50e913e39c97946d2a91ffe9b0e138c6",a.Output);

    }

    [Fact]
    public void ExportEditReimportAndRunDoNotOverwriteExistingFiles()
    {
        string directory = Path.Combine(Path.GetTempPath(), "sd2-rules-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string original = Path.Combine(directory,"rules.json");
            string patch = Path.Combine(directory,"patch.json");
            string effective = Path.Combine(directory,"effective.json");
            string schema = Path.Combine(directory,"rules.schema.json");
            Assert.Equal(0,Invoke("--rules-export",original).Exit);
            Assert.Equal(0,Invoke("--rules-schema",schema).Exit);
            byte[] baseline = File.ReadAllBytes(original);
            Assert.Equal(RulesLoader.LoadDefault().RulesHash, RulesLoader.Load(baseline).RulesHash);
            Assert.Equal(1,Invoke("--rules-export",original).Exit);
            Assert.Equal(baseline,File.ReadAllBytes(original));
            File.WriteAllText(patch,"""{"entities":{"core:fixture_agent":{"components":{"core:motion":{"velocityX":"7.5"}}}}}""",new UTF8Encoding(false));
            Assert.Equal(0,Invoke("--rules-export",effective,"--base",original,"--patch",patch).Exit);
            var (exit,output,error) = Invoke("--rules-run","core:fixture_agent","--base",effective);
            Assert.Equal(0,exit);
            Assert.Empty(error);
            Assert.Contains("position=107.5,198.999999",output);
            var invalid = Path.Combine(directory,"invalid.json");
            File.WriteAllText(patch,"""{"entities":{"core:fixture_agent":{"components":{"core:motion":{"velocityX":"too fast"}}}}}""");
            var failure = Invoke("--rules-export",invalid,"--base",original,"--patch",patch);
            Assert.Equal(1,failure.Exit);
            Assert.Contains("/entities/core:fixture_agent/components/core:motion/velocityX",failure.Error);
            Assert.False(File.Exists(invalid));
            Assert.Equal(1,Invoke("--rules-check","--base",invalid).Exit);
        }
        finally { Directory.Delete(directory,true); }
    }

    [Theory]
    [InlineData("--rules-demo extra")]
    [InlineData("--rules-check --base")]
    [InlineData("--rules-check --patch a --base b")]
    [InlineData("--rules-schema")]
    [InlineData("--rules-run invalid")]
    [InlineData("--rules-export")]
    [InlineData("--rules-unknown")]
    public void BadArgumentsDoNotRun(string args)
    {
        var result=Invoke(args.Split(' '));
        Assert.Equal(2,result.Exit);
        Assert.Empty(result.Output);
    }

    private static (int Exit,string Output,string Error) Invoke(params string[] args)
    {
        using var output=new StringWriter(CultureInfo.InvariantCulture);
        using var error=new StringWriter(CultureInfo.InvariantCulture);
        int exit=Headless.Program.Run(args,output,error);
        return (exit,output.ToString(),error.ToString());
    }
}
