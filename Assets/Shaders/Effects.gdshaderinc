// What the shaders of the effects share: cards that turn to whoever looks, and marks laid onto whatever ground lies behind them.

// A number between 0 and 1 that stays the same for the same input.
float fx_chance(float seed) {
	return fract(sin(seed * 12.9898 + 4.1414) * 43758.5453);
}

// The place of a corner of a card that stands at its anchor and faces the eye.
vec3 fx_facing(vec3 anchor, vec2 corner, mat4 inv_view) {
	return anchor + inv_view[0].xyz * corner.x + inv_view[1].xyz * corner.y;
}

// The place of a corner of a card that runs along an axis and turns about it toward the eye.
vec3 fx_along(vec3 from, vec3 axis, float along, float across, float width, vec3 eye) {
	vec3 point = from + axis * along;
	vec3 side = cross(axis, eye - point);
	float lying = length(side);
	side = lying > 0.00001 ? side / lying : vec3(1.0, 0.0, 0.0);
	return point + side * across * width;
}

// The place in the world of whatever solid thing was drawn at a point of the screen, from the depth found there.
vec3 fx_behind(float depth, vec2 screen_uv, mat4 inv_projection, mat4 inv_view) {
	vec4 view = inv_projection * vec4(screen_uv * 2.0 - 1.0, depth, 1.0);
	return (inv_view * vec4(view.xyz / view.w, 1.0)).xyz;
}

// How level whatever lies at a place is, from 0 for a wall to 1 for a floor, read from how the place changes across the screen. It keeps a mark that is laid on the ground off whoever stands in it.
float fx_level(vec3 place) {
	vec3 normal = normalize(cross(dFdx(place), dFdy(place)));
	return smoothstep(0.3, 0.6, abs(normal.y));
}

// How far in front of the eye whatever solid thing was drawn at a point of the screen lies, from the depth found there.
float fx_reach(float depth, vec2 screen_uv, mat4 inv_projection) {
	vec4 view = inv_projection * vec4(screen_uv * 2.0 - 1.0, depth, 1.0);
	return -view.z / view.w;
}

// Where a place of the world lies inside a box, from -1 to 1 along each of its axes.
vec3 fx_within(vec3 place, mat4 box) {
	vec3 offset = place - box[3].xyz;
	return vec3(
		dot(offset, box[0].xyz) / dot(box[0].xyz, box[0].xyz),
		dot(offset, box[1].xyz) / dot(box[1].xyz, box[1].xyz),
		dot(offset, box[2].xyz) / dot(box[2].xyz, box[2].xyz));
}

// A line of light at a distance of zero: a keen core in a faint glow.
float fx_stroke(float off, float width) {
	float far = abs(off);
	return (1.0 - smoothstep(0.0, width, far)) + 0.3 * exp(-far / (width * 3.5));
}
