#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 2, binding = 0) uniform sampler2D baseColorMap;
layout(set = 3, binding = 1) uniform Material {
    vec4 baseColor;
    vec4 emissive;
    vec4 metallicRoughness;
} material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 2) centroid in vec4 inFlow; // x: speed it flows at in m/s, along V; y: size of the image in metres
layout(location = 3) centroid in vec2 inUv;   // metres: across and along the flow
layout(location = 0) out vec4 outColor;

// Molten rock below a crust, which drifts and churns. The image is dark where it is crust, and bright where it glows.
void main() {
    float time = scene.haze.w;
    vec2 place = inUv - vec2(0.0, time * inFlow.x);
    // the crust is pushed around, more the faster it flows
    vec2 push = vec2(billows(inUv * 0.021 + time * 0.031), billows(inUv * 0.021 + 7.3 - time * 0.027)) - 0.5;
    vec2 uv = (place + push * inFlow.y * 0.12) / inFlow.y;
    // a second copy, larger and turned, hides that the image repeats
    vec2 other = mat2(0.82, 0.57, -0.57, 0.82) * (place - push * 9.0) / (inFlow.y * 2.7) + 0.37;
    vec3 near = texture(baseColorMap, uv).rgb, far = texture(baseColorMap, other).rgb;
    vec3 image = mix(near, far, smoothstep(0.35, 0.65, billows(inUv * 0.008 + 3.0)));

    float molten = smoothstep(0.03, 0.45, image.r - image.b * 0.8);
    float pulse = 0.65 + 0.7 * billows(inUv * 0.045 + vec2(time * 0.11, -time * 0.07));
    vec3 glow = image * material.emissive.rgb * molten * pulse;
    vec3 crust = image * material.baseColor.rgb * (scene.below.rgb * 3.0 + scene.sunColor.rgb * 0.08);

    // the glow pierces the haze further than what only reflects light
    float away = length(inPosition - scene.eye.xyz);
    vec3 color = applyHaze(crust, inPosition) + glow * exp(-max(away - scene.haze.y, 0.0) * scene.haze.x * 0.45);
    outColor = vec4(color, nearness(inPosition));
}
