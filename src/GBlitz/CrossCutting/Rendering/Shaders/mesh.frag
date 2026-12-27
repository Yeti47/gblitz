#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 2, binding = 0) uniform sampler2D baseColorMap;
layout(set = 2, binding = 1) uniform sampler2D normalMap;
layout(set = 2, binding = 2) uniform sampler2D ormMap;
layout(set = 2, binding = 3) uniform sampler2D emissiveMap;
layout(set = 2, binding = 4) uniform sampler2DShadow shadowMap;
layout(set = 3, binding = 1) uniform Material {
    vec4 baseColor;
    vec4 emissive;
    vec4 metallicRoughness; // x: metallic, y: roughness, z: 1 if it moves along with the camera
} material;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 1) centroid in vec3 inNormal;
layout(location = 2) centroid in vec4 inTangent;
layout(location = 3) centroid in vec2 inUv;
layout(location = 0) out vec4 outColor;

void main() {
    vec4 base = texture(baseColorMap, inUv) * material.baseColor;
    vec3 orm = texture(ormMap, inUv).rgb;
    vec3 geometric = normalize(inNormal) * (gl_FrontFacing ? 1.0 : -1.0);
    // compressed normals only have X and Y
    vec2 tilt = texture(normalMap, inUv).xy * 2.0 - 1.0;
    vec3 map = vec3(tilt, sqrt(max(1.0 - dot(tilt, tilt), 0.0)));
    vec3 bitangent = cross(inNormal, inTangent.xyz) * inTangent.w;
    vec3 n = normalize(map.x * inTangent.xyz + map.y * bitangent + map.z * geometric);
    float visibility = sunVisibility(shadowMap, inPosition, geometric);
    float roughness = clamp(orm.g * material.metallicRoughness.y, 0.04, 1.0);

    // Where the normal changes a lot between pixels (small bevels), a sharp highlight would flicker. Widen it.
    // Tokuyoshi & Kaplanyan, "Improved Geometric Specular Antialiasing".
    vec3 du = dFdx(n), dv = dFdy(n);
    float variance = min(0.5 * (dot(du, du) + dot(dv, dv)), 0.18);
    roughness = sqrt(sqrt(clamp(pow(roughness, 4.0) + variance, 0.0, 1.0)));

    vec3 color = shade(inPosition, n, base.rgb, orm.b * material.metallicRoughness.x, roughness, orm.r, visibility);
    color += texture(emissiveMap, inUv).rgb * material.emissive.rgb;

    color = applyHaze(color, inPosition);

    if (base.a >= 1.0) {
        outColor = vec4(color, nearness(inPosition) * (material.metallicRoughness.z > 0.0 ? -1.0 : 1.0));
        return;
    }

    // reflections on glass stay visible however transparent it is
    float fresnel = pow(1.0 - abs(dot(n, normalize(scene.eye.xyz - inPosition))), 5.0);
    float alpha = mix(base.a, 1.0, fresnel);
    outColor = vec4(color * alpha + color * (1.0 - alpha) * 0.5, alpha);
}
