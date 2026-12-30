#version 450
layout(set = 2, binding = 0) uniform sampler2D hdr;
layout(set = 2, binding = 1) uniform sampler2D bloom;
layout(set = 3, binding = 0) uniform Finish {
    mat4 inverseViewProjection;
    mat4 previousViewProjection;
    vec4 eye;
    vec4 blur; // x: exposure time / time since the previous frame, y: longest blur (share of the height), z: vignette, w: alarm
    vec4 glow; // x: strength of the bloom
} finish;
layout(location = 0) in vec2 inNdc;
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

// How far this pixel's surface has moved across the screen while the shutter was open, in texture coordinates.
vec2 motion(float near) {
    vec4 far = finish.inverseViewProjection * vec4(inNdc, 0.0, 1.0);
    vec3 dir = normalize(far.xyz / far.w - finish.eye.xyz);
    // the point is eye + dir / near; multiplied by near, this also works for the infinitely distant sky
    vec4 before = finish.previousViewProjection * vec4(finish.eye.xyz * near + dir, near);
    if (before.w <= 0.0) return vec2(0.0);
    vec2 moved = (inNdc - before.xy / before.w) * vec2(0.5, -0.5) * finish.blur.x;
    vec2 size = vec2(textureSize(hdr, 0));
    float share = length(moved * size) / size.y;
    return share > finish.blur.y ? moved * finish.blur.y / share : moved;
}

vec3 blurred(vec4 center) {
    vec2 size = vec2(textureSize(hdr, 0)), uv = gl_FragCoord.xy / size;
    vec2 moved = motion(center.a);
    if (length(moved * size) < 0.75) return center.rgb;
    // noise instead of visible copies (Jimenez, "interleaved gradient noise")
    float dither = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715))));
    const int samples = 14;
    vec4 sum = vec4(center.rgb, 1.0);
    for (int i = 0; i < samples; i++) {
        vec4 other = textureLod(hdr, uv + moved * ((float(i) + dither) / float(samples) - 0.5), 0.0);
        // don't smear the sharp glider over the track
        if (other.a >= 0.0) sum += vec4(other.rgb, 1.0);
    }
    return sum.rgb / sum.a;
}

void main() {
    vec4 center = texelFetch(hdr, ivec2(gl_FragCoord.xy), 0);
    vec3 color = finish.blur.x > 0.0 && center.a >= 0.0 ? blurred(center) : center.rgb;
    if (finish.glow.x > 0.0) color += texture(bloom, vec2(inNdc.x, -inNdc.y) * 0.5 + 0.5).rgb * finish.glow.x;
    color *= 1.0 - finish.blur.z * smoothstep(0.5, 1.9, dot(inNdc, inNdc));
    color = mix(color, vec3(0.75, 0.02, 0.01), finish.blur.w * smoothstep(0.35, 2.0, dot(inNdc, inNdc)));
    vec3 c = neutral(color);
    // the swapchain is not an sRGB format, so encode here
    outColor = vec4(mix(c * 12.92, 1.055 * pow(c, vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)), 1.0);
}
