using GBlitz.CrossCutting.Audio;

namespace GBlitz.Tests.CrossCutting.Audio;

/// <summary>Remembers what was said, by file name.</summary>
internal sealed class FakeAnnouncer : IAnnouncer
{
    private readonly List<string> _names = [];

    public List<string> Said { get; } = [];

    public bool IsSpeaking { get; set; }

    public int AddLine(string file)
    {
        _names.Add(Path.GetFileNameWithoutExtension(file));
        return _names.Count - 1;
    }

    public void Say(int line) => Said.Add(_names[line]);
}
