// Shared by the backgrounds drawn from small shapes and soft clouds. Include it after bg_common.

// The palette's accent, as in Appearance.Accent: pale on dark palettes, deep on light ones.
uniform vec4 accent_color : source_color = vec4(0.78, 0.84, 0.97, 1.0);
// Ready-made noise that repeats without a seam. Red and green are two fields of soft clouds, blue is
// rounder hills. One read costs far less than building noise from hashes.
uniform sampler2D noise_map : filter_linear, repeat_enable;

const vec3 LUMA = vec3(0.2126, 0.7152, 0.0722);

float hash12(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

// The centre of a cell, drifting around on its own path. The backgrounds that look at nine cells for
// every pixel use it, so it takes one sine and no more.
vec2 drifting_point(vec2 cell, float time, float reach) {
    vec2 h = fract(vec2(26214.4, 3276.8) * sin(dot(cell, vec2(41.0, 289.0))));
    vec2 way = abs(fract(h + time * (0.75 + 0.5 * h.yx)) * 2.0 - 1.0);
    return 0.5 + reach * (way * way * (6.0 - 4.0 * way) - 1.0);
}

vec3 hash32(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yxz + 33.33);
    return fract((p3.xxy + p3.yzz) * p3.zyx);
}

// 1 on a light palette, 0 on a dark one. Appearance.IsLightBackground draws the same line.
float light_palette() {
    return step(0.5, dot(bg_color.rgb, LUMA));
}

// The colour of the smallest, brightest things: near white over a dark palette, deep accent over a light one.
vec3 spark_color(float light) {
    return mix(mix(accent_color.rgb, vec3(1.0), 0.45), accent_color.rgb * 0.8, light);
}

// Keeps wide areas away from the brightness of the text that lies on them: a ceiling on dark
// palettes, a floor on light ones. Small sparks go on afterwards and may pass it.
vec3 settle(vec3 col, float light) {
    float lum = dot(col, LUMA);
    vec3 dark = col * (lum > 0.16 ? (0.16 + (lum - 0.16) * 0.45) / lum : 1.0);
    vec3 pale = col + max(0.0, 0.66 - lum) * 0.75;
    return mix(dark, pale, light);
}

// How fast the clock runs here. The numbers in these shaders are per second at the usual speed of 0.2.
float shape_time(float time) {
    return time * speed * 5.0;
}

// The size of a pixel in window heights, and the window's shape.
vec2 window_shape(vec2 uv) {
    float pixel = max(abs(dFdy(uv.y)), 0.00001);
    return vec2(pixel / max(abs(dFdx(uv.x)), 0.00001), pixel);
}
