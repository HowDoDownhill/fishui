shader_type canvas_item;

// Rain: sheets of rain at three depths, falling through a slow mist.

#include "res://addons/fishui/assets/shaders/backgrounds/bg_common.gdshaderinc"
#include "res://addons/fishui/assets/shaders/backgrounds/bg_shapes.gdshaderinc"

const int DEPTHS = 3;

void fragment() {
    float light = light_palette();
    vec2 window = window_shape(UV);
    vec2 p = vec2(UV.x * window.x, UV.y) * scale;
    float t = shape_time(TIME);

    vec2 mist = texture(noise_map, p * 0.22 + vec2(t * 0.006, t * 0.002)).rg;
    vec3 tone = mix(primary_color.rgb, secondary_color.rgb, smoothstep(0.3, 0.7, mist.y));
    vec3 col = mix(bg_color.rgb, tone, 0.18 + 0.72 * smoothstep(0.25, 0.8, mist.x));
    col = settle(col, light);

    vec3 spark = spark_color(light);
    for (int i = 0; i < DEPTHS; i++) {
        float z = float(i);
        float columns = 24.0 + z * 24.0;
        // The wind leans the rain a little, the near sheets most.
        float x = (p.x + p.y * (0.075 - 0.01 * z)) * columns;
        float column = floor(x);
        vec3 h = hash32(vec2(column, z * 3.0 + 1.0));
        float fall = p.y * (0.75 + z * 0.3) - t * (0.62 + 0.3 * h.x) * (1.0 - z * 0.18) + h.y * 9.0;
        float y = fract(fall);
        // Each time a drop comes round it may stay away.
        float comes = step(0.34, hash12(vec2(column + z * 50.0, floor(fall))));
        float pixel = window.y * scale * columns;
        float width = max(0.055, pixel * 0.7);
        float across = 1.0 - smoothstep(width * 0.3, width + pixel * 0.5, abs(fract(x) - 0.3 - 0.4 * h.z));
        float tail = smoothstep(0.72, 0.985, y);
        float streak = across * tail * tail * (1.0 - smoothstep(0.985, 0.998, y));
        col = mix(col, spark, streak * comes * (0.55 - 0.13 * z) * mix(1.0, 0.85, light));
    }

    COLOR = vec4(finish(col, UV, FRAGCOORD.xy, TIME), 1.0);
}
