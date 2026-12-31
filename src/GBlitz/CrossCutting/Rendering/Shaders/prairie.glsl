// The plains, as the ground and the blades of grass on it both see them. Needs noise.glsl.

const float GrassTile = 21.0; // metres
const mat2 Turn = mat2(0.819, 0.574, -0.574, 0.819); // by 35 degrees
const vec2 WindWay = vec2(0.46, 0.89); // where the gusts below go

// How dark and green the grass is: 0 is dry, 1 is lush.
float lushAt(vec2 place) { return smoothstep(0.35, 0.65, billows(place * 0.0065, 4)); }

// Gusts that lay the grass over, from 0 to 1.
float gustAt(vec2 place, float time) {
    return smoothstep(0.50, 0.74, billows(place * vec2(0.021, 0.034) - time * vec2(0.20, 0.62), 3));
}

// Where there is soil instead of grass.
float bareAt(vec2 place) { return smoothstep(0.65, 0.76, billows(place * 0.017 + 30.0, 4)); }

// Where water stays, if the ground is level.
float puddleAt(vec2 place) { return smoothstep(0.70, 0.78, billows(place * 0.030 + 70.0, 3)); }

// The colour of the grass. In a gust, its pale undersides show.
vec3 grassColor(sampler2D map, vec2 place, vec3 tint, float lush, float gust) {
    vec3 grass = texture(map, place / GrassTile).rgb * 0.55 + texture(map, Turn * place / (GrassTile * 3.7)).rgb * 0.45;
    grass *= tint * mix(vec3(1.10, 1.08, 0.80), vec3(0.60, 0.80, 0.76), lush);
    return mix(grass, vec3(dot(grass, vec3(0.33))) * vec3(1.0, 1.05, 0.95), 0.35) * (0.80 + 1.15 * gust);
}
