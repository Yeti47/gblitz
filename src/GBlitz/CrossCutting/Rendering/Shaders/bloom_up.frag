#version 450
layout(set = 2, binding = 0) uniform sampler2D source;
layout(location = 0) in vec2 inNdc;
layout(location = 0) out vec4 outColor;

// Spreads an image over one of twice the size, to which it is added.
void main() {
    vec2 uv = vec2(inNdc.x, -inNdc.y) * 0.5 + 0.5;
    vec2 texel = 1.0 / vec2(textureSize(source, 0));
    vec3 sum = vec3(0.0);
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++)
            sum += textureLod(source, uv + vec2(x, y) * texel, 0.0).rgb * float((2 - abs(x)) * (2 - abs(y)));
    outColor = vec4(sum / 16.0, 0.0);
}
