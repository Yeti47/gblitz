#version 450
layout(location = 0) in vec3 inPosition;
layout(std430, set = 0, binding = 0) readonly buffer Instances { mat4 transforms[]; };
layout(set = 1, binding = 0) uniform View { mat4 viewProjection; };

void main() { gl_Position = viewProjection * transforms[gl_InstanceIndex] * vec4(inPosition, 1.0); }
