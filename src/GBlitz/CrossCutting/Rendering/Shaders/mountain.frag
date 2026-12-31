#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 2, binding = 0) uniform sampler2D baseColorMap; // rock, repeating
layout(set = 2, binding = 1) uniform sampler2D normalMap;    // of the whole landscape, from above
layout(set = 2, binding = 2) uniform sampler2D ormMap;       // likewise; r: openness, g: where snow gathers, b: how much of the sun is blocked
layout(set = 3, binding = 1) uniform Material {
    vec4 baseColor;
    vec4 emissive;
    vec4 metallicRoughness;
} material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 2) centroid in vec4 inTangent; // x: how deep in the mist, from 0 to 1, y: more (or less) snow than usual,
                                                 // z: 1 where the rock lies in tilted layers of different colours
layout(location = 3) centroid in vec2 inUv;
layout(location = 0) out vec4 outColor;

const float LargeTile = 95.0, SmallTile = 27.0; // metres

// The rock from all three sides, so that it isn't stretched on steep slopes.
vec3 rock(vec3 place, vec3 weights) {
    return texture(baseColorMap, vec2(place.z, -place.y)).rgb * weights.x
        + texture(baseColorMap, place.xz).rgb * weights.y
        + texture(baseColorMap, vec2(place.x, -place.y)).rgb * weights.z;
}

void main() {
    vec2 tilt = texture(normalMap, inUv).xy * 2.0 - 1.0;
    vec3 n = vec3(tilt.x, sqrt(max(1.0 - dot(tilt, tilt), 0.01)), -tilt.y); // +X is right in the image, and +Z is down
    vec3 land = texture(ormMap, inUv).rgb;
    vec3 weights = pow(abs(n), vec3(4.0));
    weights /= weights.x + weights.y + weights.z;
    vec3 place = inPosition;
    place.y += inTangent.z * (0.30 * place.x - 0.22 * place.z);
    vec3 stone = mix(rock(place / LargeTile, weights), rock(place / SmallTile, weights), 0.5);
    float layers = billows(vec2(place.y * 0.021, (place.x + place.z) * 0.0024), 4);
    stone *= mix(vec3(1.0), mix(vec3(0.52, 0.50, 0.55), vec3(1.42, 1.22, 1.02), smoothstep(0.30, 0.70, layers)), inTangent.z);
    float grain = dot(stone, vec3(0.333));
    // bumps from the brightness of the rock
    vec3 dx = dFdx(inPosition), dy = dFdy(inPosition);
    vec3 r1 = cross(dy, n), r2 = cross(n, dx);
    float area = dot(dx, r1);
    vec3 slope = sign(area) * (dFdx(grain) * r1 + dFdy(grain) * r2) / max(abs(area), 1e-4);
    vec3 rough = normalize(n - clamp(slope * 2.2, vec3(-0.8), vec3(0.8)));

    // snow stays where it isn't too steep, and gathers in the gullies
    float hold = n.y + land.g * 0.16 + (grain - 0.18) * 0.55 + 0.10 * (billows(inPosition.xz * 0.05) - 0.5) + inTangent.y;
    float snow = smoothstep(0.70, 0.80, hold);
    vec3 albedo = mix(stone * material.baseColor.rgb, vec3(0.83, 0.86, 0.92), snow);
    n = normalize(mix(rough, n, snow));
    vec3 color = shade(inPosition, n, albedo, 0.0, mix(0.9, 0.6, snow), land.r, 1.0 - land.b);

    // the clouds around the foot
    float mist = smoothstep(0.0, 1.0, inTangent.x + 0.5 * (billows(inPosition.xz * 0.03) - 0.5));
    bool isVeil = scene.cloud.w > 0.0; // thin: the rock still shows, or it would look like a hole in the clouds
    vec3 cloud = isVeil ? veilColor(inPosition - scene.eye.xyz) * 0.88 : scene.ground.rgb * (scene.horizon.rgb * 0.75 + scene.sunColor.rgb * 0.06);
    color = mix(color, cloud, mist * (isVeil ? 0.72 : 1.0));
    outColor = vec4(applyHaze(color, inPosition), nearness(inPosition));
}
