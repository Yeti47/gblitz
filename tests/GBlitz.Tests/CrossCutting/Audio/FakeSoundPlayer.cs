using GBlitz.CrossCutting.Audio;

namespace GBlitz.Tests.CrossCutting.Audio;

/// <summary>Remembers what was played, by file name.</summary>
internal sealed class FakeSoundPlayer : ISoundPlayer
{
    private readonly List<string> _names = [];

    public Dictionary<string, (float Volume, float Pitch)> Loops { get; } = [];

    public List<string> Played { get; } = [];

    public float LastPan { get; private set; }

    public int AddLoop(string file) => Add(file);

    public int AddEffect(string file) => Add(file);

    public void SetLoop(int loop, float volume, float pitch = 1, float pan = 0) =>
        Loops[_names[loop]] = (volume, pitch);

    public void Play(int effect, float volume, float pitch = 1, float pan = 0)
    {
        Played.Add(_names[effect]);
        LastPan = pan;
    }

    private int Add(string file)
    {
        _names.Add(Path.GetFileNameWithoutExtension(file));
        return _names.Count - 1;
    }
}
