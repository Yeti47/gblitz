#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 2, binding = 0) uniform sampler2D needleMap; // alpha: where there are any
layout(set = 2, binding = 1) uniform sampler2D snowBumps;
layout(set = 2, binding = 2) uniform sampler2D ormMap;    // green: how likely snow lies there
layout(set = 2, binding = 4) uniform sampler2DShadow shadowMap;
layout(set = 3, binding = 1) uniform Material {
    vec4 baseColor;
    vec4 emissive;
    vec4 metallicRoughness;
} material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 1) centroid in vec3 inNormal;
layout(location = 2) centroid in vec4 inAcross; // xyz: the direction of U, w: how open to the sky it is
layout(location = 3) centroid in vec2 inUv;
layout(location = 0) out vec4 outColor;

const vec3 Snow = vec3(0.76, 0.81, 0.88);
const int Samples = 4; // as in Pipelines.SampleCount
const int Masks[5] = int[](0, 1, 9, 11, 15); // that many of the samples

void main() {
    vec4 needles = texture(needleMap, inUv);
    vec3 orm = texture(ormMap, inUv).rgb;
    // snow only lies on top, and on some boughs more of it than on others
    float load = billows(inPosition.xz * 0.45 + inPosition.y * 0.31);
    float snow = gl_FrontFacing ? smoothstep(0.26, 0.44, orm.g + (load - 0.5) * 0.7) * material.metallicRoughness.x : 0.0;

    // Small versions of the image are blurred, which thins out what is far away: make up for that.
    float cover = max(needles.a, snow) * (1.0 + 0.25 * max(textureQueryLod(needleMap, inUv).x, 0.0));
    // an edge as sharp as a pixel, whose share of the pixel becomes a share of its samples
    float share = clamp((cover - 0.5) / max(fwidth(cover), 0.05) + 0.5, 0.0, 1.0);
    float dither = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715))));
    int samples = min(int(share * float(Samples) + dither), Samples);
    if (samples == 0) discard;
    gl_SampleMask[0] = Masks[samples];

    vec3 n = normalize(inNormal), across = normalize(inAcross.xyz - n * dot(inAcross.xyz, n));
    vec2 tilt = texture(snowBumps, inUv).xy * 2.0 - 1.0;
    vec3 along = cross(across, n); // V, seen from above
    vec3 normal = normalize(n + (across * tilt.x - along * tilt.y) * 0.8 * snow);

    float open = inAcross.w * mix(orm.r, 1.0, snow) * (gl_FrontFacing ? 1.0 : 0.55);
    vec3 albedo = mix(needles.rgb * material.baseColor.rgb, Snow, snow);
    float visibility = sunVisibility(shadowMap, inPosition, n) * smoothstep(0.1, 0.7, open);
    vec3 color = shade(inPosition, normal, albedo, 0.0, 0.85, open, visibility);
    outColor = vec4(applyHaze(color, inPosition), nearness(inPosition));
}
