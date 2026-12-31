#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
#include "storm.glsl"
layout(location = 0) centroid in vec3 inPosition;
layout(location = 0) out vec4 outColor;

void main() {
    // below the horizon, it is what calm water mirrors
    vec3 dir = normalize(inPosition - scene.eye.xyz);
    outColor = vec4(storm(vec3(dir.x, abs(dir.y), dir.z)), 0.0);
}
