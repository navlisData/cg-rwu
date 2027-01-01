#version 330 core

layout (location = 0) in vec3 aStart;
layout (location = 1) in float aStartTime;
layout (location = 2) in vec3 aVelocity;
layout (location = 3) in float aLifetime;
layout (location = 4) in vec4 aColor;
layout (location = 5) in float aSize;
layout (location = 6) in float aGravity;
layout (location = 7) in float aGroundHeight;
layout (location = 8) in float aIsFlat;

flat out vec4 color;

uniform mat4 uViewProjection;
uniform float uTime;
uniform float uDrawFlat;

// Distance of flat particles to the surface below them.
const float surfaceOffset = 0.05;

void main()
{
    color = aColor;

    float age = uTime - aStartTime;
    if (age >= aLifetime || aIsFlat != uDrawFlat)
    {
        // Outside the screen, so nothing is drawn.
        gl_Position = vec4(2.0, 2.0, 2.0, 1.0);
        return;
    }

    vec3 start = vec3(aStart.xy, max(aStart.z, aGroundHeight));
    float flightTime = age;
    if (aGravity > 0.0)
    {
        float height = start.z - aGroundHeight;
        float landing = (aVelocity.z + sqrt(aVelocity.z * aVelocity.z + 2.0 * aGravity * height)) / aGravity;
        flightTime = min(age, landing);
    }

    vec3 position = start + aVelocity * flightTime;
    position.z -= 0.5 * aGravity * flightTime * flightTime;

    float remaining = 1.0 - age / aLifetime;
    vec2 corner = vec2(gl_VertexID & 1, gl_VertexID >> 1);
    if (aIsFlat > 0.0)
    {
        color.a *= remaining;
        position += vec3((corner - 0.5) * aSize, 0.0) + vec3(0.0, -surfaceOffset, surfaceOffset);
    }
    else
    {
        // Shrinks in the last third of its life.
        float size = aSize * min(1.0, 3.0 * remaining);
        position += vec3((corner.x - 0.5) * size, 0.0, corner.y * size);
    }

    gl_Position = uViewProjection * vec4(position, 1.0);
}
