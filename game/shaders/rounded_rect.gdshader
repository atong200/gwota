// Rounds the corners of a control (alpha mask from a rounded-rectangle distance, anti-aliased over one pixel).
// size_px is the control size; VERTEX is local, so it spans 0..size_px whatever texture region is drawn.
// radii_px: top-left, top-right, bottom-right, bottom-left.
shader_type canvas_item;

uniform vec2 size_px = vec2(1.0);
uniform vec4 radii_px = vec4(0.0);

varying vec2 local_pos;

void vertex() {
	local_pos = VERTEX;
}

void fragment() {
	vec2 half_size = size_px * 0.5;
	vec2 p = local_pos - half_size;
	float corner = p.x < 0.0 ? (p.y < 0.0 ? radii_px.x : radii_px.w) : (p.y < 0.0 ? radii_px.y : radii_px.z);
	float radius = min(corner, min(half_size.x, half_size.y));
	vec2 q = abs(p) - (half_size - vec2(radius));
	float distance = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
	COLOR.a *= clamp(0.5 - distance, 0.0, 1.0);
}