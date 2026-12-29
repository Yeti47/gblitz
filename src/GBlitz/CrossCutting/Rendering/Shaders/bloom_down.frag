#version 450
layout(set = 2, binding = 0) uniform sampler2D source;
layout(set = 3, binding = 0) uniform Bloom { vec4 values; } bloom; // x: brightness it starts at, 0 to keep everything
layout(location = 0) in vec2 inNdc;
layout(location = 0) out vec4 outColor;

// One pixel of the source. A NaN or infinite one, averaged in, would end up as a large black block.
vec3 take(vec2 uv) {
    vec3 color = textureLod(source, uv, 0.0).rgb;
    return any(isnan(color)) || any(isinf(color)) ? vec3(0.0) : color;
}

// Halves an image. From the scene, only what is brighter than a threshold is kept.
void main() {
    vec2 uv = vec2(inNdc.x, -inNdc.y) * 0.5 + 0.5;
    vec2 texel = 1.0 / vec2(textureSize(source, 0));
    vec3 sum = take(uv) * 4.0;
    sum += take(uv + texel * vec2(-1.0, -1.0));
    sum += take(uv + texel * vec2(1.0, -1.0));
    sum += take(uv + texel * vec2(-1.0, 1.0));
    sum += take(uv + texel * vec2(1.0, 1.0));
    vec3 color = sum / 8.0;
    if (bloom.values.x > 0.0) {
        float peak = max(color.r, max(color.g, color.b));
        // a single very bright pixel must not flicker as a large blot
        color *= max(peak - bloom.values.x, 0.0) / max(peak, 1e-4) * min(1.0, 8.0 / max(peak, 1e-4));
    }
    outColor = vec4(color, 0.0);
}
