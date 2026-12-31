shader_type canvas_item;

// Stars: four layers of stars drifting past at their own speed over faint clouds of the palette.

#include "res://addons/fishui/assets/shaders/backgrounds/bg_common.gdshaderinc"
#include "res://addons/fishui/assets/shaders/backgrounds/bg_shapes.gdshaderinc"

const int LAYERS = 4;

void fragment() {
    float light = light_palette();
    vec2 window = window_shape(UV);
    vec2 p = vec2(UV.x * window.x, UV.y) * scale;
    float t = shape_time(TIME);

    vec2 cloud = texture(noise_map, p * 0.28 + vec2(t * 0.002, 0.0)).rg;
    vec3 haze = mix(primary_color.rgb, secondary_color.rgb, smoothstep(0.3, 0.7, cloud.y));
    vec3 col = mix(bg_color.rgb, haze, smoothstep(0.25, 0.95, cloud.x) * mix(0.75, 0.9, light));
    col = settle(col, light);

    vec3 spark = spark_color(light);
    for (int i = 0; i < LAYERS; i++) {
        float z = float(i);
        // The first layer is nearest: larger, sparser and faster.
        float cells = 7.0 + z * 6.0;
        vec2 g = p * cells + vec2(t * (0.20 - 0.04 * z), z * 7.3);
        vec2 id = floor(g);
        vec3 h = hash32(id + z * 31.0);
        float d = length(fract(g) - 0.2 - 0.6 * h.xy);
        float exists = step(0.5 + 0.06 * z, h.z);
        float size = mix(0.6, 1.35, fract(h.z * 17.0));
        float pixel = window.y * scale * cells;
        // A core that never falls below a pixel, so a slow star does not flicker as it moves.
        float core = max(0.022 * size, pixel * 0.9);
        float twinkle = 0.72 + 0.28 * sin(t * (0.5 + h.x * 1.2) + h.y * 40.0);
        float star = (1.0 - smoothstep(core * 0.4, core * 1.5, d));
        float halo = (1.0 - smoothstep(0.0, core * 6.0, d));
        star += halo * halo * 0.22 * step(z, 1.5);
        col = mix(col, spark, clamp(star * exists * twinkle * (1.0 - z * 0.16) * mix(0.95, 0.75, light), 0.0, 1.0));
    }

    COLOR = vec4(finish(col, UV, FRAGCOORD.xy, TIME), 1.0);
}
