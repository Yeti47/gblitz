#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
layout(location = 0) centroid in vec3 inPosition;
layout(location = 1) centroid in vec3 inNormal;
layout(location = 3) centroid in vec2 inLight; // x: how much sun gets here past other heaps, y: how open it is to the sky
layout(location = 0) out vec4 outColor;

// The surface of the cloud layer. Inside of it, the layer's own mist (applyHaze) hides the surface before anybody passes
// through. From above, that mist would only wash out its shape.
void main() {
    vec2 place = inPosition.xz * 0.0085 + vec2(scene.haze.w * 0.006, 0.0);
    float distance = length(inPosition - scene.eye.xyz);
    // small heaps on the large ones of the mesh. Far away, they would only flicker.
    float detail = 1.0 / (1.0 + distance / 2200.0);
    const float reach = 0.07;
    float height = billows(place, 4);
    vec2 slope = vec2(billows(place + vec2(reach, 0.0), 4), billows(place + vec2(0.0, reach), 4)) - height;
    vec3 n = normalize(inNormal);
    bool isTop = n.y > 0.0;
    if (!isTop) {
        vec3 below = cloudLight(scene.cloud.x) * mix(0.70, 1.35, smoothstep(0.35, 0.70, height));
        outColor = vec4(applyHaze(below, inPosition), nearness(inPosition));
        return;
    }

    n = normalize(n - vec3(slope.x, 0.0, slope.y) * (4.5 * detail));
    // light gets into clouds, and out again on the other side: there is no hard shadow
    float lit = smoothstep(-0.35, 0.75, dot(n, scene.sunDirection.xyz)) * inLight.x;
    float hollow = mix(0.84, 1.06, smoothstep(0.30, 0.68, height)) * mix(0.72, 1.0, inLight.y);
    vec3 shaded = scene.zenith.rgb * 0.75 + scene.horizon.rgb * 0.30;
    vec3 color = mix(shaded, scene.cloudColor.rgb * 1.25, lit) * hollow;
    // towards the sun, their edges shine
    vec3 view = normalize(inPosition - scene.eye.xyz);
    float ahead = pow(max(dot(view, scene.sunDirection.xyz), 0.0), 5.0);
    color += scene.sunColor.rgb * 0.16 * ahead * pow(1.0 - max(dot(n, -view), 0.0), 2.0) * inLight.y;

    // wisps float above them: each layer moves past the ones below it when the eye does
    float steep = max(-view.y, 0.12), wisps = 0.0;
    for (int i = 0; i < 3; i++) {
        float height = 14.0 + 22.0 * float(i);
        vec2 at = (inPosition.xz - view.xz / steep * height) * 0.0052 + scene.haze.w * vec2(0.010, 0.004) * float(i + 1) + 13.0 * float(i);
        wisps += mix(0.42, smoothstep(0.42, 0.78, billows(at, 3)), detail) * 0.30;
    }
    // a long way through the mist at their edges makes these soft
    float edge = 1.0 - max(dot(n, -view), 0.0);
    float veil = clamp(wisps * mix(0.65, 1.25, edge * edge), 0.0, 0.85);
    vec3 mist = veilColor(view) * mix(0.72, 1.0, inLight.y) * mix(0.80, 1.05, lit);
    color = mix(color, mist, scene.cloud.w > 0.0 ? veil : 0.0);
    color = applyVeil(color, inPosition - scene.eye.xyz);

    float above = smoothstep(scene.cloud.y - 5.0, scene.cloud.y + 60.0, scene.eye.y);
    color = mix(applyLayers(color, inPosition - scene.eye.xyz, false), color, above);
    outColor = vec4(applyAir(color, inPosition), nearness(inPosition));
}
