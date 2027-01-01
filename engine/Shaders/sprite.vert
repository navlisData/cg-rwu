#version 330 core

layout (location = 0) in vec2 aPosition;
layout (location = 1) in vec2 aTexCoord;
layout (location = 2) in vec4 aOverrideColor;
layout (location = 3) in float aBlendFactor;

out vec2 texCoord;
flat out vec4 overrideColor;
flat out float blendFactor;

uniform mat4 uViewProjection;

void main(void)
{
    texCoord = aTexCoord;
    overrideColor = aOverrideColor;
    blendFactor = aBlendFactor;

    gl_Position = uViewProjection * vec4(aPosition, 0.0, 1.0);
}
