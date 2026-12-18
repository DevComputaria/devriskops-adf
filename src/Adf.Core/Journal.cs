using System.Text;
using System.Text.Json;

namespace Adf.Core;

// Single-writer, append-only case snapshots. Hash chain detects accidental modification,
// not an adversary who can rewrite the entire journal. Store on restricted local volume.
public sealed class Journal : IDisposable
{
    private sealed record Entry(long Sequence, string Previous, string Payload, string Hash);
    private readonly FileStream _file;
    private readonly Dictionary<string, CaseSnapshot> _cases = new(StringComparer.Ordinal);
    private long _sequence;
    private string _last = new('0', 64);
    private bool _faulted;
    public Journal(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        _file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
        try
        {
            using var reader = new StreamReader(_file, Encoding.UTF8, true, 4096, leaveOpen:true);
            while (reader.ReadLine() is { } line)
            {
                if (line.Length == 0) throw new InvalidDataException("Empty journal entry.");
                var e = JsonSerializer.Deserialize<Entry>(line) ?? throw new InvalidDataException("Null journal entry.");
                if (e.Sequence != _sequence + 1 || e.Previous != _last ||
                    e.Hash != Digest(e.Sequence,e.Previous,e.Payload))
                    throw new InvalidDataException("Journal integrity failure.");
                var snapshot=JsonSerializer.Deserialize<CaseSnapshot>(e.Payload) ?? throw new InvalidDataException();
                _cases[snapshot.Id] = snapshot;
                _sequence=e.Sequence; _last=e.Hash;
            }
            if (_file.Length > 0)
            {
                _file.Seek(-1,SeekOrigin.End);
                if (_file.ReadByte() != 10) throw new InvalidDataException("Incomplete journal entry.");
            }
            _file.Seek(0,SeekOrigin.End);
        }
        catch { _file.Dispose(); throw; }
    }
    private static string Digest(long n,string previous,string payload) => Hashing.Sha($"{n}\n{previous}\n{payload}");
    private static CaseSnapshot Clone(CaseSnapshot c) =>
        JsonSerializer.Deserialize<CaseSnapshot>(JsonSerializer.Serialize(c))!;
    public CaseSnapshot[] All() { EnsureHealthy(); return _cases.Values.Select(Clone).ToArray(); }
    public void Append(CaseSnapshot snapshot)
    {
        EnsureHealthy();
        var payload=JsonSerializer.Serialize(snapshot);
        var entry=new Entry(_sequence+1,_last,payload,Digest(_sequence+1,_last,payload));
        try
        {
            var bytes=Encoding.UTF8.GetBytes(JsonSerializer.Serialize(entry)+"\n");
            _file.Write(bytes); _file.Flush(flushToDisk:true);
            _sequence=entry.Sequence; _last=entry.Hash;
            _cases[snapshot.Id]=Clone(snapshot);
        }
        catch { _faulted=true; throw; }
    }
    private void EnsureHealthy() { if (_faulted) throw new InvalidOperationException("Journal fault; restart after investigation."); }
    public void Dispose()=>_file.Dispose();
}
