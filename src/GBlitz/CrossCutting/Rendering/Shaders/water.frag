#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
#include "storm.glsl"
layout(set = 3, binding = 1) uniform Material { vec4 baseColor; } material; // what comes back from below the surface
layout(location = 0) centroid in vec3 inPosition;
layout(location = 3) centroid in vec2 inUv; // x: 1 where there is nothing mirrored below it
layout(location = 0) out vec4 outColor;

// Calm water. What it mirrors is really there, upside down below it. This only covers that with what the water adds: its own
// colour where one looks down into it, and breaths of wind that blur the reflection.
void main() {
    vec3 view = inPosition - scene.eye.xyz;
    float far = length(view);
    vec3 dir = view / far;
    float mirrored = mix(0.16, 1.0, pow(1.0 - abs(dir.y), 4.0)); // more than real water, for the looks

    float time = scene.haze.w;
    float breath = smoothstep(0.50, 0.70, billows(inPosition.xz * vec2(0.010, 0.0035) + time * vec2(0.010, 0.022), 3));
    float ripple = billows(inPosition.xz * vec2(0.35, 0.9) + time * vec2(0.25, 0.5), 2) - 0.5;
    ripple *= 1.0 - smoothstep(60.0, 260.0, far); // finer than a pixel
    vec3 up = vec3(dir.x, abs(dir.y) + 0.05 + 0.10 * abs(ripple), dir.z);
    // blurred over a wide angle, the storm is just a gradient
    float facing = clamp(0.5 + 0.5 * dot(normalize(dir.xz + 1e-5), normalize(scene.sunDirection.xz)), 0.0, 1.0);
    vec3 blurred = mix(vec3(0.075, 0.085, 0.125), vec3(0.42, 0.40, 0.36), pow(facing, 5.0)) * (1.0 + 0.6 * ripple);

    float rough = breath * 0.42 + 0.05 * abs(ripple);
    vec3 color = material.baseColor.rgb * (1.0 - mirrored) + blurred * mirrored * rough;
    float cover = 1.0 - mirrored * (1.0 - rough);
    if (inUv.x > 0.5) {
        color += storm(normalize(up)) * mirrored * (1.0 - rough);
        cover = 1.0;
    }

    float haze = 1.0 - exp(-max(far - scene.haze.y, 0.0) * scene.haze.x);
    // what is mirrored already has its share of the haze
    color = mix(color, airColor(view) * cover, haze);
    outColor = vec4(color, cover);
}
