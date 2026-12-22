// SPDX-License-Identifier: Apache-2.0
using System.Text;

namespace SD2.Persistence;

public static class ReplayFiles
{
    public static ReplayLog Load(string path)=>ReplayCodec.Decode(SnapshotFiles.Read(path));
    // Never replace a file with an unverified recording. A reader must still
    // verify its own local copy, as neither hashes nor files are signed.
    public static void Save(string path,ReplayLog log,bool overwrite=false)
    {
        _=ReplayPlayer.Verify(log);
        SnapshotFiles.Write(path,ReplayCodec.Encode(log),overwrite);
    }
    public static void ExtractRules(string path,string destination,bool overwrite=false)
        =>SnapshotFiles.Write(destination,Encoding.UTF8.GetBytes(ReplayCodec.ExtractRules(SnapshotFiles.Read(path)).ExportJson()),overwrite);
}
