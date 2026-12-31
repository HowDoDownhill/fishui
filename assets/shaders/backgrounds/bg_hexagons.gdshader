shader_type canvas_item;

// Hexagons: a floor of bevelled tiles, with light travelling under it from tile to tile.

#include "res://addons/fishui/assets/shaders/backgrounds/bg_common.gdshaderinc"
#include "res://addons/fishui/assets/shaders/backgrounds/bg_shapes.gdshaderinc"

const vec2 HEX = vec2(1.0, 1.7320508);

void fragment() {
    float light = light_palette();
    vec2 window = window_shape(UV);
    vec2 p = vec2(UV.x * window.x, UV.y) * scale;
    float t = shape_time(TIME);

    vec2 q = p * 9.0;
    vec4 cells = floor(vec4(q, q - vec2(0.5, 1.0)) / HEX.xyxy) + 0.5;
    vec4 offsets = vec4(q - cells.xy * HEX, q - (cells.zw + 0.5) * HEX);
    bool first = dot(offsets.xy, offsets.xy) < dot(offsets.zw, offsets.zw);
    vec2 at = first ? offsets.xy : offsets.zw;
    vec2 id = first ? cells.xy : cells.zw + 0.5;

    vec2 v = abs(at);
    float inwards = 0.5 - max(dot(v, HEX * 0.5), v.x);
    float pixel = window.y * scale * 9.0;
    float g = hash12(id * 2.0);

    // The light under the floor is a slow field, so neighbours light up together.
    float field = texture(noise_map, id * 0.034 + vec2(t * 0.006, -t * 0.004)).r;
    float pulse = smoothstep(0.5, 0.82, field + 0.10 * sin(t * 0.5 + g * 6.2832));
    vec3 tone = mix(primary_color.rgb, secondary_color.rgb, smoothstep(0.3, 0.7, texture(noise_map, id * 0.022 + 0.5).g));
    vec3 col = mix(bg_color.rgb, tone, 0.16 + 0.12 * g + 0.55 * pulse);
    col = settle(col, light);

    // The bevel catches light on the side facing the top left and falls away on the other.
    vec2 side = v.x > dot(v, HEX * 0.5) ? vec2(sign(at.x), 0.0) : normalize(sign(at) * HEX);
    float facing = dot(side, normalize(vec2(-0.6, -0.8)));
    float bevel = 1.0 - smoothstep(0.03, 0.03 + max(pixel, 0.05), inwards);
    col += (facing > 0.0 ? 1.0 : 0.8) * facing * bevel * mix(0.055, 0.05, light);
    col = mix(col, accent_color.rgb, bevel * pulse * mix(0.22, 0.30, light));

    // The gap between tiles.
    float tile = smoothstep(0.018 - pixel * 0.5, 0.018 + pixel, inwards);
    col = mix(bg_color.rgb * mix(0.6, 0.9, light), col, tile);

    COLOR = vec4(finish(col, UV, FRAGCOORD.xy, TIME), 1.0);
}
