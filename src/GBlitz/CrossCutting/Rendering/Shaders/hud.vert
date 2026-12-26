#version 450
struct Quad {
    vec4 rectangle; // left, top, width, height in pixels
    vec4 uv;        // left, top, right, bottom
    vec4 color;     // as shown on screen (sRGB)
    vec4 style;     // x: how far the top is shifted to the right, in pixels
};
layout(std430, set = 0, binding = 0) readonly buffer Quads { Quad quads[]; };
layout(set = 1, binding = 0) uniform View { vec4 screen; }; // xy: 2 / size in pixels
layout(location = 0) out vec2 outUv;
layout(location = 1) out vec4 outColor;

void main() {
    Quad quad = quads[gl_InstanceIndex];
    vec2 corner = vec2(gl_VertexIndex & 1, gl_VertexIndex >> 1);
    vec2 position = quad.rectangle.xy + corner * quad.rectangle.zw;
    position.x += (1.0 - corner.y) * quad.style.x;
    outUv = mix(quad.uv.xy, quad.uv.zw, corner);
    outColor = quad.color;
    gl_Position = vec4(position.x * screen.x - 1.0, 1.0 - position.y * screen.y, 0.0, 1.0);
}
