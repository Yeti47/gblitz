#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(location = 0) centroid in vec3 inPosition;
layout(location = 1) centroid in vec3 inNormal;
layout(location = 0) out vec4 outColor;

// The surface of the cloud layer. The layer's own mist (applyHaze) begins above it, so nobody sees themselves pass through.
void main() {
    vec2 place = inPosition.xz * 0.0055 + vec2(scene.haze.w * 0.004, 0.0);
    float distance = length(inPosition - scene.eye.xyz);
    // small billows on the large ones of the mesh. Far away, they would only flicker.
    float detail = 1.0 / (1.0 + distance / 2600.0);
    const float reach = 0.09;
    float height = billows(place);
    vec2 slope = vec2(billows(place + vec2(reach, 0.0)), billows(place + vec2(0.0, reach))) - height;
    vec3 n = normalize(inNormal);
    bool isTop = n.y > 0.0;
    n = normalize(n - vec3(slope.x, 0.0, slope.y) * (9.0 * detail));

    // light gets into clouds, and out again on the other side: there is no hard shadow
    float facing = dot(n, scene.sunDirection.xyz);
    float lit = smoothstep(-0.25, 0.85, facing);
    float hollow = smoothstep(0.25, 0.70, height);
    vec3 shaded = mix(scene.zenith.rgb * 1.5, scene.horizon.rgb * 0.55, 0.45);
    vec3 color = mix(shaded, scene.cloudColor.rgb * 1.18, lit) * mix(0.62, 1.08, hollow);
    // edges towards the sun shine
    vec3 view = normalize(inPosition - scene.eye.xyz);
    color += scene.sunColor.rgb * 0.10 * pow(max(dot(view, scene.sunDirection.xyz), 0.0), 6.0) * hollow;
    if (!isTop) {
        color = cloudLight(scene.cloud.x) * mix(0.70, 1.35, smoothstep(0.35, 0.70, height));
    }

    outColor = vec4(applyHaze(color, inPosition), nearness(inPosition));
}
