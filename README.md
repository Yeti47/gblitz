# G-Blitz

A high-speed anti-gravity racing game for the desktop, written in C# directly on [SDL3](https://www.libsdl.org/), without
a game engine. Early days: so far there is one glider and a showroom to look at it.

## Build and run

Needs the .NET SDK version from [`global.json`](global.json), `glslc` (package `shaderc`, or the Vulkan SDK), and a
Vulkan driver.

```bash
dotnet run --project src/GBlitz -c Release                  # drag to look around, scroll to zoom, Escape to leave
dotnet run --project src/GBlitz -c Release -- --gliders 30  # a full starting grid
dotnet test
```

| Option | Meaning |
|---|---|
| `--gliders <n>` | Number of gliders, up to 64 |
| `--width <px>`, `--height <px>` | Window or image size |
| `--vsync false` | Don't wait for the display |
| `--seconds <s>` | Close by itself |
| `--benchmark <frames>` | Measure drawing time offscreen, then exit |
| `--screenshot <file.png>` | Save the last benchmark frame |
| `--gpu-debug true` | Use the Vulkan validation layers, if installed |

## How a frame is drawn

```mermaid
flowchart LR
  Showroom -->|Scene| Shadow[Sun shadow map]
  Shadow --> Lit[Lit scene, HDR, 4x MSAA]
  Lit --> Tone[Tone mapping]
  Tone --> Window
  Tone --> Offscreen[Offscreen image]
```

Conventions for contributors, human or not, are in [`AGENTS.md`](AGENTS.md).
