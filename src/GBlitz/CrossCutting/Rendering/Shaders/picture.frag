#version 450
layout(set = 3, binding = 1) uniform Material { vec4 baseColor; } material;
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(set = 2, binding = 0) uniform sampler2D baseColorMap;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 3) centroid in vec2 inUv;
layout(location = 0) out vec4 outColor;

// An image that shines by itself. It covers what is behind it, except where it is transparent.
void main() {
    vec4 image = texture(baseColorMap, inUv);
    outColor = vec4(applyHaze(image.rgb * material.baseColor.rgb, inPosition) * image.a, image.a);
}
