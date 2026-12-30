shader_type canvas_item;

// Artwork: a game's or movie's picture across the whole window, dimmed toward the palette so text and
// cards on it stay readable. The Wallpaper background is this one with a picture that holds still.
// ArtBackground supplies the pictures and fades between them. With no picture it is a soft gradient of the palette.

#include "res://addons/fishui/assets/shaders/backgrounds/bg_common.gdshaderinc"

uniform sampler2D art_from : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D art_to : source_color, filter_linear_mipmap, repeat_disable;
// 1 where there is a picture, 0 for the gradient.
uniform float has_from = 0.0;
uniform float has_to = 0.0;
// 0 shows art_from, 1 shows art_to.
uniform float fade : hint_range(0.0, 1.0) = 1.0;
// How far the picture is pulled toward the palette's background colour.
uniform float art_dim : hint_range(0.0, 1.0) = 0.45;
// 1 lets the picture drift slowly. 0 holds it still and shows all of it that fits.
uniform float art_drift : hint_range(0.0, 1.0) = 1.0;

// Fills the window and keeps the picture's shape, cutting off what does not fit. The picture is a
// little larger than the window, which gives the slow drift room to move.
vec2 cover(vec2 uv, vec2 window, vec2 art, vec2 drift) {
    float window_shape = window.x / window.y;
    float art_shape = art.x / art.y;
    vec2 part = art_shape > window_shape ? vec2(window_shape / art_shape, 1.0) : vec2(1.0, art_shape / window_shape);
    return 0.5 + ((uv - 0.5) * mix(1.0, 0.95, art_drift) + drift * 0.024 * art_drift) * part;
}

void fragment() {
    vec2 window = 1.0 / max(abs(vec2(dFdx(UV.x), dFdy(UV.y))), vec2(0.00001));
    float time = TIME * speed;
    vec2 drift = vec2(sin(time * 0.31), cos(time * 0.23));

    vec3 plain = mix(bg_color.rgb, primary_color.rgb, clamp(1.0 - length(UV - vec2(0.3, 0.2)), 0.0, 1.0) * 0.8);
    vec3 from = texture(art_from, cover(UV, window, vec2(textureSize(art_from, 0)), drift)).rgb;
    vec3 to = texture(art_to, cover(UV, window, vec2(textureSize(art_to, 0)), drift)).rgb;
    from = mix(plain, mix(from, bg_color.rgb, art_dim), has_from);
    to = mix(plain, mix(to, bg_color.rgb, art_dim), has_to);

    COLOR = vec4(finish(mix(from, to, fade), UV, FRAGCOORD.xy, TIME), 1.0);
}
