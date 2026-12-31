using GBlitz.CrossCutting.Audio;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Features.Game;
using GBlitz.Features.Gliders;
using GBlitz.Features.GliderSelection;
using GBlitz.Features.Race;
using GBlitz.Features.Showroom;
using GBlitz.Features.Tracks;
using GBlitz.Features.TrackSelection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// "GBlitz showroom [options]" opens the showroom, "GBlitz [options]" starts the game
var isShowroom = args is ["showroom", ..];
var feature = isShowroom ? ShowroomOptions.SectionName : RaceOptions.SectionName;
var configuration = new ConfigurationBuilder()
    .AddCommandLine(
        isShowroom ? args[1..] : args,
        new Dictionary<string, string>
        {
            ["--width"] = "Graphics:Width",
            ["--height"] = "Graphics:Height",
            ["--vsync"] = "Graphics:VSync",
            ["--gpu-debug"] = "Graphics:Debug",
            ["--music"] = "Audio:MusicVolume",
            ["--effects"] = "Audio:EffectsVolume",
            ["--motion-blur"] = "Graphics:MotionBlur",
            ["--laps"] = "Race:Laps",
            ["--tune"] = "Race:Tune",
            ["--demo"] = "Race:Demo",
            ["--shortcuts"] = "Race:Shortcuts",
            ["--start"] = "Race:BenchmarkStart",
            ["--track"] = "Race:Track",
            ["--glider"] = $"{feature}:Glider",
            ["--gliders"] = "Showroom:Gliders",
            ["--seconds"] = $"{feature}:Seconds",
            ["--benchmark"] = $"{feature}:BenchmarkFrames",
            ["--screenshot"] = $"{feature}:Screenshot",
        }
    )
    .Build();
var isOffscreen = configuration.GetValue<int>($"{feature}:BenchmarkFrames") > 0;

using var services = new ServiceCollection()
    .AddLogging(logging => logging.AddSimpleConsole(console => console.SingleLine = true))
    .AddPlatform(configuration)
    .Configure<GraphicsOptions>(graphics => graphics.Offscreen = isOffscreen)
    .AddAudio(configuration)
    .AddModels()
    .AddRendering()
    .AddGliders()
    .AddGliderSelection()
    .AddTracks()
    .AddTrackSelection()
    .AddRace(configuration)
    .AddShowroom(configuration)
    .BuildServiceProvider();

try
{
    if (isShowroom)
    {
        services.RunShowroom();
    }
    else
    {
        services.RunGame();
    }
}
catch (Exception exception) when (!isOffscreen)
{
    // most players start the game without a terminal, and would never learn why it doesn't open
    ErrorDialog.Show(exception.Message);
    throw;
}
