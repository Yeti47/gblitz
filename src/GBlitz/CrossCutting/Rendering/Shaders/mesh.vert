#version 450
layout(location = 0) in vec3 inPosition;
layout(location = 1) in vec3 inNormal;
layout(location = 2) in vec4 inTangent;
layout(location = 3) in vec2 inUv;
layout(std430, set = 0, binding = 0) readonly buffer Instances { mat4 transforms[]; };
layout(set = 1, binding = 0) uniform View { mat4 viewProjection; };
layout(location = 0) centroid out vec3 outPosition;
layout(location = 1) centroid out vec3 outNormal;
layout(location = 2) centroid out vec4 outTangent;
layout(location = 3) centroid out vec2 outUv;
layout(location = 4) centroid out vec3 outLocal; // position in the model

void main() {
    mat4 transform = transforms[gl_InstanceIndex];
    vec4 world = transform * vec4(inPosition, 1.0);
    outPosition = world.xyz;
    outNormal = mat3(transform) * inNormal;
    outTangent = vec4(mat3(transform) * inTangent.xyz, inTangent.w);
    outUv = inUv;
    outLocal = inPosition;
    gl_Position = viewProjection * world;
}
