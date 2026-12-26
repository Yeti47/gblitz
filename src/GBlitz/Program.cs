using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Features.Showroom;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var configuration = new ConfigurationBuilder()
    .AddCommandLine(
        args,
        new Dictionary<string, string>
        {
            ["--width"] = "Graphics:Width",
            ["--height"] = "Graphics:Height",
            ["--vsync"] = "Graphics:VSync",
            ["--gpu-debug"] = "Graphics:Debug",
            ["--model"] = "Showroom:Model",
            ["--gliders"] = "Showroom:Gliders",
            ["--seconds"] = "Showroom:Seconds",
            ["--benchmark"] = "Showroom:BenchmarkFrames",
            ["--screenshot"] = "Showroom:Screenshot",
        }
    )
    .Build();
var isBenchmark = configuration.GetValue<int>("Showroom:BenchmarkFrames") > 0;

using var services = new ServiceCollection()
    .AddLogging(logging => logging.AddSimpleConsole(console => console.SingleLine = true))
    .AddPlatform(configuration)
    .Configure<GraphicsOptions>(graphics => graphics.Offscreen = isBenchmark)
    .AddModels()
    .AddRendering()
    .AddShowroom(configuration)
    .BuildServiceProvider();

if (isBenchmark)
{
    services.GetRequiredService<ShowroomBenchmark>().Run();
}
else
{
    services.GetRequiredService<ShowroomViewer>().Run();
}
