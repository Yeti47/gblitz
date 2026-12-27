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
    vec3 albedo = mix(scene.ground.rgb, scene.grid.rgb, lines * (1.0 - scene.haze.z));
    if (scene.haze.z > 0.0) {
        // the slopes of the clouds decide how much sun they get
        vec2 p = inPosition.xz * 0.018;
        float height = billows(p);
        vec2 slope = vec2(billows(p + vec2(0.06, 0.0)), billows(p + vec2(0.0, 0.06))) - height;
        n = normalize(vec3(-slope.x * 6.0 * scene.haze.z, 1.0, -slope.y * 6.0 * scene.haze.z));
        albedo *= mix(1.0, 0.45 + 0.9 * height, scene.haze.z);
    }
    // clouds are too soft and too far below for the sharp shadows of what is above them
    float visibility = max(sunVisibility(shadowMap, inPosition, n), scene.haze.z);
    vec3 color = shade(inPosition, n, albedo, 0.0, 0.55, 1.0, visibility);
    outColor = vec4(applyHaze(color, inPosition), nearness(inPosition));
}
