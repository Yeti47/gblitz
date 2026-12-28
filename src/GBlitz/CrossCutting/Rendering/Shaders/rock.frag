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
    vec4 metallicRoughness;
} material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 1) centroid in vec3 inNormal;
layout(location = 2) centroid in vec4 inLight; // xyz: light of the lamps around, w: how open to the sky it is
layout(location = 3) centroid in vec2 inHeat; // x: 0 is cold rock, 1 is molten
layout(location = 0) out vec4 outColor;

const float LargeTile = 88.0, SmallTile = 23.0; // metres; without a common multiple close by

// One of the images from all three sides, so that it isn't stretched on steep walls.
vec3 around(sampler2D image, vec3 place, vec3 weights) {
    return texture(image, vec2(place.z, -place.y)).rgb * weights.x
        + texture(image, place.xz).rgb * weights.y
        + texture(image, vec2(place.x, -place.y)).rgb * weights.z;
}

// The bumps of the normal map, likewise.
vec3 bumps(vec3 place, vec3 weights) {
    vec2 x = texture(normalMap, vec2(place.z, -place.y)).xy * 2.0 - 1.0;
    vec2 y = texture(normalMap, place.xz).xy * 2.0 - 1.0;
    vec2 z = texture(normalMap, vec2(place.x, -place.y)).xy * 2.0 - 1.0;
    return vec3(0.0, x.y, x.x) * weights.x + vec3(y.x, 0.0, -y.y) * weights.y + vec3(z.x, z.y, 0.0) * weights.z;
}

void main() {
    vec3 n = normalize(inNormal);
    vec3 weights = pow(abs(n), vec3(4.0));
    weights /= weights.x + weights.y + weights.z;
    vec3 large = inPosition / LargeTile, small = inPosition / SmallTile;
    vec3 albedo = mix(around(baseColorMap, large, weights), around(baseColorMap, small, weights), 0.5);
    vec3 orm = mix(around(ormMap, large, weights), around(ormMap, small, weights), 0.5);
    vec3 rough = normalize(n + bumps(large, weights) * 0.9 + bumps(small, weights) * 0.35);

    albedo *= material.baseColor.rgb;
    float open = inLight.w * orm.r;
    vec3 color = shade(inPosition, rough, albedo, 0.0, orm.g, open, sunVisibility(shadowMap, inPosition, n) * inLight.w);
    // where the light comes from is only known for the large shape, so the bumps darken it by how far they turn away
    color += albedo * inLight.rgb * orm.r * clamp(1.0 - 1.4 * (1.0 - dot(rough, n)), 0.15, 1.0);
    // it melts in cracks and hollows first, which are dark in the image; the crust that floats on top stays dark
    const float Brightest = 0.13; // of the image, more or less
    float melting = inHeat.x * Brightest - dot(albedo, vec3(1.0)) / dot(material.baseColor.rgb, vec3(1.0));
    color += material.emissive.rgb * (smoothstep(0.0, 0.045, melting) + 0.06 * inHeat.x * inHeat.x);
    outColor = vec4(applyHaze(color, inPosition), nearness(inPosition));
}
