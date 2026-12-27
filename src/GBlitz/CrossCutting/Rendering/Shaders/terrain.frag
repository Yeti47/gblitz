#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 2, binding = 0) uniform sampler2D baseColorMap;
layout(set = 2, binding = 1) uniform sampler2D normalMap;
layout(set = 2, binding = 2) uniform sampler2D ormMap;
layout(set = 2, binding = 4) uniform sampler2DShadow shadowMap;
layout(set = 3, binding = 1) uniform Material {
    vec4 baseColor;
    vec4 emissive;
    vec4 metallicRoughness; // x: metallic, y: roughness
} material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 3) centroid in vec2 inUv; // metres
layout(location = 0) out vec4 outColor;

const float LargeTile = 170.0, SmallTile = 46.0; // metres; without a common multiple close by
const mat2 Turn = mat2(0.819, 0.574, -0.574, 0.819); // the small tiles are turned by 35 degrees

void main() {
    vec2 large = inUv / LargeTile, small = Turn * inUv / SmallTile;
    // which of the two is in front changes from place to place
    float share = smoothstep(0.35, 0.65, billows(inUv * 0.006));
    vec3 albedo = mix(texture(baseColorMap, large).rgb, texture(baseColorMap, small).rgb, 0.3 + 0.4 * share);
    vec3 orm = mix(texture(ormMap, large).rgb, texture(ormMap, small).rgb, 0.5);
    vec2 tilt = texture(normalMap, large).xy * 2.0 - 1.0 + (texture(normalMap, small).xy * 2.0 - 1.0) * Turn;

    // wind has blown snow over some of it
    float snow = smoothstep(0.50, 0.68, billows(inUv * vec2(0.011, 0.004) + 3.0) + 0.25 * (albedo.g - 0.4));
    albedo = mix(albedo * material.baseColor.rgb, vec3(0.62, 0.68, 0.76), snow * 0.85);
    float roughness = clamp(mix(orm.g * material.metallicRoughness.y, 0.85, snow), 0.08, 1.0);

    vec3 n = normalize(vec3(tilt.x, 1.0, -tilt.y)); // +X is right in the images, and +Z is down
    vec3 color = shade(inPosition, n, albedo, 0.0, roughness, orm.r, sunVisibility(shadowMap, inPosition, vec3(0.0, 1.0, 0.0)));
    outColor = vec4(applyHaze(color, inPosition), nearness(inPosition));
}
