#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 2, binding = 4) uniform sampler2DShadow shadowMap;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 1) centroid in vec3 inNormal;
layout(location = 2) centroid in vec4 inTrack; // x: half the track's width, y: 1 where a jump is coming up,
                                               // z, w: centre and half width of a recharge strip, w is 0 without one
layout(location = 3) centroid in vec2 inUv;    // metres from the centre line, metres from the start line
layout(location = 0) out vec4 outColor;

// 1 inside a line of this half width around 0, with its edge blurred over one pixel
float line(float d, float halfWidth, float pixel) {
    return clamp((halfWidth - abs(d)) / pixel + 0.5, 0.0, 1.0) * min(1.0, 2.0 * halfWidth / pixel);
}

// distance to the nearest multiple of the period
float repeat(float x, float period) { return abs(fract(x / period - 0.5) - 0.5) * period; }

void main() {
    float across = inUv.x, along = inUv.y, side = inTrack.x - abs(across);
    vec2 pixel = max(fwidth(inUv), 1e-4);
    // patterns fade out where they get smaller than a pixel
    float fine = clamp(2.0 - pixel.y, 0.0, 1.0), coarse = clamp(2.0 - pixel.y / 6.0, 0.0, 1.0);

    float seams = max(line(repeat(along, 10.0), 0.05, pixel.y) * fine, line(repeat(across, 6.5), 0.04, pixel.x));
    float panel = fract(sin(dot(floor(vec2(across / 6.5, along / 10.0)), vec2(12.9898, 78.233))) * 43758.5);
    vec3 albedo = vec3(0.060, 0.074, 0.100) * (0.85 + 0.3 * panel * fine);
    albedo = mix(albedo, vec3(0.015), seams * 0.8);
    float roughness = mix(0.42, 0.55, panel * fine);

    float dash = line(across, 0.14, pixel.x) * line(repeat(along, 20.0), 3.0, pixel.y) * coarse;
    float edge = line(side - 1.0, 0.16, pixel.x);
    albedo = mix(albedo, vec3(0.75, 0.82, 0.90), dash);

    vec3 glow = vec3(0.10, 0.55, 1.0) * edge * 2.2;
    // orange arrows ahead of a jump, pointing in driving direction
    float arrow = line(repeat(along + abs(across) * 0.9, 12.0), 1.1, pixel.x + pixel.y) * coarse * step(1.4, side);
    glow += vec3(1.0, 0.30, 0.03) * arrow * inTrack.y * 0.9;
    // ticks along both edges: something close by to see the speed against
    float tick = line(side - 2.3, 0.7, pixel.x) * line(repeat(along, 5.0), 0.13, pixel.y) * fine;
    albedo = mix(albedo, vec3(0.55, 0.70, 0.85), tick);
    if (inTrack.w > 0.0) {
        // recharge strip: a green lane with chevrons in driving direction
        float beside = across - inTrack.z, inside = clamp((inTrack.w - abs(beside)) / pixel.x + 0.5, 0.0, 1.0);
        float chevron = line(repeat(along + abs(beside) * 0.8, 6.0), 0.8, pixel.x + pixel.y) * step(abs(beside), inTrack.w - 0.7);
        float border = line(abs(beside) - inTrack.w + 0.2, 0.2, pixel.x);
        albedo = mix(albedo, vec3(0.02, 0.10, 0.06), inside);
        glow = mix(glow, vec3(0.05, 1.0, 0.35) * (0.10 + 0.9 * mix(0.27, chevron, coarse) + 1.8 * border), inside);
    }
    // chequered start line
    float start = step(abs(along - 2.0), 2.0);
    float cheque = mod(floor(along) + floor(across + 100.0), 2.0);
    albedo = mix(albedo, vec3(mix(0.02, 0.85, cheque)), start);

    vec3 n = normalize(inNormal);
    vec3 color = shade(inPosition, n, albedo, 0.0, roughness, 1.0, sunVisibility(shadowMap, inPosition, n));
    outColor = vec4(applyHaze(color + glow, inPosition), nearness(inPosition));
}
