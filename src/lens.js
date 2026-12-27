// Local WebGL lens, adapted from the supplied rounded-box fragment shader.
function makeLens(canvas){
 const gl=canvas.getContext('webgl',{alpha:true,antialias:false,preserveDrawingBuffer:true});
 if(!gl)return null;
 const shader=(kind,code)=>{
   const s=gl.createShader(kind);gl.shaderSource(s,code);gl.compileShader(s);
   if(!gl.getShaderParameter(s,gl.COMPILE_STATUS))throw Error(gl.getShaderInfoLog(s));
   return s;
 };
 const program=gl.createProgram();
 gl.attachShader(program,shader(gl.VERTEX_SHADER,'attribute vec2 pos;void main(){gl_Position=vec4(pos,0.,1.);}'));
 gl.attachShader(program,shader(gl.FRAGMENT_SHADER,document.getElementById('fragShader').textContent));
 gl.linkProgram(program);
 if(!gl.getProgramParameter(program,gl.LINK_STATUS))throw Error(gl.getProgramInfoLog(program));
 gl.useProgram(program);
 gl.bindBuffer(gl.ARRAY_BUFFER,gl.createBuffer());
 gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,1,-1,-1,1,1,1]),gl.STATIC_DRAW);
 const position=gl.getAttribLocation(program,'pos');
 gl.enableVertexAttribArray(position);gl.vertexAttribPointer(position,2,gl.FLOAT,false,0,0);
 gl.bindTexture(gl.TEXTURE_2D,gl.createTexture());
 for(const p of [gl.TEXTURE_WRAP_S,gl.TEXTURE_WRAP_T])gl.texParameteri(gl.TEXTURE_2D,p,gl.CLAMP_TO_EDGE);
 for(const p of [gl.TEXTURE_MIN_FILTER,gl.TEXTURE_MAG_FILTER])gl.texParameteri(gl.TEXTURE_2D,p,gl.LINEAR);
 gl.pixelStorei(gl.UNPACK_ALIGNMENT,1);gl.texImage2D(gl.TEXTURE_2D,0,gl.RGB,1,1,0,gl.RGB,gl.UNSIGNED_BYTE,new Uint8Array(3));
 const loc=n=>gl.getUniformLocation(program,n);
 const res=loc('iResolution'),time=loc('iTime'),pointer=loc('iMouse'),shape=loc('shape');
 gl.uniform1i(loc('iChannel0'),0);
 let last='';
 const active=loc('hasBackdrop'),frost=loc('frost');let luminance=null;
 receivePixels=m=>{
   if(m.type==='noBackdrop'){luminance=null;gl.uniform1f(active,0);orb.classList.remove('bright');}
   else{
    const binary=atob(m.pixels),pixels=new Uint8Array(binary.length);
    for(let i=0;i<binary.length;i++)pixels[i]=binary.charCodeAt(i);
    // Choose foreground contrast without changing the backdrop itself.
    let light=0,samples=0;
    for(let i=0;i<pixels.length;i+=39){
     light+=.2126*pixels[i]+.7152*pixels[i+1]+.0722*pixels[i+2];samples++;
    }
    luminance=light/samples;
    gl.texImage2D(gl.TEXTURE_2D,0,gl.RGB,m.w,m.h,0,gl.RGB,gl.UNSIGNED_BYTE,pixels);
    gl.uniform1f(active,1);
   }
   last='';
 };

 return (w,h,r,k,x,y,t,busy)=>{
  const dpr=Math.min(1.75,devicePixelRatio),W=Math.round(w*dpr),H=Math.round(h*dpr);
  const amount=Number($('frost').value)/100;
  const signature=[W,H,amount,Math.round(x*130),Math.round(y*130),busy,k<1?Math.round(t*12):0].join(',');
  if(last===signature)return;
  last=signature;
  gl.uniform1f(frost,amount);
  if(luminance!==null){
   const light=luminance+(255-luminance)*amount*(.25+.12*amount);
   orb.classList.toggle('bright',light>(orb.classList.contains('bright')?125:143));
  }
  if(canvas.width!==W||canvas.height!==H){canvas.width=W;canvas.height=H;gl.viewport(0,0,W,H)}
  gl.uniform3f(res,W,H,1);gl.uniform1f(time,t);gl.uniform2f(pointer,x,y);
  gl.uniform3f(shape,r*dpr,k,busy?1:0);gl.drawArrays(gl.TRIANGLE_STRIP,0,4);
  canvas.style.opacity='1';
 };
}
