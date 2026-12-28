// Shared by the sky and by everything that fades into it.
float3 DuskSky(float3 d){
float h=max(d.y,0);
float3 c=lerp(float3(1,.39,.113),float3(.32,.153,.205),smoothstep(-.02,.31,h));
c=lerp(c,float3(.084,.084,.186),smoothstep(.18,.58,h));
float s=distance(d,normalize(float3(.057,.077,1)));
return c+float3(1,.42,.097)*(.54*exp(-8*s)+.42*exp(-25*s));}
