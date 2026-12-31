shader_type canvas_item;

// Crystal style panel: a thick, nearly clear pane. The background shows through with a light blur, and
// the bevel along the edge bends it like a lens.

uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_linear_mipmap;
// The colour the pane tints toward, and by how much. The names match mica_panel.gdshader.
uniform vec4 mix_color : source_color = vec4(0.0, 0.0, 0.0, 0.3);
uniform float luminosity_floor : hint_range(0.0, 1.0) = 0.0;
uniform float corner_radius = 22.0;
// 1 for a panel over other content, which needs a stronger blur to stay readable.
instance uniform float floating : hint_range(0.0, 1.0) = 0.0;

// The width of the bevel and how far it bends the background, in canvas units.
const float BEVEL = 20.0;
const float BEND = 26.0;
const float BLUR = 9.0;
const float FLOATING_BLUR = 34.0;
const int TAPS = 8;
// Between these the pane holds the brightness back, so its text stays readable over a bright picture.
const float DARK_CEILING = 0.20;
const float LIGHT_FLOOR = 0.70;
const vec3 LUMA = vec3(0.2126, 0.7152, 0.0722);

varying vec2 local;

void vertex() {
    local = VERTEX;
}

float dither(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

void fragment() {
    vec2 texel = 1.0 / vec2(textureSize(screen_texture, 0));
    // One screen pixel in canvas units, and the panel's size from how fast UV crosses it.
    float unit = max(fwidth(local.x), 0.0001);
    vec2 panel_size = unit / max(vec2(fwidth(UV.x), fwidth(UV.y)), vec2(0.000001));
    vec2 p = (UV - 0.5) * panel_size;

    vec2 q = abs(p) - panel_size * 0.5 + corner_radius;
    float inwards = corner_radius - length(max(q, 0.0)) - min(max(q.x, q.y), 0.0);
    vec2 outwards = q.x > 0.0 && q.y > 0.0 ? normalize(q) : (q.x > q.y ? vec2(1.0, 0.0) : vec2(0.0, 1.0));
    outwards *= sign(p);

    // The bevel is a quarter circle: steep at the edge and level where the flat pane begins.
    float slope = 1.0 - clamp(inwards / BEVEL, 0.0, 1.0);
    vec2 bend = -outwards * slope * slope * BEND / unit * texel;
    vec2 at = SCREEN_UV + bend;

    float radius = mix(BLUR, FLOATING_BLUR, floating) / unit;
    float lod = max(0.0, log2(max(radius * sqrt(3.14159265 / float(TAPS)), 1.0)));
    vec3 through = vec3(0.0);
    for (int i = 0; i < TAPS; i++) {
        float r = sqrt((float(i) + 0.5) / float(TAPS));
        float a = float(i) * 2.399963;
        through += textureLod(screen_texture, at + vec2(cos(a), sin(a)) * r * radius * texel, lod).rgb;
    }
    through /= float(TAPS);

    // Clear crystal deepens the colours behind it a little.
    float grey = dot(through, LUMA);
    through = max(mix(vec3(grey), through, 1.25), vec3(0.0));

    vec3 pane = mix(through, mix_color.rgb, mix(mix_color.a, 0.62, floating));
    float lum = dot(pane, LUMA);
    if (dot(mix_color.rgb, LUMA) > 0.5) {
        pane += max(0.0, LIGHT_FLOOR - lum) * 0.85;
    } else {
        pane *= lum > DARK_CEILING ? (DARK_CEILING + (lum - DARK_CEILING) * 0.35) / lum : 1.0;
        pane += max(0.0, luminosity_floor - lum);
    }
    pane += (dither(FRAGCOORD.xy) - 0.5) / 255.0;
    COLOR = vec4(pane, 1.0);
}
