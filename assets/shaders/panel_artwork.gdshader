shader_type canvas_item;

// The picture's size on screen, in canvas units.
uniform vec2 art_size = vec2(800.0, 400.0);
uniform float corner_radius = 14.0;
// The height at the foot over which the picture melts into the panel.
uniform float fade_height = 120.0;
uniform float foot_dark : hint_range(0.0, 1.0) = 0.75;

varying vec2 local;

void vertex() {
    local = VERTEX;
}

void fragment() {
    vec4 art = texture(TEXTURE, UV);
    float down = clamp(local.y / max(art_size.y, 1.0), 0.0, 1.0);
    art.rgb *= 1.0 - foot_dark * smoothstep(0.35, 1.0, down);

    float fade = smoothstep(0.0, 1.0, clamp((art_size.y - local.y) / fade_height, 0.0, 1.0));

    // Only the top corners are the panel's.
    vec2 q = vec2(max(corner_radius - local.x, local.x - art_size.x + corner_radius), corner_radius - local.y);
    float pixel = max(fwidth(local.x), 0.0001);
    float corner = clamp((corner_radius - length(max(q, 0.0))) / pixel + 0.5, 0.0, 1.0);

    COLOR = vec4(art.rgb, art.a * fade * corner * COLOR.a);
}
