// The wind, shared by everything that stands in it: plants lean with it in slow gusts, more the higher a point is above the origin of its model, so that a trunk and its leaves move as one.
global uniform vec3 wind;

vec3 wind_lean(vec3 vertex, mat4 model, float amount) {
	vec3 anchor = model[3].xyz;
	float phase = TIME * 1.3 + anchor.x * 0.37 + anchor.z * 0.53;
	vec3 push = wind * (0.55 + 0.45 * sin(phase) + 0.25 * sin(phase * 2.3 + 1.7));
	vec3 local = (transpose(mat3(model)) * push) / dot(model[0].xyz, model[0].xyz);
	return vec3(local.x, 0.0, local.z) * amount * max(vertex.y, 0.0);
}
