#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 2, binding = 0) uniform sampler2D iceMap;
layout(set = 2, binding = 1) uniform sampler2D iceBumps;
layout(set = 3, binding = 1) uniform Material {
    vec4 baseColor; // of the ice; alpha: how often it repeats per metre of the model
    vec4 emissive;  // light along the outline
} material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 1) centroid in vec3 inNormal;
layout(location = 3) centroid in vec2 inUv;    // y: from the root of a splinter to its tip
layout(location = 4) centroid in vec3 inLocal; // so that the ice turns with the model
layout(location = 0) out vec4 outColor;

vec3 around(sampler2D image, vec3 place, vec3 weights) {
    return texture(image, vec2(place.z, -place.y)).rgb * weights.x
        + texture(image, place.xz).rgb * weights.y
        + texture(image, vec2(place.x, -place.y)).rgb * weights.z;
}

void main() {
    vec3 n = normalize(inNormal), toEye = normalize(scene.eye.xyz - inPosition);
    vec3 weights = pow(abs(n), vec3(4.0));
    weights /= weights.x + weights.y + weights.z;
    vec3 place = inLocal * material.baseColor.a;
    vec3 ice = around(iceMap, place, weights);
    vec3 bumps = around(iceBumps, place, weights) * 2.0 - 1.0;
    vec3 normal = normalize(n + vec3(bumps.x, bumps.y, -bumps.x) * 0.35);

    // frost on whatever faces up
    float frost = smoothstep(0.35, 0.8, normal.y + 0.4 * (ice.g - 0.4));
    vec3 albedo = mix(ice * material.baseColor.rgb, vec3(0.72, 0.80, 0.90), frost * 0.4);
    vec3 color = shade(inPosition, normal, albedo, 0.0, 0.4, 1.0, 1.0);

    // light runs along the outline, gathers in the splinters' tips, and wanders through the body like breath
    float rim = pow(1.0 - clamp(dot(n, toEye), 0.0, 1.0), 2.5);
    float breath = billows(vec2(inLocal.x + inLocal.z, inLocal.y - scene.haze.w * 0.35) * 0.55);
    float light = 0.75 * rim + 0.35 * inUv.y * inUv.y + 0.9 * ice.g * smoothstep(0.45, 0.75, breath);
    color += material.emissive.rgb * light;

    // the haze takes only part of it, or something this far away would be no more than a shadow
    outColor = vec4(mix(color, applyHaze(color, inPosition), 0.55), nearness(inPosition));
}
