#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
#include "prairie.glsl"
layout(set = 2, binding = 0) uniform sampler2D grassMap;
layout(set = 2, binding = 1) uniform sampler2D grassBumps;
layout(set = 2, binding = 3) uniform sampler2D rockMap;
layout(set = 2, binding = 4) uniform sampler2DShadow shadowMap;
layout(set = 3, binding = 1) uniform Material {
    vec4 baseColor; // of the grass
    vec4 emissive;  // of the rock
    vec4 metallicRoughness;
} material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 1) centroid in vec3 inNormal;
layout(location = 2) centroid in vec4 inTangent;
layout(location = 0) out vec4 outColor;

const float RockTile = 46.0; // metres

vec3 rockAt(vec3 place, vec3 weights) {
    return texture(rockMap, vec2(place.z, -place.y)).rgb * weights.x + texture(rockMap, place.xz).rgb * weights.y
        + texture(rockMap, vec2(place.x, -place.y)).rgb * weights.z;
}

void main() {
    vec2 place = inPosition.xz;
    vec3 n = normalize(inNormal);
    float far = length(inPosition - scene.eye.xyz), time = scene.haze.w;

    vec2 one = place / GrassTile, two = Turn * place / (GrassTile * 3.7);
    vec2 tilt = texture(grassBumps, one).xy * 2.0 - 1.0 + (texture(grassBumps, two).xy * 2.0 - 1.0) * Turn;
    vec3 grass = grassColor(grassMap, place, material.baseColor.rgb, lushAt(place), gustAt(place, time));

    vec3 weights = pow(abs(n), vec3(4.0));
    weights /= weights.x + weights.y + weights.z;
    vec3 stone = rockAt(inPosition / RockTile, weights) * 0.6 + rockAt(inPosition / (RockTile * 0.23), weights) * 0.4;
    float grain = dot(stone, vec3(0.333));
    // layers of iron in it
    float layer = billows(vec2(inPosition.y * 0.16 + billows(place * 0.012, 2) * 3.0, 0.5), 2);
    stone *= material.emissive.rgb * mix(vec3(0.62, 0.66, 0.78), vec3(1.35, 0.92, 0.70), layer);

    float steep = 1.0 - smoothstep(0.74, 0.90, n.y + 0.22 * (billows(place * 0.05, 2) - 0.5) + 0.2 * (grain - 0.3));
    float bare = bareAt(place); // the soil is full of iron, too
    vec3 soil = stone * vec3(0.62, 0.50, 0.44);
    float puddle = puddleAt(place) * smoothstep(0.985, 0.997, n.y) * (1.0 - steep);

    vec3 albedo = mix(mix(grass, soil, bare * 0.85), stone, steep);
    albedo = mix(albedo, albedo * 0.35, puddle);
    float roughness = mix(mix(0.86, 0.92, max(bare, steep)), 0.10, puddle); // rock that shone would streak in low light
    vec3 bumped = normalize(n + vec3(tilt.x, 0.0, -tilt.y) * (1.0 - steep) * (1.0 - puddle) * 0.9 * exp(-far * 0.004));
    vec3 color = shade(inPosition, bumped, albedo, 0.0, roughness, inTangent.w, sunVisibility(shadowMap, inPosition, n));
    color += lampLight(inPosition, bumped, albedo, 0.0, roughness);
    outColor = vec4(applyHaze(color, inPosition), nearness(inPosition));
}
