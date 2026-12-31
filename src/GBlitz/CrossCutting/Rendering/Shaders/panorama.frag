#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 2, binding = 0) uniform sampler2D baseColorMap; // all around, from straight up to the horizon
layout(set = 3, binding = 1) uniform Material { vec4 baseColor; } material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 0) out vec4 outColor;

void main() {
    vec3 dir = normalize(inPosition - scene.eye.xyz);
    // the middle of the image is where the sun is
    vec2 sun = normalize(scene.sunDirection.xz);
    float turn = atan(dir.z * sun.x - dir.x * sun.y, dot(dir.xz, sun)) / (2.0 * PI);
    vec2 uv = vec2(turn + 0.5, acos(clamp(dir.y, 0.0, 1.0)) / (0.5 * PI));
    // where the left and the right edge meet, the coordinate jumps: take the change from a copy that jumps elsewhere
    float other = fract(uv.x + 0.5);
    vec2 du = vec2(dFdx(uv.x), dFdy(uv.x)), dOther = vec2(dFdx(other), dFdy(other));
    vec2 change = abs(du.x) + abs(du.y) < abs(dOther.x) + abs(dOther.y) ? du : dOther;
    vec3 color = textureGrad(baseColorMap, uv, vec2(change.x, dFdx(uv.y)), vec2(change.y, dFdy(uv.y))).rgb;
    // the haze that everything on the ground fades into also lies in front of the horizon
    vec3 haze = skyColor(normalize(vec3(dir.x, 0.0, dir.z)), 0.0);
    color = mix(haze, color * material.baseColor.rgb, smoothstep(-0.002, 0.055, dir.y));
    outColor = vec4(applyLayers(color, dir, true), 0.0);
}
