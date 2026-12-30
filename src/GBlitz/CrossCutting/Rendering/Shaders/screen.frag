#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 2, binding = 0) uniform sampler2D adMap;
layout(set = 2, binding = 1) uniform sampler2D feedMap;
layout(set = 2, binding = 2) uniform sampler2D ormMap;
layout(set = 2, binding = 3) uniform sampler2D emissiveMap;
layout(set = 2, binding = 4) uniform sampler2DShadow shadowMap;
layout(set = 3, binding = 1) uniform Material {
    vec4 baseColor;
    vec4 emissive;
    vec4 metallicRoughness; // z: 1 while there are pictures of the race
} material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 2) centroid in vec4 inTangent;
layout(location = 3) centroid in vec2 inUv;
layout(location = 0) out vec4 outColor;

const float SECONDS = 4.0; // per ad
const float ADS = 16.0;    // 4 x 4
const float HAZE = 0.35;   // screens shine through most of it, to be seen from far down a street

void main() {
    vec2 uv = clamp(inUv, 0.0, 1.0);
    vec3 color;
    if (inTangent.x < 0.0 && material.metallicRoughness.z > 0.5) {
        color = textureLod(feedMap, uv, 0.0).rgb * 1.6;
    } else {
        // a screen for the race shows ads until there are pictures
        float ad = mod(floor(scene.haze.w / SECONDS + abs(inTangent.x)), ADS);
        vec2 cell = vec2(mod(ad, 4.0), floor(ad / 4.0));
        // away from the neighbours' edges, which smaller mip levels would blend in
        vec2 at = (cell + clamp(uv, 0.004, 0.996)) / vec2(4.0);
        color = textureGrad(adMap, at, dFdx(inUv) / 4.0, dFdy(inUv) / 4.0).rgb * material.emissive.rgb;
    }
    // the fine lines of a screen, seen from close by
    float lines = 0.92 + 0.08 * sin(uv.y * 900.0);
    color *= mix(lines, 1.0, clamp(fwidth(uv.y) * 400.0, 0.0, 1.0));
    outColor = vec4(mix(color, applyHaze(color, inPosition), HAZE), nearness(inPosition));
}
