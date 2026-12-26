#version 450
layout(set = 1, binding = 0) uniform View { mat4 viewProjection; };
layout(location = 0) out vec3 outPosition;

const float HALF_SIZE = 600.0;
const float HEIGHT = -0.9; // the glider's lowest point is at -0.39: about half a metre of hover

void main() {
    vec2 corner = vec2(gl_VertexIndex & 1, gl_VertexIndex >> 1) * 2.0 - 1.0;
    outPosition = vec3(corner.x * HALF_SIZE, HEIGHT, corner.y * HALF_SIZE);
    gl_Position = viewProjection * vec4(outPosition, 1.0);
}
