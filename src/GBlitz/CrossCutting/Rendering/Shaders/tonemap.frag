#version 450
layout(set = 2, binding = 0) uniform sampler2D hdr;
layout(location = 0) out vec4 outColor;

// Khronos PBR Neutral: keeps saturated paint colours close to how they were authored.
vec3 neutral(vec3 color) {
    const float start = 0.8 - 0.04, desaturation = 0.15;
    float x = min(color.r, min(color.g, color.b));
    color -= x < 0.08 ? x - 6.25 * x * x : 0.04;
    float peak = max(color.r, max(color.g, color.b));
    if (peak < start) return color;
    float d = 1.0 - start, newPeak = 1.0 - d * d / (peak + d - start);
    color *= newPeak / peak;
    return mix(color, vec3(newPeak), 1.0 - 1.0 / (desaturation * (peak - newPeak) + 1.0));
}

void main() {
    vec3 c = neutral(texelFetch(hdr, ivec2(gl_FragCoord.xy), 0).rgb);
    // the swapchain is not an sRGB format, so encode here
    outColor = vec4(mix(c * 12.92, 1.055 * pow(c, vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)), 1.0);
}
