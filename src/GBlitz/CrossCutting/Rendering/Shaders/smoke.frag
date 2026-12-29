#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 3, binding = 1) uniform Material {
    vec4 baseColor; // of the smoke; alpha: how dense
    vec4 emissive;  // light from the fire at its foot
} material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 1) centroid in vec3 inNormal;
layout(location = 2) centroid in vec4 inShape; // x: speed it rises at (heights per second), y: billows around, z: along
layout(location = 3) centroid in vec2 inUv;    // x: once around, from 0 to 1; y: from the foot to the top
layout(location = 0) out vec4 outColor;

// A column of smoke, drawn on the shell around it.
void main() {
    float time = scene.haze.w;
    float angle = inUv.x * 2.0 * PI;
    float rise = inUv.y * inShape.z - time * inShape.x * inShape.z;
    vec2 ring = vec2(cos(angle), sin(angle)) * inShape.y;
    float noise = 0.5 * (billows(vec2(ring.x, rise)) + billows(vec2(ring.y + 11.0, rise * 1.3 + 5.0)));
    noise += 0.35 * (billows(vec2(ring.x * 3.0 + 3.0, rise * 3.0 - time * 0.2)) - 0.5);

    // thin towards the outline, so that the shell doesn't show
    float facing = abs(dot(normalize(inNormal), normalize(scene.eye.xyz - inPosition)));
    float alpha = smoothstep(0.34, 0.62, noise) * smoothstep(0.05, 0.75, facing) * material.baseColor.a
        * smoothstep(0.0, 0.06, inUv.y) * (1.0 - smoothstep(0.55, 1.0, inUv.y));
    // lit from the foot, most of all in the hollows between the billows
    float fire = pow(1.0 - inUv.y, 3.0) * (0.25 + 1.5 * smoothstep(0.65, 0.35, noise));
    vec3 color = material.baseColor.rgb * (0.55 + noise) + material.emissive.rgb * fire;
    color = applyHaze(color, inPosition);
    outColor = vec4(color * alpha, alpha);
}
