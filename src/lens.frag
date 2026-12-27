precision highp float;
uniform vec3 iResolution;
uniform float iTime;
uniform vec2 iMouse;
uniform sampler2D iChannel0;
uniform vec3 shape;
uniform float hasBackdrop;

uniform float frost;
vec3 frosted(vec2 uv,float radius){
 // Sample a disk, weighting points near the lens center more strongly.
 vec2 stepUV=radius/iResolution.xy;
 vec3 sum=texture2D(iChannel0,uv).rgb;
 float norm=1.;
 for(int i=0;i<32;i++){
   float t=(float(i)+.5)/32.;
   float a=float(i)*2.399963;
   float weight=1.-.80*t;
   sum+=weight*texture2D(iChannel0,uv+stepUV*sqrt(t)*vec2(cos(a),sin(a))).rgb;
   norm+=weight;
 }
 return sum/norm;
}
void main(){
 vec2 res=iResolution.xy;
 vec2 uv=vec2(gl_FragCoord.x,res.y-gl_FragCoord.y)/res;
 vec2 p=uv-.5;
 vec2 m=uv-iMouse;
 float k=shape.y;
 float radius=shape.x;
 vec2 q=abs(p*res)-.5*res+radius;
 float edge=radius-length(max(q,vec2(0.)))-min(max(q.x,q.y),0.);
 float d=max(edge/res.y,0.);
 vec2 n=normalize((max(q,vec2(0.))+.01)*sign(p)+.001);
 float r=length(p)*2.;
 float width=mix(.30,.125,k);
 float band=1.-smoothstep(0.,width,d);
 float steep=pow(band,1.9);
 // Inside a convex lens rays converge. Near its bevel they turn sharply.
 vec2 lens=.5+p*mix(.72,.928,k);
 lens-=n*steep*mix(.20,.18,k)*res.y/res;
 lens-=p*band*.105;
 lens+=m*exp(-dot(m,m)*18.)*.052;
 float phi=atan(p.y,p.x);
 float water=r+.065*sin(3.*phi+.8*iTime)+.043*sin(5.*phi-iTime*.64);
 float ripple=exp(-abs(water-.66)*21.)*(1.-k);
 lens+=n*.032*ripple;
 float thickness=frost*(1.-.86*band);
 float radiusPx=mix(.009,.105,thickness)*res.y;
 vec3 behind=frosted(lens,radiusPx);
 vec3 color=mix(behind,vec3(1.),thickness*(.25+.12*frost));
 float shine=dot(n,normalize(iMouse-.5+vec2(.0001,-.001)));
 float glint=pow(abs(shine),8.);
 float rim=exp(-abs(d-.007)*305.);
 float inner=exp(-abs(d-.029)*210.);
 float spec=exp(-15.*dot(m,m));
 float arc=(1.-smoothstep(.0,.024,length((uv-vec2(.17,-.66))*vec2(1.4,1.))-1.04));
 float gleam=rim*(.44+.55*glint)+inner*(.17+.32*glint)+.18*glint*band+.055*spec+.026*arc+.27*ripple;
 gleam+=.27*(1.-k)*exp(-pow(abs(r-.82)*12.,2.))*max(0.,-n.y);
 color=mix(color,vec3(1.),clamp(gleam,0.,.95));
 float a=hasBackdrop*mix(.98,1.,band);
 // Without a source only paint achromatic highlights over the native blur.
 color=mix(vec3(1.),color,hasBackdrop);
 a=mix(clamp(gleam+.22*thickness,0.,1.),a,hasBackdrop);
 gl_FragColor=vec4(color*a,a);
}
