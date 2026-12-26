#version 450
layout(set = 1, binding = 0) uniform View {
    mat4 viewProjection;
    vec4 ground; // xyz: centre, w: half the size
};
layout(location = 0) out vec3 outPosition;

void main() {
    vec2 corner = vec2(gl_VertexIndex & 1, gl_VertexIndex >> 1) * 2.0 - 1.0;
    outPosition = ground.xyz + vec3(corner.x, 0.0, corner.y) * ground.w;
    gl_Position = viewProjection * vec4(outPosition, 1.0);
}
