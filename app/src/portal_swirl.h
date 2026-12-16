#ifndef RICHARD_SWIRL_H
#define RICHARD_SWIRL_H
#include <math.h>
// One polar mesh used by the live renderer and the offline tile.  In the
// outer ring, all four corners map exactly to texel edges when progress=1.
#define RD_RAYS 128
#define RD_RINGS 52
#define RD_VERTICES ((RD_RINGS+1)*RD_RAYS)
#define RD_INDICES (RD_RINGS*RD_RAYS*6)
typedef struct {float x,y,u,v;} rd_point;
static void rd_links(int *indices) {
    for (int k=0;k<RD_RINGS;k++) for(int i=0;i<RD_RAYS;i++) {
        int a=k*RD_RAYS+i,b=k*RD_RAYS+(i+1)%RD_RAYS;
        *indices++=a; *indices++=a+RD_RAYS; *indices++=b+RD_RAYS;
        *indices++=a; *indices++=b+RD_RAYS; *indices++=b;
    }
}
static float rd_ease(float t) {
    return t<=0?0:t>=1?1:t*t*(3-2*t);
}
static void rd_shape(rd_point *mesh,int w,int h,float t) {
    float e=rd_ease(t), a=rd_ease((t-.23f)/.77f);
    float w2=w*.5f,h2=h*.5f,small=fminf(w2,h2);
    float core=h2-(1-e)*.125f*h;
    float drive=(1-rd_ease((t-.24f)/.76f));
    // Texture flows out of the singularity. Each radius untwists at a
    // different speed. Never interpolate through the wrapped angle seam.
    float c[RD_RINGS+1],s[RD_RINGS+1];
    for (int k=0;k<=RD_RINGS;k++) {
        float r=(float)k/RD_RINGS;
        float theta=drive*(.19f+11.5f/(1+10*r*r))+(1-e)*2.8f;
        c[k]=cosf(theta);s[k]=sinf(theta);
    }
    for (int i=0;i<RD_RAYS;i++){
        float angle=6.28318531f*i/RD_RAYS,x=cosf(angle),y=sinf(angle);
        float edge=1/fmaxf(fabsf(x),fabsf(y));
        float px=w2*x*edge,py=h2*y*edge;
        float l=sqrtf(px*px+py*py);
        float g=atan2f(py,px);
        float wake=.89f+.11f*sinf(3*g+9*t)+.041f*sinf(6*g+13*t);
        float opening=small*rd_ease(t*1.65f)*wake;
        // The contour grows as an irregular aperture and relaxes out to
        // the four actual window corners, independent of orientation.
        float span=(opening*(1-a)/l+a);
        for (int k=0;k<=RD_RINGS;k++){
            float r=(float)k/RD_RINGS;
            float u=c[k]*x-s[k]*y,v=s[k]*x+c[k]*y;
            float f=.5f*r/fmaxf(fabsf(u),fabsf(v));
            float q=r*span*(1-.28f*(1-r)*drive);
            mesh[k*RD_RAYS+i]=(rd_point){w2+px*q,core+py*q,
              fminf(1,fmaxf(0,.5f+f*u)),fminf(1,fmaxf(0,.5f+f*v))};
        }
    }
}
#endif
