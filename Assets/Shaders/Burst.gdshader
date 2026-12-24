shader_type particles;

// What is thrown out of a point: sparks, drops, flakes or puffs fly off in a cone, slow down in the air, fall and bounce off the ground. A particle carries the streak it is drawn as in its own transform, since nothing else of it reaches the shader that draws it: the middle axis is the streak, the other two only hold its width.
uniform vec3 direction = vec3(0.0, 1.0, 0.0);
uniform float spread : hint_range(0.0, 1.0) = 1.0;
uniform vec2 speed = vec2(2.0, 6.0);
uniform float radius = 0.05;
uniform float squash = 0.0;
uniform vec3 pull = vec3(0.0, -12.0, 0.0);
uniform float drag = 1.0;
uniform float swirl = 0.0;
uniform float ground = -10000.0;
uniform float bounce = 0.35;
uniform vec2 size = vec2(0.02, 0.05);
uniform float swell = 0.0;
uniform float stretch = 0.03;
uniform float shrink = 1.0;
uniform float grow = 0.0;
uniform float rise = 0.0;
uniform vec2 life = vec2(0.5, 1.0);
uniform vec4 from = vec4(1.0);
uniform vec4 to = vec4(1.0, 1.0, 1.0, 0.0);
uniform vec3 travel = vec3(0.0);

float rand_from_seed(inout uint seed) {
	int k;
	int s = int(seed);
	if (s == 0) {
		s = 305420679;
	}
	k = s / 127773;
	s = 16807 * (s - k * 127773) - 2836 * k;
	if (s < 0) {
		s += 2147483647;
	}
	seed = uint(s);
	return float(seed % uint(65536)) / 65535.0;
}

uint hash(uint x) {
	x = ((x >> uint(16)) ^ x) * uint(73244475);
	x = ((x >> uint(16)) ^ x) * uint(73244475);
	x = (x >> uint(16)) ^ x;
	return x;
}

void start() {
	uint seed = hash(NUMBER + uint(1) + RANDOM_SEED);
	float pick = rand_from_seed(seed);
	float turn = rand_from_seed(seed) * TAU;
	float lean = mix(1.0, 1.0 - 2.0 * spread, rand_from_seed(seed));
	float haste = mix(speed.x, speed.y, pow(rand_from_seed(seed), 1.5));
	float girth = mix(size.x, size.y, rand_from_seed(seed));
	float span = mix(life.x, life.y, rand_from_seed(seed));
	vec3 offset = vec3(rand_from_seed(seed), rand_from_seed(seed), rand_from_seed(seed)) * 2.0 - 1.0;
	float behind = rand_from_seed(seed);
	float power = length(EMISSION_TRANSFORM[1].xyz);

	// The engine leaves it to the shader to throw fewer particles than the emitter holds.
	if (rand_from_seed(seed) > AMOUNT_RATIO) {
		ACTIVE = false;
	}

	if (RESTART_CUSTOM) {
		CUSTOM = vec4(pick, 0.0, girth * mix(1.0, power, swell), span);
	}

	if (RESTART_COLOR) {
		COLOR = from * (rise > 0.0 ? 0.0 : 1.0);
	}

	if (RESTART_VELOCITY) {
		// Any direction within a cone about the axis, which is the whole sphere when the spread is one.
		vec3 axis = normalize(direction);
		vec3 side = normalize(cross(axis, abs(axis.y) < 0.99 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0)));
		vec3 other = cross(axis, side);
		float level = sqrt(max(0.0, 1.0 - lean * lean));
		vec3 aim = axis * lean * (1.0 - squash) + (side * cos(turn) + other * sin(turn)) * max(level, squash * 0.4);
		VELOCITY = mat3(EMISSION_TRANSFORM) * normalize(aim) * haste;
	}

	if (RESTART_POSITION) {
		// An emitter that flies leaves its particles along the way it came in this frame, not in a heap at its end.
		TRANSFORM = mat4(1.0);
		TRANSFORM[3].xyz = (EMISSION_TRANSFORM * vec4(offset * radius, 1.0)).xyz - travel * behind;
	}
}

void process() {
	CUSTOM.y += DELTA / max(LIFETIME * CUSTOM.w, 0.001);
	float age = clamp(CUSTOM.y, 0.0, 1.0);

	if (CUSTOM.y >= 1.0) {
		ACTIVE = false;
	}

	float wander = CUSTOM.x * 40.0 + TIME * 3.0;
	VELOCITY += (pull + vec3(sin(wander), 0.3 * sin(wander * 0.7), cos(wander * 1.3)) * swirl) * DELTA;
	VELOCITY *= exp(-drag * DELTA);

	if (TRANSFORM[3].y < ground && VELOCITY.y < 0.0) {
		TRANSFORM[3].y = ground;
		VELOCITY = vec3(VELOCITY.x * 0.55, -VELOCITY.y * bounce, VELOCITY.z * 0.55);
	}

	float fast = length(VELOCITY);
	vec3 along = fast > 0.01 ? VELOCITY / fast : vec3(0.0, 1.0, 0.0);
	float width = max(CUSTOM.z * (1.0 + grow * (1.0 - (1.0 - age) * (1.0 - age))) * (1.0 - shrink * age), 0.0);
	TRANSFORM[0].xyz = vec3(width, 0.0, 0.0);
	TRANSFORM[1].xyz = along * max(width, fast * stretch);
	TRANSFORM[2].xyz = vec3(0.0, 0.0, width);
	COLOR = mix(from, to, age) * (rise > 0.0 ? smoothstep(0.0, rise, age) : 1.0);
}
