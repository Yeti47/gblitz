#version 450
layout(location = 0) in vec3 inPosition;
layout(std430, set = 0, binding = 0) readonly buffer Instances { mat4 transforms[]; };
layout(set = 1, binding = 0) uniform View { mat4 viewProjection; };
layout(location = 0) centroid out vec3 outPosition;

void main() {
    vec4 world = transforms[gl_InstanceIndex] * vec4(inPosition, 1.0);
    outPosition = world.xyz;
    gl_Position = viewProjection * world;
    gl_Position.z = 0.0; // behind everything, however far away that is: depth is reversed
}
