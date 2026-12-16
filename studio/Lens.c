// The lens is computed once. At runtime only disk coordinates and emissivity
// are sampled. No bitmap input, capture, clock or device state is needed.
#include <stdint.h>
#include <math.h>
#include <stdlib.h>
#include <string.h>
#include <stdio.h>
#define PI 3.14159265358979323846
#ifdef LENS_CHECK
#include <windows.h>
#endif
#define W 1440
#define H 900
#define GRID 1024
#define BINS 768
#define N (W*H)
#define API __declspec(dllexport)
typedef struct { int pos; float angle, light; unsigned short row; } Sample;
typedef struct {
    int count;
    Sample *rays;
    float *base, *field;
    uint32_t *background;
    float flow[BINS][GRID+1];
    unsigned colors[16384];
} Lens;
static float sat(float x){return fmaxf(0,fminf(1,x));}
static float smooth(float x){x=sat(x);return x*x*(3-2*x);}
static float rnd(int x,int y){
    uint32_t k=(uint32_t)x*0x68bc21ebU+(uint32_t)y*0x02e5be93U+0x92177b3dU;
    k^=k>>16;k*=0x7feb352d;k^=k>>15;k*=0x846ca68b;k^=k>>16;
    return (k>>8)*(2.0f/16777216.f)-1;
}
static float mix(float a,float b,float t){return a+(b-a)*t;}
static float noise(float x,float y,int n){
    x*=n;
    int i=(int)floorf(x),j=(int)floorf(y);
    float a=smooth(x-i),b=smooth(y-j);
    int k=(i+1)&(n-1);i&=n-1;
    return mix(mix(rnd(i,j),rnd(k,j),a),mix(rnd(i,j+1),rnd(k,j+1),a),b);
}
static void filament(Lens *v){
    for(int y=0;y<BINS;y++){
        float d=y/(float)BINS;
        for(int x=0;x<GRID;x++){
            float s=x/(float)GRID;
            float a=s+.22f*d+.011f*noise(s,d*12,8);
            float z=d+.013f*noise(a,d*6,4)+.004f*noise(a,d*23,16);
            float plume=.7f*noise(a,z*10,8)+.37f*noise(s,z*22,32)+.24f*noise(s,z*80,32);
            float fine=.86f*noise(a,z*72,8)+.58f*noise(a,z*142,16)+.39f*noise(a,z*275,32)+.17f*noise(a,z*468,128);
            v->flow[y][x]=.037f+.53f*expf(1.63f*fine+1.47f*plume);
        }
        v->flow[y][GRID]=v->flow[y][0];
    }
    for(int i=0;i<16384;i++){
        float f=i/1024.f;
        float r=1-expf(-1.38f*f),g=1-expf(-.697f*f),b=1-expf(-.398f*f);
        v->colors[i]=0xff000000u|((unsigned)(255*r)<<16)|((unsigned)(254*g)<<8)|(unsigned)(249*b);
    }
}
// The ray lies in the plane of the observer, impact vector and origin.
// Schwarzschild null orbit with u=M/r, u''=3u^2-u. Tabulate at fixed angular
// steps, including the first return to the equatorial plane.
#define NB 4096
#define NP 640
static float *orbits(void){
    float *map=(float*)calloc((NB+1)*(NP+1),sizeof(float));
    if(!map)return NULL;
    double h=2*PI/NP;
    for(int k=1;k<=NB;k++){
        double u=0,p=NB/(5.1961524227*6*k);
        for(int a=1;a<=NP;a++){
            p+=.5*h*u*(3*u-1);
            u+=h*p;
            p+=.5*h*u*(3*u-1);
            if(u>.5){for(int j=a;j<=NP;j++)map[k*(NP+1)+j]=.5f;break;}
            if(u<=0)break;
            map[k*(NP+1)+a]=(float)u;
        }
    }
    return map;
}
static float crossing(const float *table,float impact,float phase){
    float x=impact*(NB/6.f),y=phase*(NP/(2*PI));
    int i=(int)x,j=(int)y;
    if(i<1||i>=NB||j<0||j>=NP)return 0;
    const float *p=table+i*(NP+1)+j;
    return mix(mix(p[0],p[1],y-j),mix(p[NP+1],p[NP+2],y-j),x-i);
}
static void blur(float *in,float *tmp,float *dst,int radius,float gain){
    for(int y=0;y<H;y++){
        double a=0;
        for(int x=-radius;x<W;x++){
            if(x+radius<W)a+=in[y*W+x+radius];
            if(x>radius)a-=in[y*W+x-radius-1];
            if(x>=0)tmp[y*W+x]=(float)a/(2*radius+1);
        }
    }
    for(int x=0;x<W;x++){
        double a=0;
        for(int y=-radius;y<H;y++){
            if(y+radius<H)a+=tmp[(y+radius)*W+x];
            if(y>radius)a-=tmp[(y-radius-1)*W+x];
            if(y>=0)dst[y*W+x]+=gain*(float)a/(2*radius+1);
        }
    }
}
API void lens_free(Lens *v){if(v){free(v->background);free(v->base);free(v->field);free(v->rays);free(v);}}
API Lens *lens_create(void){
    Lens *v=(Lens*)calloc(1,sizeof(Lens));if(!v)return NULL;
    v->base=(float*)calloc(N,sizeof(float));v->field=(float*)calloc(N,sizeof(float));
    v->rays=(Sample*)malloc(N*sizeof(Sample));
    float *table=orbits(),*tmp=(float*)calloc(N,sizeof(float));
    v->background=(uint32_t*)malloc(N*4);
    if(!v->background||!v->base||!v->field||!v->rays||!tmp||!table){free(tmp);free(table);lens_free(v);return NULL;}
    filament(v);
    const float tilt=.197f,c=cosf(tilt),s=sinf(tilt),eye=.096f,view=sqrtf(1-eye*eye);
    for(int iy=0;iy<H;iy++)for(int ix=0;ix<W;ix++){
        int i=iy*W+ix;
        float a=(ix-W*.708f)/163.f,b=(iy-H*.496f)/163.f;
        float x=a*c-b*s,y=a*s+b*c;
        float p=sqrtf(x*x+y*y)+1e-7f;
        float gap=fabsf(p-1.011f);
        float ring=(.82f*expf(-gap*147)+.07f*expf(-gap*19))*(.79f+.35f*x/p);
        v->base[i]=ring;v->field[i]=ring;
        float star=rnd(ix+100,iy+449);
        if(star>.99951f&&p>1.8f)v->base[i]+=.06f+fmaxf(0,rnd(ix,iy))*.39f;
        if(p>5.95f)continue;
        float phase=atan2f(eye*p,view*y);
        float phi=atan2f(x*eye,y)/(2*PI);
        // The first intercept is opaque. The far side is imaged once more
        // just below the shadow by rays passing through the central cavity.
        for(int pass=0;pass<2;pass++){
            float u=crossing(table,p,phase+pass*(float)PI);
            if(u<1.f/31||u>1.f/3.98f)continue;
            float r=1/u;
            float z=logf(r/3.98f);
            float light=smooth((r-3.98f)/.63f)*smooth((31-r)/15);
            light*=powf(4.75f/r,2.80f);
            float toward=(pass?-1:1)*x/(.13f+p);
            light*=expf(.76f*toward*sqrtf(6/r));
            float front=smooth((1.56f-phase)*1.25f);
            light*=(pass?.46f:1+.84f*front);
            light*=1.90f*(.66f+.34f*smooth((ix-W*.27f)/400));
            if(light<.001f)continue;
            if(!pass&&r>13&&y>0){
                float secondary=crossing(table,p,phase+(float)PI);
                if(secondary>.032f&&secondary<.25f){
                    float back=.56f*smooth((1.f/secondary-4)/.63f)*powf(secondary*4.75f,2.8f)*smooth((r-13)/14);
                    v->field[i]+=back;v->base[i]+=.55f*back;
                }
            }
            // Gas in front of the shadow occulting the small photon ring.
            if(!pass&&phase<1.56f){v->field[i]-=ring;v->base[i]-=ring;}
            Sample *r0=&v->rays[v->count++];
            r0->pos=i;r0->angle=1024.f*(phi+.5f*pass+3);r0->light=light;
            r0->row=(unsigned short)fminf(BINS-1,z*(BINS/2.06f));
            v->field[i]+=light;
            break;
        }
    }
    free(table);
    blur(v->field,tmp,v->base,3,.20f);
    blur(v->field,tmp,v->base,12,.21f);
    blur(v->field,tmp,v->base,48,.165f);
    blur(v->field,tmp,v->base,121,.12f);
    free(tmp);
    free(v->field);v->field=NULL;
    for(int j=0;j<N;j++){
        int idx=(int)(v->base[j]*1024);
        v->background[j]=v->colors[idx<0?0:idx>16383?16383:idx];
    }
    return v;
}
static inline float lookup(float *row,float x){
    int j=(int)x;float a=x-j;j&=GRID-1;
    return mix(row[j],row[j+1],a);
}
API void lens_render(Lens *v,double sec,uint32_t *out,int size){
    if(!v||!out||size!=N)return;
    memcpy(out,v->background,N*4);
    // Overlap two advected fields so differential rotation never degenerates
    // into disconnected rings, even after many hours on screen.
    float a[BINS],b[BINS];
    float f=(float)fmod(sec,6.0),s0=f-3,s1=f<3?f:f-6;
    float weight=smooth(fabsf(s0)/3);
    for(int i=0;i<BINS;i++){
        float z=2.06f*i/BINS;
        float speed=GRID*.174f*expf(-1.48f*z);
        float turn=(float)fmod(sec*83.0,GRID);
        a[i]=turn+(speed-83)*s0;
        b[i]=turn+(speed-83)*s1;
    }
    for(int i=0;i<v->count;i++){
        Sample r=v->rays[i];int k=r.row;
        float streaks=lookup(v->flow[k],r.angle-a[k]);
        float gas=lookup(v->flow[(k+321)%BINS],r.angle-b[k]);
        float v0=mix(streaks,gas,weight);
        int level=(int)(1024*(v->base[r.pos]+r.light*(.97f*v0+.061f)));
        out[r.pos]=v->colors[level<0?0:level>16383?16383:level];
    }
}
#ifdef LENS_CHECK
int main(void){
    LARGE_INTEGER start,end,freq;QueryPerformanceFrequency(&freq);QueryPerformanceCounter(&start);
    Lens *v=lens_create();if(!v)return 2;
    uint32_t *pix=malloc(N*4);QueryPerformanceCounter(&end);
    printf("Init %.1fms; mapped pixels %d\n",1000.*(end.QuadPart-start.QuadPart)/freq.QuadPart,v->count);
    for(int i=0;i<4;i++){
        char name[50];sprintf(name,"lens%d.raw",i);
        lens_render(v,i*.625,pix,N);
        FILE *f=fopen(name,"wb");fwrite(pix,4,N,f);fclose(f);
    }
    QueryPerformanceCounter(&start);
    for(int i=0;i<90;i++)lens_render(v,i/60.,pix,N);
    QueryPerformanceCounter(&end);
    printf("%.2fms/frame\n",1000.*(end.QuadPart-start.QuadPart)/90/freq.QuadPart);
    lens_free(v);free(pix);return 0;
}
#endif

// Rasterise the same triangles for the offline settings tile only. Input is
// the app's demo artwork. Live frames stay in the SDL renderer.
#include "../app/src/portal_swirl.h"
API int rd_preview(int w,int h,float progress,const uint32_t *src,uint32_t *dst) {
    if(w<=0||h<=0||w>2048||h>2048||!src||!dst)return 0;
    rd_point *mesh=malloc(sizeof(*mesh)*RD_VERTICES);
    int *idx=malloc(sizeof(*idx)*RD_INDICES);
    if(!mesh||!idx){free(mesh);free(idx);return 0;}
    memset(dst,0,(size_t)w*h*sizeof(*dst));
    rd_shape(mesh,w,h,progress);rd_links(idx);
    for(int i=0;i<RD_INDICES;i+=3){
        rd_point a=mesh[idx[i]],b=mesh[idx[i+1]],c=mesh[idx[i+2]];
        float bx=b.x-a.x,by=b.y-a.y,cx=c.x-a.x,cy=c.y-a.y;
        float area=bx*cy-by*cx;if(fabsf(area)<.00001f)continue;
        int l=(int)fmaxf(0,fminf(a.x,fminf(b.x,c.x))),r=(int)fminf(w-1,fmaxf(a.x,fmaxf(b.x,c.x)));
        int t=(int)fmaxf(0,fminf(a.y,fminf(b.y,c.y))),bottom=(int)fminf(h-1,fmaxf(a.y,fmaxf(b.y,c.y)));
        for(int y=t;y<=bottom;y++)for(int x=l;x<=r;x++){
            float dx=x+.5f-a.x,dy=y+.5f-a.y,p=(dx*cy-dy*cx)/area,q=(dy*bx-dx*by)/area;
            if(p<-.0001f||q<-.0001f||p+q>1.0001f)continue;
            float u=(a.u+(b.u-a.u)*p+(c.u-a.u)*q)*(w-1),v=(a.v+(b.v-a.v)*p+(c.v-a.v)*q)*(h-1);
            int ix=(int)fminf(w-1,fmaxf(0,u+.5f)),iy=(int)fminf(h-1,fmaxf(0,v+.5f));
            dst[y*w+x]=src[iy*w+ix];
        }
    }
    free(mesh);free(idx);return 1;
}
