using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Reflection.PortableExecutable;

namespace SD2.Release;
internal sealed record Entry(string Path,long Bytes,string Sha256);
internal sealed record Manifest(int Schema,string Kind,string Version,string Commit,string Target,string Sdk,string Engine,string Runtime,
    string Scope,Entry[] Files);
internal static class Archive
{
    internal const string ManifestName="release-manifest.json";
    private const long Limit=1024L*1024*1024;
    private const long Single=512L*1024*1024;
    private static readonly DateTimeOffset Stamp=new(2000,1,1,0,0,0,TimeSpan.Zero);
    private static readonly JsonSerializerOptions Json=new(){WriteIndented=true,PropertyNamingPolicy=JsonNamingPolicy.CamelCase,PropertyNameCaseInsensitive=true};
    public static void Check(bool ok,string message){if(!ok)throw new InvalidDataException(message);}
    public static string Digest(Stream stream)=>Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    public static string FileDigest(string path){using var s=File.OpenRead(path);return Digest(s);}
    private static void Safe(string name)
    {
        Check(name.Length>0&&name.Length<=512&&!name.Contains('\\')&&!name.Contains(':')&&!name.StartsWith('/')&&!name.Any(char.IsControl),"unsafe archive path: "+name);
        foreach(var part in name.Split('/'))
        {
            Check(part.Length>0&&part!="."&&part!=".."&&!part.EndsWith('.')&&!part.EndsWith(' ')&&part.IndexOfAny(['<','>','"','|','?','*'])<0,"unsafe path component: "+name);
            var basename=part.Split('.')[0].ToUpperInvariant();
            Check(basename is not ("CON" or "PRN" or "AUX" or "NUL")&&!(basename.Length==4&&(basename.StartsWith("COM")||basename.StartsWith("LPT"))&&basename[3]>='1'&&basename[3]<='9'),"reserved Windows name: "+name);
        }
    }
    private static IEnumerable<string> Walk(string dir)
    {
        Check((File.GetAttributes(dir)&FileAttributes.ReparsePoint)==0,"symlink/reparse directory: "+dir);
        foreach(var path in Directory.EnumerateFileSystemEntries(dir))
        {
            var a=File.GetAttributes(path);Check((a&FileAttributes.ReparsePoint)==0,"symlink/reparse entry: "+path);
            if((a&FileAttributes.Directory)!=0){foreach(var f in Walk(path))yield return f;}else yield return path;
        }
    }
    private static void PrefixCheck(IEnumerable<string> names)
    {
        var set=new HashSet<string>(names,StringComparer.OrdinalIgnoreCase);
        foreach(var p in set)
        {
            for(int i=p.IndexOf('/');i>=0;i=p.IndexOf('/',i+1))Check(!set.Contains(p[..i]),"file/directory conflict: "+p);
        }
    }
    private static void ValidateMetadata(Manifest m)
    {
        Check(m.Schema==1&&m.Kind is "rendering-lab" or "client" or "headless" or "source" or "test","manifest schema/kind");
        Check(!string.IsNullOrWhiteSpace(m.Version)&&!string.IsNullOrWhiteSpace(m.Commit)&&!string.IsNullOrWhiteSpace(m.Target)&&!string.IsNullOrWhiteSpace(m.Scope),"manifest metadata");
        Check(m.Files is not null&&m.Files.Length>0&&m.Files.Length<=4096,"manifest file count");
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);long total=0;
        foreach(var e in m.Files!)
        {
            Safe(e.Path);Check(!e.Path.Equals(ManifestName,StringComparison.OrdinalIgnoreCase)&&names.Add(e.Path),"duplicate/reserved path");
            Check(e.Bytes>=0&&e.Bytes<=Single&&e.Sha256.Length==64&&e.Sha256.All(Uri.IsHexDigit),"manifest file metadata");
            total=checked(total+e.Bytes);Check(total<=Limit,"payload size limit");
        }
        PrefixCheck(names);
    }
    public static Manifest Pack(string stage,string zipPath,Manifest metadata)
    {
        stage=Path.GetFullPath(stage);zipPath=Path.GetFullPath(zipPath);
        Check(Directory.Exists(stage),"missing stage");
        Check(!zipPath.StartsWith(stage+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"archive must be outside stage");
        Check(!File.Exists(zipPath)&&!File.Exists(zipPath+".tmp"),"archive already exists");
        var byName=Walk(stage).Select(p=>(Path.GetRelativePath(stage,p).Replace('\\','/'),p)).OrderBy(x=>x.Item1,StringComparer.Ordinal).ToArray();
        Check(byName.Length<=4096,"too many payload files");
        var files=byName.Select(p=>new Entry(p.Item1,new FileInfo(p.p).Length,FileDigest(p.p))).ToArray();
        var manifest=metadata with{Files=files};
        ValidateMetadata(manifest);
        if(manifest.Kind is "rendering-lab" or "client")ValidatePayload(stage,manifest.Target,manifest.Runtime,manifest.Kind=="client");
        if(manifest.Kind=="headless")ValidateHeadlessPayload(stage,manifest.Target,manifest.Runtime);
        if(manifest.Kind=="source")Check(files.Any(x=>x.Path=="SupremeDefense2/.git/HEAD")&&files.Any(x=>x.Path=="SupremeDefense2/VERSION")&&files.Any(x=>x.Path.StartsWith("SupremeDefense2/.git/refs/",StringComparison.Ordinal)),"source archive lacks Git repo or loose ref");
        Directory.CreateDirectory(Path.GetDirectoryName(zipPath)!);
        string temporary=zipPath+".tmp";
        try
        {
            using(var output=File.Open(temporary,FileMode.CreateNew))
            using(var zip=new ZipArchive(output,ZipArchiveMode.Create))
            {
                foreach(var (name,path) in byName)
                {
                    var ze=zip.CreateEntry(name,CompressionLevel.Optimal);ze.LastWriteTime=Stamp;
                    // Linux executable smoke, regular files elsewhere; deterministic archive metadata.
                    int mode=name.EndsWith(".x86_64",StringComparison.Ordinal)||name=="SD2.Headless"?0x81ed:0x81a4;
                    ze.ExternalAttributes=unchecked(mode<<16);
                    using var input=File.OpenRead(path);using var dest=ze.Open();input.CopyTo(dest);
                }
                var e=zip.CreateEntry(ManifestName,CompressionLevel.Optimal);e.LastWriteTime=Stamp;e.ExternalAttributes=unchecked((int)0x81a40000);
                using var s=e.Open();JsonSerializer.Serialize(s,manifest,Json);
            }
            Verify(temporary);File.Move(temporary,zipPath);
            return manifest;
        }catch{File.Delete(temporary);throw;}
    }
    public static Manifest Verify(string path)
    {
        using var z=ZipFile.OpenRead(path);
        Check(z.Entries.Count<=4097,"too many ZIP entries");
        var archive=new Dictionary<string,ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        foreach(var e in z.Entries)
        {
            Safe(e.FullName);Check(archive.TryAdd(e.FullName,e),"duplicate ZIP entry");
            Check((e.ExternalAttributes>>16&0xf000)!=0xa000,"symlink entry");
        }
        PrefixCheck(archive.Keys);
        Check(archive.TryGetValue(ManifestName,out var me)&&me.FullName==ManifestName&&me.Length<=1024*1024,"manifest missing/oversized");
        Manifest m;using(var s=me!.Open())m=JsonSerializer.Deserialize<Manifest>(s,Json)??throw new InvalidDataException("manifest null");
        ValidateMetadata(m);Check(archive.Count==m.Files.Length+1,"unexpected ZIP entry count");
        foreach(var item in m.Files)
        {
            Check(archive.TryGetValue(item.Path,out var e)&&e.FullName==item.Path&&e.Length==item.Bytes,"missing/mismatched member: "+item.Path);
            using var s=e!.Open();
            Check(Digest(s).Equals(item.Sha256,StringComparison.OrdinalIgnoreCase),"SHA-256 mismatch: "+item.Path);
        }
        return m;
    }
    public static void ValidatePayload(string stage,string target,string version,bool client=false)
    {
        bool win=target=="win-x64";Check(win||target=="linux-x64","unsupported target");
        string name=client?"SD2.Client":"SD2.RenderingLab";
        string assembly=client?"SD2.Client":"T07.Rendering";
        string exe=Path.Combine(stage,name+(win?".exe":".x86_64"));
        string data=Path.Combine(stage,"data_"+assembly+(win?"_windows_x86_64":"_linuxbsd_x86_64"));
        Check(File.Exists(exe)&&File.Exists(Path.Combine(stage,name+".pck"))&&Directory.Exists(data),"export missing executable/PCK/data");
        using(var s=File.OpenRead(exe))
        {
            if(win){using var pe=new PEReader(s);Check(pe.PEHeaders.CoffHeader.Machine==Machine.Amd64&&pe.PEHeaders.PEHeader?.Magic==PEMagic.PE32Plus,"not PE x64");}
            else {Span<byte> h=stackalloc byte[20];s.ReadExactly(h);Check(h[0]==0x7f&&h[1]=='E'&&h[2]=='L'&&h[3]=='F'&&h[4]==2&&h[5]==1&&h[18]==62&&h[19]==0,"not ELF x64");}
        }
        using(var s=File.OpenRead(Path.Combine(stage,name+".pck")))
        {Span<byte> h=stackalloc byte[4];s.ReadExactly(h);Check(h.SequenceEqual("GDPC"u8),"invalid PCK header");}
        foreach(var f in new[]{assembly+".dll",client?"SD2.Presentation.dll":"T07.RenderModel.dll","GodotSharp.dll",assembly+".deps.json",assembly+".runtimeconfig.json",win?"coreclr.dll":"libcoreclr.so",win?"hostfxr.dll":"libhostfxr.so",win?"hostpolicy.dll":"libhostpolicy.so"})
            Check(File.Exists(Path.Combine(data,f))&&new FileInfo(Path.Combine(data,f)).Length>0,"missing managed/runtime file: "+f);
        if(client)
        {
            foreach(var f in new[]{"SD2.Core.dll","SD2.Rules.dll","SD2.Simulation.dll","SD2.Session.dll","Arch.dll","Arch.LowLevel.dll","Collections.Pooled.dll","CommunityToolkit.HighPerformance.dll","Microsoft.Extensions.ObjectPool.dll","Schedulers.dll"})
                Check(File.Exists(Path.Combine(data,f))&&new FileInfo(Path.Combine(data,f)).Length>0,"client missing "+f);
            Check(!File.Exists(Path.Combine(data,"T07.RenderModel.dll")),"client must not include toy model");
            if(win)Check(File.Exists(Path.Combine(stage,"SD2.Client.console.exe")),"client console wrapper missing");
            ValidateEcsNotices(stage);
        }
        using var runtime=JsonDocument.Parse(File.ReadAllText(Path.Combine(data,assembly+".runtimeconfig.json")));
        Check(runtime.RootElement.GetProperty("runtimeOptions").GetProperty("includedFrameworks").EnumerateArray().Any(f=>f.GetProperty("name").GetString()=="Microsoft.NETCore.App"&&f.GetProperty("version").GetString()==version),"not pinned self-contained runtime");
        foreach(var p in new[]{"LICENSES/SD2/LICENSE","LICENSES/SD2/LICENSE-SCOPE.md","LICENSES/Godot/LICENSE.txt","LICENSES/Godot/COPYRIGHT.txt","LICENSES/dotnet/LICENSE.TXT","LICENSES/dotnet/THIRD-PARTY-NOTICES.TXT","START-HERE.txt"})
            Check(File.Exists(Path.Combine(stage,p))&&new FileInfo(Path.Combine(stage,p)).Length>0,"missing notice/instructions "+p);
    }
    public static void ValidateHeadlessPayload(string stage,string target,string version)
    {
        bool win=target=="win-x64";Check(win||target=="linux-x64","unsupported headless target");
        string exe=Path.Combine(stage,win?"SD2.Headless.exe":"SD2.Headless");
        using(var file=File.OpenRead(exe))
        {
            if(win){using var pe=new PEReader(file);Check(pe.PEHeaders.CoffHeader.Machine==Machine.Amd64&&pe.PEHeaders.PEHeader?.Magic==PEMagic.PE32Plus,"headless not PE x64");}
            else {Span<byte> h=stackalloc byte[20];file.ReadExactly(h);Check(h[0]==0x7f&&h[1]=='E'&&h[2]=='L'&&h[3]=='F'&&h[4]==2&&h[5]==1&&h[18]==62&&h[19]==0,"headless not ELF x64");}
        }
        foreach(var f in new[]{"SD2.Headless.dll","SD2.Presentation.dll","SD2.Core.dll","SD2.Simulation.dll","SD2.Rules.dll","SD2.Session.dll","SD2.Persistence.dll","SessionExamples/session-patch.json","RulesExamples/patch-a.json","RulesExamples/patch-b.json","Arch.dll","Arch.LowLevel.dll","Collections.Pooled.dll","CommunityToolkit.HighPerformance.dll","Microsoft.Extensions.ObjectPool.dll","Schedulers.dll","SD2.Headless.deps.json","SD2.Headless.runtimeconfig.json",
            win?"coreclr.dll":"libcoreclr.so",win?"hostfxr.dll":"libhostfxr.so",win?"hostpolicy.dll":"libhostpolicy.so",
            "LICENSES/SD2/LICENSE","LICENSES/SD2/LICENSE-SCOPE.md","LICENSES/dotnet/LICENSE.TXT",
            "LICENSES/dotnet/THIRD-PARTY-NOTICES.TXT","START-HERE.txt"})
            Check(File.Exists(Path.Combine(stage,f))&&new FileInfo(Path.Combine(stage,f)).Length>0,"headless missing "+f);
        ValidateEcsNotices(stage);
        if(win)Check(File.Exists(Path.Combine(stage,"Run Demo.cmd")),"Windows demo launcher missing");
        using var runtime=JsonDocument.Parse(File.ReadAllText(Path.Combine(stage,"SD2.Headless.runtimeconfig.json")));
        Check(runtime.RootElement.GetProperty("runtimeOptions").GetProperty("includedFrameworks").EnumerateArray().Any(f=>f.GetProperty("name").GetString()=="Microsoft.NETCore.App"&&f.GetProperty("version").GetString()==version),"not pinned self-contained runtime");
        Check(!Directory.EnumerateFiles(stage,"*.dll",SearchOption.AllDirectories).Any(f=>
          Path.GetFileName(f).StartsWith("Godot",StringComparison.OrdinalIgnoreCase)||
          Path.GetFileName(f).StartsWith("xunit",StringComparison.OrdinalIgnoreCase)||
          Path.GetFileName(f)=="SD2.Tests.dll"),"test or Godot assemblies in headless release");
    }
    private static void ValidateEcsNotices(string stage)
    {
        foreach(var (key, files) in new (string,string[])[] {
            ("arch.3.2.0",["UPSTREAM-LICENSE"]),
            ("arch.lowlevel.1.1.5",["UPSTREAM-LICENSE"]),
            ("zeroallocjobscheduler.2.0.1",["UPSTREAM-LICENSE"]),
            ("collections.pooled.2.0.0-preview.27",["LICENSE.txt"]),
            ("communitytoolkit.highperformance.8.2.2",["License.md","ThirdPartyNotices.txt"]),
            ("microsoft.extensions.objectpool.7.0.0",["UPSTREAM-LICENSE","THIRD-PARTY-NOTICES.TXT"]) })
          foreach(var file in files.Append("ORIGIN.json"))
          {
            string p=Path.Combine(stage,"LICENSES","ECS",key,file);
            Check(File.Exists(p)&&new FileInfo(p).Length>0, "missing ECS notice "+key+"/"+file);
          }
    }
    public static void SelfTest(string root)
    {
        Directory.CreateDirectory(root);
        var stage=Path.Combine(root,"fixture");Directory.CreateDirectory(stage);File.WriteAllText(Path.Combine(stage,"payload.txt"),"alpha");
        var m=new Manifest(1,"test","0.0.5","self-test","none","test","none","none","synthetic fixture",[]);
        string a=Path.Combine(root,"a.zip"),b=Path.Combine(root,"b.zip");
        Pack(stage,a,m);Pack(stage,b,m);Check(FileDigest(a)==FileDigest(b),"same-input archive hash differs");
        void Reject(string name,Action<ZipArchive> alter)
        {
            string p=Path.Combine(root,name+".zip");File.Copy(a,p);
            using(var z=ZipFile.Open(p,ZipArchiveMode.Update))alter(z);
            try{Verify(p);}catch(InvalidDataException){Console.WriteLine("REJECT_PASS "+name);return;}
            throw new Exception("accepted tampered fixture "+name);
        }
        Reject("changed",z=>{z.GetEntry("payload.txt")!.Delete();using var w=new StreamWriter(z.CreateEntry("payload.txt").Open());w.Write("omega");});
        Reject("extra",z=>z.CreateEntry("extra.txt"));
        Reject("missing",z=>z.GetEntry("payload.txt")!.Delete());
        Reject("case-duplicate",z=>z.CreateEntry("PAYLOAD.TXT"));
        Reject("traversal",z=>z.CreateEntry("../escape.txt"));
        Console.WriteLine("T09_ARCHIVE_PASS repeatable_same_inputs=true negative=5");
    }
}
