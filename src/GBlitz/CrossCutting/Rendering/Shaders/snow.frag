#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 2, binding = 0) uniform sampler2D rockMap;
layout(set = 2, binding = 1) uniform sampler2D snowBumps;
layout(set = 2, binding = 2) uniform sampler2D iceBumps;
layout(set = 2, binding = 3) uniform sampler2D iceMap;
layout(set = 2, binding = 4) uniform sampler2DShadow shadowMap;
layout(set = 3, binding = 1) uniform Material {
    vec4 baseColor; // of the rock
    vec4 emissive;  // light that gets lost inside the ice, and comes out again
    vec4 metallicRoughness;
} material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 1) centroid in vec3 inNormal;
layout(location = 2) centroid in vec4 inLight; // xyz: light of the lamps around, w: how open to the sky it is
layout(location = 3) centroid in vec2 inCover; // x: 0 is rock, 1 is ice; y: how much snow stays, 0.5 is usual
layout(location = 0) out vec4 outColor;

const vec3 Snow = vec3(0.76, 0.81, 0.88);
const float LargeTile = 83.0, SmallTile = 21.0; // metres; without a common multiple close by

// One of the images from all three sides, so that it isn't stretched on steep walls.
vec3 around(sampler2D image, vec3 place, vec3 weights) {
    return texture(image, vec2(place.z, -place.y)).rgb * weights.x
        + texture(image, place.xz).rgb * weights.y
        + texture(image, vec2(place.x, -place.y)).rgb * weights.z;
}

// The bumps of a normal map, likewise.
vec3 bumps(sampler2D image, vec3 place, vec3 weights) {
    vec2 x = texture(image, vec2(place.z, -place.y)).xy * 2.0 - 1.0;
    vec2 y = texture(image, place.xz).xy * 2.0 - 1.0;
    vec2 z = texture(image, vec2(place.x, -place.y)).xy * 2.0 - 1.0;
    return vec3(0.0, x.y, x.x) * weights.x + vec3(y.x, 0.0, -y.y) * weights.y + vec3(z.x, z.y, 0.0) * weights.z;
}

void main() {
    vec3 n = normalize(inNormal), view = scene.eye.xyz - inPosition;
    float away = length(view);
    vec3 weights = pow(abs(n), vec3(4.0));
    weights /= weights.x + weights.y + weights.z;
    vec3 large = inPosition / LargeTile, small = inPosition / SmallTile;
    float patches = billows(inPosition.xz * 0.045 + inPosition.y * 0.03);

    vec3 stone = mix(around(rockMap, large, weights), around(rockMap, small, weights), 0.5);
    float grain = dot(stone, vec3(0.333));
    // the rock's bumps come from its brightness
    vec3 dx = dFdx(inPosition), dy = dFdy(inPosition);
    vec3 r1 = cross(dy, n), r2 = cross(n, dx);
    float area = dot(dx, r1);
    vec3 slope = sign(area) * (dFdx(grain) * r1 + dFdy(grain) * r2) / max(abs(area), 1e-4);
    vec3 rough = normalize(n - clamp(slope * 2.0, vec3(-0.7), vec3(0.7)));

    float icy = smoothstep(0.35, 0.65, inCover.x + 0.35 * (patches - 0.5));
    vec3 ice = vec3(0.0);
    if (icy > 0.0) {
        ice = mix(around(iceMap, large * 1.4, weights), around(iceMap, small, weights), 0.45);
        vec3 worn = normalize(n + bumps(iceBumps, large * 1.4, weights) * 0.7 + bumps(iceBumps, small, weights) * 0.4);
        rough = normalize(mix(rough, worn, icy));
    }
    vec3 bare = mix(stone * material.baseColor.rgb, ice, icy);

    // snow stays where it isn't too steep, and a dusting of it on whatever is rough
    float hold = n.y + (grain - 0.2) * 0.5 * (1.0 - icy) + 0.16 * (patches - 0.5) + (inCover.y - 0.5) * 0.9;
    float snow = smoothstep(0.55, 0.68, hold);
    vec3 drifts = normalize(n + (bumps(snowBumps, inPosition / 37.0, weights) + bumps(snowBumps, inPosition / 9.0, weights) * 0.6) * 0.55);
    vec3 normal = normalize(mix(rough, drifts, snow));
    vec3 albedo = mix(bare, Snow, snow);
    float roughness = mix(mix(0.9, 0.22 + 0.3 * ice.g, icy), 0.72, snow);

    float visibility = sunVisibility(shadowMap, inPosition, n) * smoothstep(0.25, 0.8, inLight.w);
    vec3 color = shade(inPosition, normal, albedo, 0.0, roughness, inLight.w, visibility);
    color += albedo * inLight.rgb * clamp(1.0 - 1.4 * (1.0 - dot(normal, n)), 0.2, 1.0);

    // Ice lets light through: it is never quite dark inside, most of all where it is clear, and it catches the sun from behind.
    float through = 0.35 + 0.65 * pow(max(dot(-view / away, scene.sunDirection.xyz), 0.0), 3.0);
    color += ice * ice * icy * (1.0 - snow) * (material.emissive.rgb * through * (0.4 + 0.6 * inLight.w) + inLight.rgb * 0.35);

    // the sun glitters on single crystals of the snow close by
    if (snow > 0.0 && away < 70.0) {
        vec2 cell = floor(inPosition.xz * 7.0);
        float spark = step(0.988, hash(cell)) * pow(max(dot(normalize(vec3(hash(cell + 7.0), 1.4, hash(cell + 13.0)) - vec3(0.5, 0.0, 0.5)), normalize(view / away + scene.sunDirection.xyz)), 0.0), 40.0);
        color += scene.sunColor.rgb * spark * snow * visibility * smoothstep(70.0, 25.0, away) * 1.5;
    }
    outColor = vec4(applyHaze(color, inPosition), nearness(inPosition));
}
