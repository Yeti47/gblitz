#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 2, binding = 0) uniform sampler2D crownMap;
layout(set = 2, binding = 1) uniform sampler2D crownBumps;
layout(set = 2, binding = 2) uniform sampler2D rockMap; // read as data, so still in sRGB
layout(set = 2, binding = 3) uniform sampler2D meadowMap;
layout(set = 2, binding = 4) uniform sampler2DShadow shadowMap;
layout(set = 3, binding = 1) uniform Material {
    vec4 baseColor; // of the crowns
    vec4 emissive;  // of the meadow
    vec4 metallicRoughness;
} material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 1) centroid in vec3 inNormal;
layout(location = 2) centroid in vec4 inTangent; // w: how open to the sky it is
layout(location = 3) centroid in vec2 inLand;    // x: how much is under trees, y: under snow
layout(location = 0) out vec4 outColor;

const float CrownTile = 240.0, MeadowTile = 34.0, RockTile = 90.0; // metres: a crown is 7 m wide
const mat2 Turn = mat2(0.819, 0.574, -0.574, 0.819);               // by 35 degrees

// The gradients are given, because it is called from inside a branch.
vec3 rock(vec3 place, vec3 weights, vec3 dx, vec3 dy) {
    vec3 color = textureGrad(rockMap, vec2(place.z, -place.y), vec2(dx.z, -dx.y), vec2(dy.z, -dy.y)).rgb * weights.x
        + textureGrad(rockMap, place.xz, dx.xz, dy.xz).rgb * weights.y
        + textureGrad(rockMap, vec2(place.x, -place.y), vec2(dx.x, -dx.y), vec2(dy.x, -dy.y)).rgb * weights.z;
    return color * color;
}

void main() {
    vec2 place = inPosition.xz;
    vec3 n = normalize(inNormal);
    vec3 weights = pow(abs(n), vec3(4.0));
    weights /= weights.x + weights.y + weights.z;

    // the same crowns turned and in another size, from place to place: the repetition doesn't show
    float share = smoothstep(0.42, 0.58, billows(place * 0.0045, 2));
    vec2 one = place / CrownTile, two = Turn * place / (CrownTile * 0.83);
    vec3 crowns = mix(texture(crownMap, one).rgb, texture(crownMap, two).rgb, share);
    vec2 tilt = mix(texture(crownBumps, one).xy * 2.0 - 1.0, (texture(crownBumps, two).xy * 2.0 - 1.0) * Turn, share);
    // stands of different age and kind
    float stand = billows(place * 0.0085 + 40.0, 2);
    crowns *= material.baseColor.rgb * mix(vec3(0.72, 0.86, 0.90), vec3(1.30, 1.16, 0.86), smoothstep(0.3, 0.7, stand));

    vec3 grass = texture(meadowMap, place / MeadowTile).rgb * 0.5 + texture(meadowMap, Turn * place / (MeadowTile * 4.3)).rgb * 0.5;
    grass *= material.emissive.rgb * (0.75 + 0.5 * billows(place * 0.02, 2));

    // trees end in groves, along the outlines of their crowns
    float trees = smoothstep(0.42, 0.58, inLand.x + 0.55 * (billows(place * 0.028, 3) - 0.5) + 0.25 * (crowns.g - 0.06) * 4.0);
    // Most of the land is neither steep nor high, and needs no rock.
    // There are no seams: rock and snow have faded out before the slope and the altitude get to these limits.
    vec3 dx = dFdx(inPosition), dy = dFdy(inPosition);
    vec3 stone = vec3(0.0), rough = n;
    float steep = 0.0, snow = 0.0;
    if (n.y < 0.97 || inLand.y > 0.0) {
        const float near = RockTile * 0.27;
        stone = mix(rock(inPosition / RockTile, weights, dx / RockTile, dy / RockTile), rock(inPosition / near, weights, dx / near, dy / near), 0.45);
        float grain = dot(stone, vec3(0.333));

        // bumps in the rock, from how bright it is
        vec3 r1 = cross(dy, n), r2 = cross(n, dx);
        float area = dot(dx, r1);
        vec3 rise = sign(area) * (dFdx(grain) * r1 + dFdy(grain) * r2) / max(abs(area), 1e-4);
        rough = normalize(n - clamp(rise * 9.0, vec3(-0.7), vec3(0.7)));

        steep = smoothstep(0.80, 0.66, n.y + 0.25 * (billows(place * 0.03, 2) - 0.5) + 0.15 * (grain - 0.2));
        // it slides off steep slopes, and stays in the gullies between their ridges
        float hold = n.y + 0.30 * (billows(place * 0.016, 2) - 0.5) + 0.55 * (grain - 0.2) + 0.25 * (inTangent.w < 0.95 ? 1.0 - inTangent.w : 0.0);
        snow = smoothstep(0.35, 0.65, inLand.y + 0.4 * (billows(place * 0.013, 3) - 0.5)) * smoothstep(0.40, 0.52, hold);
    }

    trees *= 1.0 - steep;

    vec3 albedo = mix(mix(grass, crowns, trees), stone * vec3(1.0, 0.92, 0.84), steep);
    albedo = mix(albedo, vec3(0.70, 0.74, 0.82), snow);
    vec3 bumped = normalize(mix(n, rough, max(steep, 0.4 * snow)) + vec3(tilt.x, 0.0, -tilt.y) * 1.3 * trees * (1.0 - snow));
    float open = inTangent.w * mix(1.0, 0.8, trees);
    float visibility = sunVisibility(shadowMap, inPosition, n);
    vec3 color = shade(inPosition, bumped, albedo, 0.0, 0.92, open, visibility);
    outColor = vec4(applyHaze(color, inPosition), nearness(inPosition));
}
