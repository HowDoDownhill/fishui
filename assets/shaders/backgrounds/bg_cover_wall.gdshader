shader_type canvas_item;

// Cover Wall: a tilted wall of covers that drifts slowly, dimmed toward the palette so text and cards on
// it stay readable. CoverWall packs the covers into one texture, so the wall costs one read per pixel.

#include "res://addons/fishui/assets/shaders/backgrounds/bg_common.gdshaderinc"

uniform sampler2D covers : source_color, filter_linear_mipmap, repeat_disable;
uniform int cover_count = 0;
// The covers and any blank cards among them, before the wall starts over.
uniform int cover_slots = 14;
uniform int row_step = 1;
// 0 shows blank cards, 1 shows the covers.
uniform float covers_shown : hint_range(0.0, 1.0) = 0.0;
// How far the wall is pulled toward the palette's background colour.
uniform float wall_dim : hint_range(0.0, 1.0) = 0.56;

// The grid of the texture, as in CoverWall.cs.
const vec2 GRID = vec2(8.0, 6.0);
const vec2 CELL = vec2(192.0, 256.0);
// A card and the gap around it, in window heights.
const vec2 CARD = vec2(0.195, 0.26);
const float GAP = 0.018;
const float CORNER = 0.012;
const float TILT = -0.21;

float hash(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

void fragment() {
    float pixel = max(abs(dFdy(UV.y)), 0.00001);
    float aspect = pixel / max(abs(dFdx(UV.x)), 0.00001);
    vec2 p = vec2((UV.x - 0.5) * aspect, UV.y - 0.5) / scale;
    p = mat2(vec2(cos(TILT), sin(TILT)), vec2(-sin(TILT), cos(TILT))) * p;
    float time = TIME * speed;

    vec2 pitch = CARD + GAP;
    p.y += time * 0.035;
    float row = floor(p.y / pitch.y);
    // Every other row slides the other way, very slowly.
    p.x += time * 0.02 * (mod(row, 2.0) * 2.0 - 1.0) + row * 0.07;
    vec2 cell = vec2(floor(p.x / pitch.x), row);
    vec2 at = (p - cell * pitch - GAP * 0.5) / CARD;

    vec2 q = abs(at - 0.5) * CARD - CARD * 0.5 + CORNER;
    float outside = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - CORNER;
    float card = 1.0 - smoothstep(-pixel, pixel, outside);

    float shade = hash(cell + 3.0);
    vec3 blank = mix(primary_color.rgb, secondary_color.rgb, shade) * (0.75 + 0.35 * (1.0 - at.y));
    vec3 cover = blank;
    float index = mod(cell.x + cell.y * float(row_step), float(cover_slots));
    if (index < float(cover_count) - 0.5) {
        vec2 slot = vec2(mod(index, GRID.x), floor(index / GRID.x));
        float lod = clamp(log2(CELL.y * pixel / CARD.y / scale), 0.0, 4.0);
        // Half a texel in from the cell's edge, so no neighbour bleeds in.
        vec2 inset = 0.5 * exp2(ceil(lod)) / CELL;
        vec2 inner = clamp(at, inset, 1.0 - inset);
        cover = mix(blank, textureLod(covers, (slot + inner) / GRID, lod).rgb, covers_shown);
    }

    vec3 wall = mix(cover, bg_color.rgb, wall_dim);
    // The gaps sit a little deeper than the covers.
    vec3 col = mix(bg_color.rgb * 0.8, wall, card);
    COLOR = vec4(finish(col, UV, FRAGCOORD.xy, TIME), 1.0);
}
