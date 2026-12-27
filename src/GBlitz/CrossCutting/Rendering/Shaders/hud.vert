#version 450
struct Quad {
    vec4 top;    // upper left and upper right corner in pixels
    vec4 bottom; // lower left and lower right corner in pixels
    vec4 uv;     // left, top, right, bottom
    vec4 color;  // as shown on screen (sRGB)
    vec4 style;  // x: 1 smooths the upper and lower edge; y: 1 leaves out the dark rim
};
layout(std430, set = 0, binding = 0) readonly buffer Quads { Quad quads[]; };
layout(set = 1, binding = 0) uniform View { vec4 screen; }; // xy: 2 / size in pixels
layout(location = 0) out vec2 outUv;
layout(location = 1) out vec4 outColor;
layout(location = 2) out float outEdge; // -1 and 1 at the edges to smooth, 0 without any
layout(location = 3) flat out float outRim;

void main() {
    Quad quad = quads[gl_InstanceIndex];
    vec2 corner = vec2(gl_VertexIndex & 1, gl_VertexIndex >> 1);
    vec4 side = corner.y == 0.0 ? quad.top : quad.bottom;
    vec2 position = corner.x == 0.0 ? side.xy : side.zw;
    outUv = mix(quad.uv.xy, quad.uv.zw, corner);
    outColor = quad.color;
    outEdge = (corner.y * 2.0 - 1.0) * quad.style.x;
    outRim = 1.0 - quad.style.y;
    gl_Position = vec4(position.x * screen.x - 1.0, 1.0 - position.y * screen.y, 0.0, 1.0);
}
