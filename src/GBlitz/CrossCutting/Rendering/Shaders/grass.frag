#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
#include "prairie.glsl"
layout(set = 2, binding = 0) uniform sampler2D grassMap;
layout(set = 2, binding = 4) uniform sampler2DShadow shadowMap;
layout(set = 3, binding = 1) uniform Material {
    vec4 baseColor;
    vec4 emissive;
    vec4 metallicRoughness;
} material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 1) flat in vec3 inNormal;
layout(location = 2) flat in vec4 inGrowth;
layout(location = 3) centroid in vec3 inBlade;
layout(location = 0) out vec4 outColor;

void main() {
    // the ground's colour and light, so that the grass can end without a border
    vec3 albedo = grassColor(grassMap, inGrowth.xy, material.baseColor.rgb, inGrowth.z, inGrowth.w);
    float up = inBlade.x;
    // dark between the blades, and brighter, drier tips; no two are the same
    vec3 own = mix(vec3(0.40), mix(vec3(1.25, 1.35, 0.95), vec3(1.75, 1.55, 1.00), inBlade.y), up);
    albedo *= mix(vec3(1.0), own, inBlade.z);
    float sun = sunVisibility(shadowMap, inPosition, inNormal);
    vec3 color = shade(inPosition, inNormal, albedo, 0.0, 0.88, 1.0, sun);
    // against the sun, it shines through them
    vec3 view = normalize(inPosition - scene.eye.xyz);
    float through = pow(max(dot(view, scene.sunDirection.xyz), 0.0), 3.0) * up * inBlade.z;
    color += albedo * vec3(0.9, 1.0, 0.5) * scene.sunColor.rgb * through * sun * 0.35;
    color += lampLight(inPosition, inNormal, albedo, 0.0, 0.88);
    outColor = vec4(applyHaze(color, inPosition), nearness(inPosition));
}
