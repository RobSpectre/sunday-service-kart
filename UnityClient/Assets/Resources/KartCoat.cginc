// Wet paint in the rest pose of a kart or driver, so it sticks to arms and
// wheels as they move. paint-coat.js draws the same coat in the browser.
#define COAT_LAYERS 4
float4 _CoatSpot[COAT_LAYERS], _CoatPaint[COAT_LAYERS], _CoatAge[COAT_LAYERS];
float4 _CoatRest, _CoatBody, _CoatScale;
float _CoatTime;

float CoatHash(float3 p)
{
    p = frac(p*.3183099 + float3(.71,.113,.419));
    p *= 17;
    return frac(p.x*p.y*p.z*(p.x+p.y+p.z));
}

float CoatNoise(float3 x)
{
    float3 i = floor(x), f = frac(x);
    f = f*f*(3-2*f);
    float2 e = float2(0,1);
    return lerp(
        lerp(lerp(CoatHash(i),CoatHash(i+e.yxx),f.x),lerp(CoatHash(i+e.xyx),CoatHash(i+e.yyx),f.x),f.y),
        lerp(lerp(CoatHash(i+e.xxy),CoatHash(i+e.yxy),f.x),lerp(CoatHash(i+e.xyy),CoatHash(i+e.yyy),f.x),f.y),f.z);
}

// Colour and coverage of the wet paint here, with its thickness in height.
half4 WetCoat(float3 p, out float height)
{
    float broad = CoatNoise(p*2.3+4), fine = CoatNoise(p*7.1);
    float column = smoothstep(.15,.85,CoatNoise(float3(p.x*5.3,2.7,p.z*5.3)));
    // One runnel per cell of the plan view: a finger with a rounded tip on
    // the way down, and the thinner trail it leaves above.
    float2 cell = floor(p.xz*4.4);
    float2 pick = float2(CoatHash(float3(cell,1.3)),CoatHash(float3(cell,5.9)));
    float gap = length(frac(p.xz*4.4)-.5-.38*(pick-.5))/4.4;
    float finger = smoothstep(.095,.025,gap)*(.25+pick.x);
    float trail = smoothstep(.05,0,gap)*(.2+pick.y);
    float wary = _CoatBody.z*smoothstep(_CoatBody.w-.12,_CoatBody.w+.12,p.z);
    float level = pow(max(0,(p.y-_CoatBody.x)/_CoatBody.y),_CoatRest.w);
    // Slow streaks through the coat, and beads sliding down the runnels.
    float flow = CoatNoise(float3(p.x*8,p.y*1.9+_CoatTime*.4,p.z*8));
    float bead = frac(p.y*.9+_CoatTime*.33+pick.y*3);
    bead = smoothstep(0,.14,bead)*(1-bead)*(1-bead);
    half4 wet = 0;
    height = 0;
    for (int i = 0; i < COAT_LAYERS; i++)
    {
        float reach = _CoatSpot[i].w, age = _CoatTime-_CoatAge[i].x;
        if (reach > 0 && age >= 0)
        {
            float spent = saturate(age/_CoatAge[i].y);
            float lobe = _CoatAge[i].z > .5 ? 1-broad : broad;
            // Runs lengthen under their own weight, one column faster than the next.
            float3 q = p-_CoatSpot[i].xyz;
            float sag = _CoatBody.y*(.04+.3*column+.95*finger)*(1-exp(-.3*age));
            if (q.y < 0) q.y = min(0,q.y+sag);
            float d = length(q)-reach*smoothstep(-.03,.16,age);
            float h = (lobe-.5)*(.3+.26*reach)+(fine-.5)*.17-d;
            // Loose flecks outside the splat, and gaps for the colour below it.
            h = max(h,min((fine-.7)*1.4,.55*reach+.3-d));
            h = min(h,(1-lobe)*.8+(fine-.5)*.14+_CoatPaint[i].w+.5*max(0,-d/reach));
            // The coat lets go from the top. Heavy columns hang on the longest.
            float front = 1.27-1.43*pow(spent,1.4)+((column-.5)*.3+trail*.5)*min(1,3-3*spent)+(lobe-.5)*.2;
            h = min(h,(front-level)*_CoatBody.y*.7);
            // Tyres and faces only ever catch a few spots.
            h = min(h,(fine-.66)*.7+(lobe-.5)*.5+1.2*(1-wary));
            float cover = smoothstep(0,clamp(fwidth(h),.008,.2),h);
            float thin = 1-saturate(h/.15);
            half3 tint = _CoatPaint[i].rgb*lerp(.6,1,smoothstep(0,.055,h))*(.87+.24*flow);
            wet = half4(lerp(wet.rgb,tint,cover),max(wet.a,cover));
            height = lerp(height,height*.4+1-thin*thin,smoothstep(0,.07,h));
        }
    }
    height += wet.a*(.42*flow+.9*finger*bead);
    return wet;
}

// The thickness tilts the surface normal, so edges and runs catch the light.
half3 CoatNormal(half3 n, float3 eye, float height)
{
    float3 across = -ddx(eye), up = -ddy(eye);
    float3 r1 = cross(up,n), r2 = cross(n,across);
    float area = dot(across,r1);
    float3 slope = sign(area)*(ddx(height)*r1+ddy(height)*r2)*.085;
    return normalize(lerp(n,normalize(abs(area)*n-slope+n*1e-9),.85));
}
