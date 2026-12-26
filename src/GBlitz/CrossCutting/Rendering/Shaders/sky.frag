#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(location = 0) in vec2 inNdc;
layout(location = 0) out vec4 outColor;

void main() {
    vec4 far = scene.inverseViewProjection * vec4(inNdc, 1.0, 1.0);
    vec3 dir = normalize(far.xyz / far.w - scene.eye.xyz);
    // the ground plane ends before the horizon; continue it in the haze it fades into
    outColor = vec4(skyColor(normalize(vec3(dir.x, max(dir.y, 0.0), dir.z)), 0.0), 0.0);
}
