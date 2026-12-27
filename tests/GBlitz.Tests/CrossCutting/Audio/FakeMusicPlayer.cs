using GBlitz.CrossCutting.Audio;

namespace GBlitz.Tests.CrossCutting.Audio;

/// <summary>Stays silent.</summary>
internal sealed class FakeMusicPlayer : IMusicPlayer
{
    public void Loop(string file) { }

    public void ToggleMute() { }
}
