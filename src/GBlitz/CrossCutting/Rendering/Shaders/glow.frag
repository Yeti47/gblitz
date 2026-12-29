#version 450
layout(set = 3, binding = 1) uniform Material { vec4 baseColor; } material;
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(location = 0) centroid in vec3 inPosition;
layout(location = 3) centroid in vec2 inUv; // y: 0 at the source, 1 where the glow ends
layout(location = 0) out vec4 outColor;

// Light without a surface, added to what is behind it. With an opacity (the alpha of its colour), it also covers that.
void main() {
    // From the derivatives, because flames are stretched and their normals with them.
    vec3 n = cross(dFdx(inPosition), dFdy(inPosition));
    // Zero on slivers thinner than a pixel: normalizing that gives NaN, which bloom would smear into a black block.
    n /= max(length(n), 1e-12);
    float core = abs(dot(n, normalize(scene.eye.xyz - inPosition))); // soft towards the outline
    float fade = 1.0 - clamp(inUv.y, 0.0, 1.0);
    outColor = vec4(material.baseColor.rgb, material.baseColor.a) * fade * fade * mix(core * core, 1.0, inUv.x);
}
