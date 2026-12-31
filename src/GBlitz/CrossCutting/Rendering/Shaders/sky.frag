#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(location = 0) in vec2 inNdc;
layout(location = 0) out vec4 outColor;

void main() {
    vec4 far = scene.inverseViewProjection * vec4(inNdc, 0.0, 1.0);
    vec3 dir = normalize(far.xyz / far.w - scene.eye.xyz);
    // the ground plane ends before the horizon; continue it in the haze it fades into
    dir = normalize(vec3(dir.x, max(dir.y, 0.0), dir.z));
    vec3 color = skyColor(dir, 0.0);
    if (scene.haze.z > 0.0) {
        // thin, stretched clouds high above; they catch the light of the horizon
        float cover = smoothstep(0.45, 0.80, billows(dir.xz / (dir.y + 0.12) * vec2(0.7, 1.9) + 7.0));
        color = mix(color, scene.horizon.rgb * 1.12, cover * scene.haze.z * 0.75 * smoothstep(0.0, 0.10, dir.y));
    }
    outColor = vec4(applyLayers(color, dir, true), 0.0);
}
