#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 2, binding = 0) uniform sampler2DShadow shadowMap;
layout(location = 0) in vec3 inPosition;
layout(location = 0) out vec4 outColor;

float grid(vec2 p, float width) {
    vec2 footprint = fwidth(p), d = abs(fract(p - 0.5) - 0.5);
    vec2 lines = 1.0 - smoothstep(vec2(width), vec2(width) + footprint * 1.5, d);
    return max(lines.x, lines.y) * clamp(1.0 - max(footprint.x, footprint.y) * 1.5, 0.0, 1.0);
}

void main() {
    vec3 n = vec3(0.0, 1.0, 0.0);
    float lines = max(grid(inPosition.xz, 0.006) * 0.35, grid(inPosition.xz / 10.0, 0.002));
    vec3 albedo = mix(vec3(0.10, 0.11, 0.13), vec3(0.30, 0.42, 0.55), lines);
    vec3 color = shade(inPosition, n, albedo, 0.0, 0.55, 1.0, sunVisibility(shadowMap, inPosition, n));
    vec3 view = inPosition - scene.eye.xyz;
    float haze = 1.0 - exp(-length(view) * 0.008);
    outColor = vec4(mix(color, skyColor(normalize(vec3(view.x, 0.0, view.z)), 0.0), haze), 1.0);
}
