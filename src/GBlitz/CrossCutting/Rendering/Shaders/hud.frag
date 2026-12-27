#version 450
layout(set = 2, binding = 0) uniform sampler2D atlas; // signed distances; the outline is at 0.5
layout(location = 0) in vec2 inUv;
layout(location = 1) in vec4 inColor;
layout(location = 2) in float inEdge;
layout(location = 3) flat in float inRim;
layout(location = 0) out vec4 outColor;

void main() {
    float d = texture(atlas, inUv).r;
    float pixel = max(fwidth(d), 1e-4);
    float fill = clamp((d - 0.5) / pixel + 0.5, 0.0, 1.0);
    // a soft dark rim keeps text readable in front of the sky
    float rim = smoothstep(0.10, 0.45, d) * 0.55 * inRim;
    float smoothEdge = clamp((1.0 - abs(inEdge)) / max(fwidth(inEdge), 1e-4), 0.0, 1.0);
    float opacity = inColor.a * smoothEdge;
    outColor = vec4(inColor.rgb * fill * opacity, max(fill, rim) * opacity);
}
