using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;

// File transport only. RefactorySaveV030 owns the existing SHA-256 envelope and payload.
internal sealed class CheckpointFiles
{
    internal const int Limit=16*1024*1024;
    internal readonly string PathName;
    readonly string folder;
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    public CheckpointFiles(string path)
    {
        PathName=Path.GetFullPath(path);
        folder=Path.GetDirectoryName(PathName);
    }
    public static string Hash(string data)
    {
        using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(Utf8.GetBytes(data)));
    }
    public static string Read(string path)
    {
        using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
        {
            if(file.Length>Limit)throw new IOException("Checkpoint exceeds 16 MiB. Keep the original file.");
            using(var reader=new StreamReader(file,Utf8,true))return reader.ReadToEnd();
        }
    }
    // A missing file and an inaccessible one require different decisions.
    public static string Token(string path)
    {
        try
        {
            using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
            using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(file));
        }
        catch(FileNotFoundException){return null;}
        catch(DirectoryNotFoundException){return null;}
    }
    public string[] Alternatives()
    {
        string[] names;
        try{names=Directory.GetFiles(folder,Path.GetFileName(PathName)+".*");}
        catch(DirectoryNotFoundException){return Array.Empty<string>();}
        return names.Where(p=>p==PathName+".bak" || p==PathName+".tmp" ||
            p.StartsWith(PathName+".bak.",StringComparison.Ordinal) ||
            p.StartsWith(PathName+".tmp.",StringComparison.Ordinal))
            .OrderByDescending(File.GetLastWriteTimeUtc).ThenByDescending(p=>p,StringComparer.Ordinal).ToArray();
    }
    public string FindValid(Action<string> validate,Action<string> issue)
    {
        foreach(string path in Alternatives())
        {
            try{validate(path);return path;}
            catch(Exception ex){issue(Path.GetFileName(path)+" / "+ex.Message);}
        }
        return null;
    }
    static string Unique()=>DateTime.UtcNow.Ticks.ToString("D19")+"-"+Guid.NewGuid().ToString("N");
    public string Commit(string text,string expected,bool quarantine,int keep,Action<string> validate,
        Action<string> warning,Action<Stream,byte[]> write=null)
    {
        byte[] bytes=Utf8.GetBytes(text);
        if(bytes.Length==0 || bytes.Length>Limit)throw new IOException("Invalid checkpoint size");
        Directory.CreateDirectory(folder);
        using(var guard=new FileStream(PathName+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None))
        {
            if(Token(PathName)!=expected)throw new IOException("Checkpoint changed on disk. Reload before saving.");
            string temp=PathName+".tmp."+Unique();
            using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                if(write==null)file.Write(bytes,0,bytes.Length);
                else write(file,bytes);
                file.Flush(true);
            }
            string staged=Read(temp);
            if(staged!=text)throw new IOException("Incomplete temporary checkpoint");
            validate(staged);
            var token=Hash(staged);
            if(Token(PathName)!=expected)throw new IOException("Concurrent checkpoint change");
            string created=Unique();
            if(expected==null)File.Move(temp,PathName);
            else File.Replace(temp,PathName,PathName+(quarantine?".damaged.":".bak.")+created);
            // Only retire backups created by this writer. Retain the old .bak, damaged
            // originals, interrupted writes and any files this version cannot validate.
            try
            {
                int count=0;
                foreach(string p in Alternatives())
                {
                    if(!p.StartsWith(PathName+".bak.",StringComparison.Ordinal))continue;
                    string tail=p.Substring(PathName.Length+5);
                    if(tail.Length!=52 || tail[19]!='-' || !long.TryParse(tail.Substring(0,19),out _) ||
                       !Guid.TryParseExact(tail.Substring(20),"N",out _))continue;
                    if(++count<=Math.Max(1,keep) || tail==created)continue;
                    validate(Read(p));
                    File.Delete(p);
                }
            }
            catch(Exception ex){warning("Backup retained / "+ex.Message);}
            return token;
        }
    }
}
