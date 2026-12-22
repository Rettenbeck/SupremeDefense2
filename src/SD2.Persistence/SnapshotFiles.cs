// SPDX-License-Identifier: Apache-2.0
using System.Text;
using SD2.Simulation;

namespace SD2.Persistence;

public static class SnapshotFiles
{
    public static byte[] Read(string path)
    {
        using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(file.Length>SnapshotCodec.MaxDocumentBytes)throw new SnapshotException(SnapshotError.LimitExceeded,"","File too large.");
        using var data=new MemoryStream((int)file.Length);
        byte[] chunk=new byte[64*1024];
        int n;
        while((n=file.Read(chunk))!=0)
        {
            if(data.Length+n>SnapshotCodec.MaxDocumentBytes)throw new SnapshotException(SnapshotError.LimitExceeded,"","File too large.");
            data.Write(chunk,0,n);
        }
        return data.ToArray();
    }
    public static MatchCheckpoint Load(string path)=>SnapshotCodec.Decode(Read(path));
    public static void Save(string path,MatchCheckpoint data,bool overwrite=false)=>Write(path,SnapshotCodec.Encode(data),overwrite);
    public static void ExtractRules(string path,string destination,bool overwrite=false)
        =>Write(destination,Encoding.UTF8.GetBytes(SnapshotCodec.ExtractRules(Read(path)).ExportJson()),overwrite);
    // Stage in the same directory; close and flush before renaming. Existing
    // destinations survive validation/write failures; default refuses overwrite.
    internal static void Write(string path,byte[] bytes,bool overwrite)
    {
        string full=Path.GetFullPath(path);
        string temp=Path.Combine(Path.GetDirectoryName(full)!,".sd2-"+Guid.NewGuid().ToString("N")+".tmp");
        bool created=false;
        try
        {
            using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {created=true;file.Write(bytes);file.Flush(flushToDisk:true);}
            File.Move(temp,full,overwrite);created=false;
        }
        finally {if(created)File.Delete(temp);}
    }
}
