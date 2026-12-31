shader_type canvas_item;

// Embers: sparks rising from a fire below the window, in the colours of the palette.

#include "res://addons/fishui/assets/shaders/backgrounds/bg_common.gdshaderinc"
#include "res://addons/fishui/assets/shaders/backgrounds/bg_shapes.gdshaderinc"

const int DEPTHS = 5;

void fragment() {
    float light = light_palette();
    vec2 window = window_shape(UV);
    vec2 p = vec2(UV.x * window.x, UV.y) * scale;
    float t = shape_time(TIME);

    vec3 glow = mix(secondary_color.rgb, accent_color.rgb, mix(0.32, 0.4, light));
    float smoke = texture(noise_map, p * vec2(0.36, 0.24) + vec2(t * 0.004, t * 0.022)).r;
    float lick = texture(noise_map, p * vec2(0.55, 0.30) + vec2(-t * 0.006, t * 0.040)).g;
    float low = UV.y * UV.y;
    vec3 col = mix(bg_color.rgb, primary_color.rgb, 0.25 + 0.45 * low);
    col = mix(col, glow, low * UV.y * (0.25 + 0.95 * smoothstep(0.25, 0.8, smoke * 0.5 + lick * 0.5)) * mix(0.75, 0.6, light));
    col = settle(col, light);

    // The hottest sparks are nearly white, and on a light palette they are the deepest.
    vec3 hot = mix(mix(accent_color.rgb, vec3(1.0, 0.95, 0.85), 0.55), accent_color.rgb * 0.72, light);
    vec3 cool = mix(accent_color.rgb, glow, mix(0.35, 0.1, light));
    for (int i = 0; i < DEPTHS; i++) {
        float z = float(i);
        float cells = 4.0 + z * 2.6;
        vec2 g = vec2(p.x + 0.03 * sin(p.y * 7.0 + t * 0.5 + z * 2.0), p.y + t * (0.05 + 0.012 * z)) * cells;
        vec2 id = floor(g);
        vec3 h = hash32(id + z * 13.0);
        float d = length(fract(g) - 0.22 - 0.56 * h.xy);
        float flicker = 0.62 + 0.38 * sin(t * (1.2 + 2.4 * h.x) + h.y * 30.0);
        float pixel = window.y * scale * cells;
        float core = max(0.020 + 0.018 * h.y, pixel * 0.9);
        float body = 1.0 - smoothstep(core * 0.4, core * 1.4, d);
        float halo = 1.0 - smoothstep(0.0, core * 5.0, d);
        float life = step(0.52, h.z) * flicker * (0.30 + 0.70 * UV.y);
        col = mix(col, cool, halo * halo * 0.28 * life);
        col = mix(col, mix(cool, hot, h.x), body * life);
    }

    COLOR = vec4(finish(col, UV, FRAGCOORD.xy, TIME), 1.0);
}
