#version 450
layout(set = 2, binding = 0) uniform sampler2D atlas; // signed distances; the outline is at 0.5
layout(location = 0) in vec2 inUv;
layout(location = 1) in vec4 inColor;
layout(location = 0) out vec4 outColor;

void main() {
    float d = texture(atlas, inUv).r;
    float pixel = max(fwidth(d), 1e-4);
    float fill = clamp((d - 0.5) / pixel + 0.5, 0.0, 1.0);
    // a soft dark rim keeps text readable in front of the sky
    float rim = smoothstep(0.10, 0.45, d) * 0.55;
    float alpha = max(fill, rim) * inColor.a;
    outColor = vec4(inColor.rgb * fill * inColor.a, alpha);
}
