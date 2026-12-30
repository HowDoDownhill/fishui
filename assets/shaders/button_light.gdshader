shader_type canvas_item;

// Light on the raised face of a selected button or row: the cards' corner shine and soft rim, over
// the panels' wash and shade. It only draws white and black over what is there, so it reads no screen
// texture and costs next to nothing.

// The face's size and corner radius in canvas units.
uniform vec2 face_size = vec2(300.0, 52.0);
uniform float corner_radius = 10.0;
// 0 as the button is selected, 1 once the shine has slid into place.
uniform float lift : hint_range(0.0, 1.0) = 1.0;
uniform float top_light : hint_range(0.0, 1.0) = 0.08;
uniform float foot_shade : hint_range(0.0, 1.0) = 0.16;
uniform float shine_strength : hint_range(0.0, 1.0) = 0.16;
uniform float rim_strength : hint_range(0.0, 1.0) = 0.38;

// How far the shine reaches along a wide row, in heights of the row.
const float SHINE_REACH = 3.2;

// Distance inwards from the face's rounded edge.
float edge_distance(vec2 p) {
    vec2 q = abs(p - face_size * 0.5) - face_size * 0.5 + corner_radius;
    return corner_radius - length(max(q, 0.0)) - min(max(q.x, q.y), 0.0);
}

void fragment() {
    vec2 p = UV * face_size;
    float inwards = edge_distance(p);
    float pixel = max(fwidth(p.x), 0.0001);
    float inside = clamp(inwards / pixel + 0.5, 0.0, 1.0);

    float wash = pow(1.0 - UV.y, 1.5) * top_light;
    float shade = clamp(UV.y - 0.55, 0.0, 1.0) * foot_shade;

    // The same slant as card_shine.gdshader. A settings row can be twenty times wider than it is
    // tall, so the reach follows the height there and the width on a key or tile.
    float slant = p.x + p.y * 0.55;
    float reach = min(face_size.x, face_size.y * SHINE_REACH);
    float at = slant / reach;
    float end = mix(0.45, 0.92, lift);
    float shine = (1.0 - smoothstep(end - 0.04, end + 0.04, at)) * mix(1.0, 0.35, clamp(at / end, 0.0, 1.0)) * shine_strength;

    float rim = 1.0 - smoothstep(0.5, 2.5, inwards);
    float edge = rim * (1.0 - smoothstep(0.0, 1.4, slant / face_size.x)) * rim_strength;

    // Shade first, then the light, folded into one colour and one alpha.
    float light = 1.0 - (1.0 - wash) * (1.0 - shine) * (1.0 - edge);
    float alpha = 1.0 - (1.0 - shade) * (1.0 - light);
    COLOR = vec4(vec3(light / max(alpha, 0.0001)), alpha * inside * COLOR.a);
}
