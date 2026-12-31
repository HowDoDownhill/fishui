shader_type canvas_item;

// Ribbon: translucent sheets rolling across the middle of the window, each with a bright crest.

#include "res://addons/fishui/assets/shaders/backgrounds/bg_common.gdshaderinc"
#include "res://addons/fishui/assets/shaders/backgrounds/bg_shapes.gdshaderinc"

const int SHEETS = 7;

void fragment() {
    float light = light_palette();
    vec2 window = window_shape(UV);
    vec2 p = vec2(UV.x * window.x, UV.y) * scale;
    float t = shape_time(TIME);

    vec3 col = mix(bg_color.rgb, mix(primary_color.rgb, secondary_color.rgb, UV.x), mix(0.15, 0.7, UV.y) * mix(1.0, 0.8, light));
    col = settle(col, light);

    vec3 spark = spark_color(light);
    vec3 sheet = mix(accent_color.rgb, spark, 0.35);
    float drift = texture(noise_map, vec2(p.x * 0.09 + t * 0.004, 0.3)).b - 0.5;
    for (int i = 0; i < SHEETS; i++) {
        float z = float(i) / float(SHEETS - 1);
        float y = 0.55 + 0.10 * sin(p.x * 1.6 + t * 0.21 + z * 1.05) + 0.045 * sin(p.x * 3.4 - t * 0.29 + z * 2.1) + drift * (0.10 + 0.08 * z);
        float d = UV.y - y;
        // The crest swells and thins along its length, and brightens where it swells.
        float swell = 0.5 + 0.5 * sin(p.x * 2.1 + z * 5.0 + t * 0.17);
        float width = 0.0008 + 0.0032 * swell * swell;
        float crest = 1.0 - smoothstep(width, width + max(window.y * 1.5, 0.0015), abs(d));
        float under = smoothstep(-window.y, window.y, d) * exp(-max(d, 0.0) * 8.0);
        float over = smoothstep(-window.y, window.y, -d) * exp(min(d, 0.0) * 26.0);
        col = mix(col, sheet, under * mix(0.085, 0.10, light) + over * 0.035);
        col = mix(col, spark, crest * (0.18 + 0.42 * swell));
    }

    COLOR = vec4(finish(col, UV, FRAGCOORD.xy, TIME), 1.0);
}
