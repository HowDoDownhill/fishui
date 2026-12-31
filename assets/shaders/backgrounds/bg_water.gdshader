shader_type canvas_item;

// Water: light through a rippled surface, drawn as a net of bright lines moving over the floor of a pool.

#include "res://addons/fishui/assets/shaders/backgrounds/bg_common.gdshaderinc"
#include "res://addons/fishui/assets/shaders/backgrounds/bg_shapes.gdshaderinc"

// The two nearest of the points drifting around their cells. Between two points lies a line of light.
vec2 nearest_two(vec2 q, float t) {
    vec2 cell = floor(q);
    vec2 at = fract(q);
    vec2 best = vec2(9.0);
    for (int y = -1; y <= 1; y++) {
        for (int x = -1; x <= 1; x++) {
            vec2 step_to = vec2(float(x), float(y));
            vec3 h = hash32(cell + step_to);
            vec2 away = step_to + 0.5 + 0.38 * sin(t * (0.7 + 0.5 * h.z) + 6.2832 * h.xy) - at;
            float d = dot(away, away);
            best = d < best.x ? vec2(d, best.x) : vec2(best.x, min(best.y, d));
        }
    }
    return sqrt(best);
}

void fragment() {
    float light = light_palette();
    vec2 window = window_shape(UV);
    vec2 p = vec2(UV.x * window.x, UV.y) * scale;
    float t = shape_time(TIME);

    // The surface bends the net, and a second, finer net comes from the noise map for a few more lines.
    vec2 bend = vec2(texture(noise_map, p * 0.13 + vec2(t * 0.005, t * 0.003)).b, texture(noise_map, p * 0.13 + vec2(0.45 - t * 0.004, 0.2)).b) - 0.5;
    vec2 q = p * vec2(3.0, 3.6) + bend * 0.9;
    vec2 near = nearest_two(q, t * 0.55);
    float gap = near.y - near.x;
    float net = 1.0 / (1.0 + gap * gap * 260.0) + 0.35 / (1.0 + gap * 9.0);
    float ripple = texture(noise_map, p * 0.27 - bend * 0.10 - vec2(t * 0.008, -t * 0.011)).b;
    float fine = 1.0 - smoothstep(0.0, 0.055, abs(ripple - 0.5));
    // The light gathers in some places and thins out in others.
    float pool = smoothstep(0.25, 0.75, texture(noise_map, p * 0.16 + vec2(-t * 0.004, 0.4)).b);

    float depth = UV.y;
    vec3 col = mix(mix(secondary_color.rgb, primary_color.rgb, depth) * mix(1.1, 1.0, light), bg_color.rgb, 0.15 + 0.6 * depth);
    col = settle(col, light);
    float glow = clamp(net * (0.35 + 0.65 * pool) + fine * 0.22 * pool, 0.0, 1.0);
    vec3 beam = mix(mix(accent_color.rgb, vec3(1.0), 0.25), vec3(1.0), light);
    col = mix(col, beam, glow * mix(0.58, 0.78, light) * (1.0 - 0.62 * depth));

    COLOR = vec4(finish(col, UV, FRAGCOORD.xy, TIME), 1.0);
}
